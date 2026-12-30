// Runs the local checks that the current change can affect, and names the ones that fail.
//   node tools/verify.mjs [--all] [--list] [--base <git ref>]
//     --all    Run every check and every test.
//     --list   Show what would run, without running it.
//     --base   The ref to find changes from, whose API contract must stay compatible. Default: main.
import { execFileSync, spawn } from 'node:child_process';
import { once } from 'node:events';
import { existsSync, mkdtempSync, readdirSync, readFileSync, rmSync } from 'node:fs';
import { connect } from 'node:net';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { setTimeout as sleep } from 'node:timers/promises';
import { fileURLToPath } from 'node:url';
import { parseArgs } from 'node:util';

const root = fileURLToPath(new URL('..', import.meta.url));
const frontend = join(root, 'src/Frontend');
const { all, base, list } = parseArgs({
  options: { all: { type: 'boolean' }, base: { type: 'string', default: 'main' }, list: { type: 'boolean' } },
}).values;
const python = process.platform === 'win32' ? 'python' : 'python3';

// Integration tests are chosen by folder. A change to a module, or to its tests, also runs the folders listed here,
// because they use its contracts, events or test helpers. A folder that is not listed runs every .NET test. Identity
// and Audit are left out on purpose: every module depends on them.
const alsoTest = {
  Catalogue: ['Content', 'Notification'],
  Content: [],
  Files: [],
  Hosting: [],
  Http: [],
  Notification: ['Seller'],
  Operations: ['Catalogue', 'Content', 'Notification', 'Outbox', 'Seller'],
  Outbox: ['Catalogue', 'Notification', 'Seller'],
  Persistence: [],
  Seller: ['Catalogue', 'Content', 'Notification', 'Operations'],
  Telemetry: ['Identity', 'Notification', 'Seller'],
};
// These look at every module together: its routes and their access rules, the API document and the migrations.
const crossModule = ['Http.*', 'Persistence.*', 'Identity.ApiAccessTests', 'Seller.BrandAccessTests'];

const workspaces = readWorkspaces();
const scope = findScope();
const integration = [...scope.integration].sort();
const web = [...scope.web].sort();
const allWeb = web.length === workspaces.length;
const inWeb = allWeb ? '' : ` ${web.map((name) => `--workspace ${name}`).join(' ')}`;
const webNames = allWeb ? '' : ` (${web.map((name) => name.replace('@origin/', '')).join(', ')})`;

const checks = [
  [true, 'Static demo', checkDemo],
  [true, 'Spec registry', () => run(python, ['docs/scripts/spec_index.py', 'validate', '--all'])],
  // The Content tests run the production build of the CMS.
  [scope.dotnet === 'all' || scope.integration.has('Content'), 'CMS build', () => npm('build --workspace @origin/cms')],
  [scope.dotnet === 'all', '.NET build and tests', () => run('dotnet', ['test', '--configuration', 'Release'])],
  ...['ArchitectureTests', 'BuildingBlocks.UnitTests', 'Modules.UnitTests'].map((project) => [
    scope.dotnet === 'some', `.NET ${project}`, () => dotnetTest(project)]),
  [scope.dotnet === 'some' && integration.length, `.NET integration tests (${integration.join(', ')})`, () =>
    dotnetTest('WebApi.IntegrationTests', '--filter-class',
      ...[...integration.map((folder) => `${folder}.*`), ...crossModule].map((name) => `Origin.WebApi.IntegrationTests.${name}`))],
  [web.length, 'Frontend lint', () => npm('lint')],
  [web.length, 'Frontend format', () => npm('format:check')],
  [web.length, `Frontend types${webNames}`, () => npm(`typecheck${inWeb}`)],
  [web.length, `Frontend unit tests${webNames}`, () => npm(allWeb ? 'test' : `test${inWeb} --if-present`)],
  [web.length, `Frontend builds${webNames}`, () => npm(allWeb ? 'build' : `build${inWeb} --if-present`)],
  [scope.contract, 'API contract is up to date', () => npm('api:check')],
  // Called directly, because npm on Windows needs a shell and the ref comes from the command line.
  [scope.contract, `API is compatible with ${base}`, () =>
    run(process.execPath, ['packages/api-client/scripts/api-contract.mjs', 'compat', '--base', base], { cwd: frontend })],
  [scope.browser, 'Browser smoke', checkBrowser],
].filter(([needed]) => needed).map(([, name, check]) => [name, check]);

console.log(`${scope.reason}\n${checks.map(([name]) => `- ${name}`).join('\n')}`);
if (list) process.exit();

