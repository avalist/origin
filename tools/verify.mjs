// Runs every local check and names the ones that fail.
//   node tools/verify.mjs [--base <git ref>]   The ref whose API contract must stay compatible. Default: main.
import { spawn } from 'node:child_process';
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
const { base } = parseArgs({ options: { base: { type: 'string', default: 'main' } } }).values;
const python = process.platform === 'win32' ? 'python' : 'python3';

const checks = [
  ['Static demo', checkDemo],
  ['Spec registry', () => run(python, ['docs/scripts/spec_index.py', 'validate', '--all'])],
  ['.NET build and tests', () => run('dotnet', ['test', '--configuration', 'Release'])],
  ['Frontend lint', () => npm('lint')],
  ['Frontend format', () => npm('format:check')],
  ['Frontend types', () => npm('typecheck')],
  ['Frontend unit tests', () => npm('test')],
  ['Frontend builds', () => npm('build')],
  ['API contract is up to date', () => npm('api:check')],
  // Called directly, because npm on Windows needs a shell and the ref comes from the command line.
  [`API is compatible with ${base}`, () =>
    run(process.execPath, ['packages/api-client/scripts/api-contract.mjs', 'compat', '--base', base], { cwd: frontend })],
  ['Browser smoke', checkBrowser],
];

const ports = [3000, 3001, 3002, 5018];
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
  console.log(`\nAll ${checks.length} checks passed.`);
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