const ports = [3000, 3001, 3002, 3003, 5018];
const failed = [];
for (const [name, check] of checks) {
  console.log(`\n=== ${name}`);
  const start = Date.now();
  let result = 'PASS';
  try {
    await check();
  } catch (error) {
    result = 'FAIL';
    failed.push(name);
    console.error(error.message);
  }
  console.log(`${result} ${name} (${Math.round((Date.now() - start) / 1000)} s)`);
}

if (failed.length) {
  console.error(`\n${failed.length} of ${checks.length} checks failed:\n${failed.map((name) => `- ${name}`).join('\n')}`);
  process.exitCode = 1;
} else {
  console.log(`\nAll ${checks.length} ${scope.everything ? '' : 'selected '}checks passed.`);
  if (!scope.everything) console.log('Checks that this change does not affect were left out. Use --all to run everything.');
}

/** Decides from the changed files what to check. A file it does not recognise means everything. */
function findScope() {
  const everything = (reason) => ({
    everything: true, reason: `${reason} Running everything:`,
    dotnet: 'all', integration: new Set(), web: new Set(workspaces.map(({ name }) => name)), contract: true, browser: true,
  });
  if (all) return everything('--all was given.');

  const files = changedFiles();
  if (!files.length) return everything(`Nothing changed since ${base}.`);

  const scope = { everything: false, dotnet: 'none', integration: new Set(), web: new Set(), contract: false, browser: false };
  const wholeBackend = () => {
    scope.dotnet = 'all';
    scope.contract = true;
    scope.browser = true;
  };
  const testFolder = (folder) => {
    if (!Object.hasOwn(alsoTest, folder)) wholeBackend();
    else if (scope.dotnet === 'none') scope.dotnet = 'some';
    for (const name of [folder, ...(alsoTest[folder] ?? [])]) scope.integration.add(name);
  };

  for (const file of files) {
    const [top, second, third, fourth] = file.split('/');
    if (file.startsWith('src/Frontend/')) {
      const changed = workspaces.find(({ path }) => file.startsWith(`src/Frontend/${path}/`));
      for (const { name } of changed ? withDependents(changed) : workspaces) scope.web.add(name);
      scope.browser = true;
      if (!changed || changed.name === '@origin/api-client') scope.contract = true;
      if (!changed || changed.name === '@origin/cms') testFolder('Content');
      // AppHost's own test applies the CMS migrations with the real database roles.
      if (changed?.name === '@origin/cms') testFolder('Hosting');
    } else if (top === 'src' && second === 'Modules' && fourth) {
      testFolder(third);
      scope.contract = true;
      // AppHost's own test applies the migrations with the real database roles.
      if (file.includes('/Migrations/')) testFolder('Hosting');
    } else if (top === 'tests' && second === 'WebApi.IntegrationTests' && fourth) {
      testFolder(third);
    } else if (top === 'tests' && /^(ArchitectureTests|BuildingBlocks\.UnitTests|Modules\.UnitTests)$/.test(second)) {
      if (scope.dotnet === 'none') scope.dotnet = 'some';
    } else if (top === 'ops') {
      testFolder('Outbox');
      testFolder('Telemetry');
    } else if (top === 'src' || top === 'tests') {
      wholeBackend();
    } else if (!/^(docs|site|\.impeccable)\/|^[^/]+\.md$|^tools\/(build|shops|trust)\.mjs$/.test(file)) {
      return everything(`${file} can affect any check.`);
    }
  }
  scope.reason = `Files changed since ${base}: ${files.length}. Running what they can affect:`;
  return scope;
}

/** Everything that differs from where this branch left the base: committed, uncommitted and new files. */
function changedFiles() {
  const git = (...args) => execFileSync('git', args, { cwd: root, encoding: 'utf8', maxBuffer: 64 * 1024 * 1024 });
  const start = git('merge-base', '--end-of-options', base, 'HEAD').trim();
  // Without rename detection a moved file counts at both its old and its new place.
  const changed = git('diff', '--name-only', '--no-renames', '-z', start);
  const added = git('ls-files', '--others', '--exclude-standard', '-z');
  return [...new Set(`${changed}${added}`.split('\0').filter(Boolean))];
}

function readWorkspaces() {
  return ['apps', 'packages'].flatMap((group) =>
    readdirSync(join(frontend, group))
      .filter((folder) => existsSync(join(frontend, group, folder, 'package.json')))
      .map((folder) => {
        const { name, dependencies, devDependencies } =
          JSON.parse(readFileSync(join(frontend, group, folder, 'package.json'), 'utf8'));
        return { name, path: `${group}/${folder}`, uses: Object.keys({ ...dependencies, ...devDependencies }) };
      }));
}

/** The workspace and every workspace that uses it, directly or not. */
function withDependents(workspace) {
  const found = new Set([workspace]);
  for (const { name } of found) {
    for (const other of workspaces) if (other.uses.includes(name)) found.add(other);
  }
  return found;
}

function dotnetTest(project, ...filter) {
  return run('dotnet', ['test', '--project', `tests/${project}/${project}.csproj`, '--configuration', 'Release',
    ...(filter.length ? ['--', ...filter] : [])]);
}

async function run(command, args, options = {}) {
  // Rejects if the command cannot start.
  const [status, signal] = await once(spawn(command, args, { cwd: root, stdio: 'inherit', ...options }), 'close');
  if (status !== 0) throw new Error(`${command} ended with ${signal ?? `exit code ${status}`}.`);
}

async function npm(script) {
  if (!existsSync(join(frontend, 'node_modules'))) throw new Error('Run npm ci in src/Frontend first.');
  // On Windows npm is a .cmd file, which only starts through a shell.
  await run(`npm run ${script}`, [], { cwd: frontend, shell: true });
}

/** The committed pages in site/ must match what the generator writes. */
async function checkDemo() {
  const out = mkdtempSync(join(tmpdir(), 'origin-demo-'));
  try {
    await run(process.execPath, ['tools/build.mjs'], { env: { ...process.env, OUT: out } });
    const files = readdirSync(out, { recursive: true, withFileTypes: true })
      .filter((entry) => entry.isFile())
      .map((entry) => join(entry.parentPath, entry.name).slice(out.length + 1));
    const read = (path) => (existsSync(path) ? readFileSync(path, 'utf8').replaceAll('\r\n', '\n') : null);
    const different = files.filter((file) => read(join(out, file)) !== read(join(root, 'site', file)));
    if (!files.length) throw new Error('The generator wrote no files.');
    if (different.length) throw new Error(`site/ differs from the generator's output:\n${different.join('\n')}`);
    console.log(`${files.length} files match site/.`);
  } finally {
    rmSync(out, { recursive: true, force: true });
  }
}

/** Starts everything through AppHost, runs the browser tests, then stops it. */
async function checkBrowser() {
  for (const port of ports) {
    if (await isOpen(port)) throw new Error(`Port ${port} is in use. Stop the running AppHost or web app first.`);
  }

  const project = join(root, 'src/Aspire/AppHost');
  // Quick when nothing changed. Without it, an older build could pass after a failed .NET check.
  await run('dotnet', ['build', project, '--configuration', 'Release', '--nologo', '--verbosity', 'quiet']);
  const { profiles } = JSON.parse(readFileSync(join(project, 'Properties/launchSettings.json'), 'utf8').replace(/^\uFEFF/, ''));
  const { applicationUrl, environmentVariables } = profiles.http;
  const appHost = spawn('dotnet', [join(project, 'bin/Release/net11.0/Origin.AppHost.dll'), '--StopWithInput=true', '--Postgres:KeepData=false'], {
    cwd: project,
    env: { ...process.env, ...environmentVariables, ASPNETCORE_URLS: applicationUrl },
    stdio: ['pipe', 'pipe', 'pipe'],
  });
  let log = '';
  for (const stream of [appHost.stdout, appHost.stderr]) stream.on('data', (data) => (log += data));
  appHost.on('error', (error) => (log += error.message));
  const closed = once(appHost, 'close');

  try {
    await Promise.all([3000, 3001, 3002].map((port) => waitFor(`http://localhost:${port}/`, appHost)));
    await npm('test:e2e');
  } catch (error) {
    console.error(`AppHost log:\n${log}`);
    throw error;
  } finally {
    appHost.stdin.end();
    const stopped = await Promise.race([closed, sleep(60_000, null, { ref: false })]);
    if (!stopped) appHost.kill();
    // Aspire ends the applications just after AppHost itself. Wait, so the ports are free for the next run.
    let open = ports;
    for (let i = 0; i < 60 && open.length; i++) {
      open = (await Promise.all(ports.map(async (port) => (await isOpen(port)) && port))).filter(Boolean);
      if (open.length) await sleep(500);
    }
    if (!stopped || open.length) {
      console.error(`AppHost did not stop cleanly. Ports still open: ${open.join(', ') || 'none'}. Check Docker for a leftover postgres container.`);
    }
  }
}

function isOpen(port) {
  return new Promise((resolve) => {
    const socket = connect({ port, host: 'localhost' });
    socket.once('error', () => resolve(false));
    socket.once('connect', () => {
      socket.destroy();
      resolve(true);
    });
  });
}

async function waitFor(url, appHost) {
  const deadline = Date.now() + 180_000;
  while (Date.now() < deadline) {
    if (appHost.exitCode !== null) throw new Error(`AppHost ended early with exit code ${appHost.exitCode}.`);
    try {
      if ((await fetch(url, { signal: AbortSignal.timeout(10_000) })).ok) return;
    } catch {
      // Not listening yet.
    }
    await sleep(500);
  }
  throw new Error(`${url} did not start within 3 minutes.`);
}
