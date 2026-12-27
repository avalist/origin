---
revision: 4
core_baseline: "PRODUCT-0.7/ARCHITECTURE-0.6/BRD-1.3/TDD-1.3/R1-PLAN-2.1"
status: ready
planned_slice: R1-FS02
stories:
  "91":
    kind: spike
    story_revision: 2
    depends_on: ["89"]
    dependency_revisions: {"89": 4}
  "102":
    kind: spike
    story_revision: 2
    depends_on: ["91"]
    dependency_revisions: {"91": 4}
  "104":
    kind: spike
    story_revision: 2
    depends_on: ["89"]
    dependency_revisions: {"89": 4}
  "77":
    kind: technical
    story_revision: 1
    depends_on: ["66", "104"]
    dependency_revisions: {"66": 4, "104": 4}
  "69":
    kind: technical
    story_revision: 1
    depends_on: ["66", "67", "102"]
    dependency_revisions: {"66": 4, "67": 4, "102": 4}
  "4":
    story_revision: 1
    depends_on: ["68", "69", "77"]
    dependency_revisions: {"68": 4, "69": 4, "77": 4}
---

# R1-FS02 — Privileged access and audit

## 1. Objective, scope and non-goals

An operator signs in to the admin portal with a password and an authenticator app. Everyone else is denied. Privileged access and changes leave an audit record, and telemetry carries no sensitive values.

| Item | Included outcome |
| --- | --- |
| TSP-03 (#91) | Local evidence for cookies, CSRF, host separation and persistent keys |
| TSP-14 (#102) | Local evidence for operator MFA, recovery and revocation |
| TSP-16 (#104) | Local evidence for API telemetry redaction, correlation and an alert |
| TF-14 (#77) | Transactional audit append, restricted audit reads, redacted telemetry, alert fixture |
| TF-06 (#69) | Accounts, sessions, MFA, recovery, CSRF, throttling and deny-by-default authorization |
| US-004 (#4) | Operator access to the admin portal |

Not included:

- Brand owner, staff and consumer accounts, tenant scope and owner transfer (R1-FS04, R1-FS15).
- Admin screens for managing operators or reading the audit trail. Changing a password while signed in.
- Email, the worker, stage approval records (R1-FS03) and the CMS.
- Asking for MFA again before a sensitive action. No action here needs it. Later slices add it where required.
- AWS resources, real accounts and approved production alert thresholds.

### Evidence deferred to later items

| Evidence | Owner |
| --- | --- |
| Sign-in, origin bypass, client IP and key storage on AWS | TF-18 (#81) |
| Admin session, including reads, not accepted from other apps, using separate hosts | TF-18 (#81) |
| Trace correlation through the worker | TF-09 (#72) |
| Trace correlation through the CMS | TF-11 (#74) |
| Staff revocation and staff MFA | US-007 (#7) |
| Owner transfer | BRD-VAL-01, before the affected R1-FS04 spec |
| Log cost, retention and real alert operation | TVAL-16, before launch |

## 2. Traceability and prerequisites

| Item | Source |
| --- | --- |
| TSP-03, TSP-14, TSP-16 | TDD 1.3 §13.3; TVAL-03, TVAL-04, TVAL-16 |
| TF-06 | TDD 1.3 §7.1; D02, D18; SR-TD05 |
| TF-14 | TDD 1.3 §§3.3, 7.3, 9.3; D18, D20 |
| US-004 | BRD 1.3 §4 role rules; BRD-D07; SR-TD05 |
| All | SR-PD04 (synthetic data only) |

External prerequisites are #66, #67, #68 and #89, pinned at revision 4. They are closed in GitHub and merged to `main` in PR #130.

Internal order: TSP-03 → TSP-14 → TF-06; TSP-16 → TF-14; TF-06 and TF-14 → US-004.

The technical owner classed the three spikes as nonblocking for approval of this spec. Each still blocks the chunks that depend on it.

## 3. Business rules and acceptance

- There is one Operator role in R1. Each protected endpoint names the permission it needs.
- An operator needs a password and an authenticator code at every sign-in.
- A session ends after 30 minutes without activity, and always after 8 hours.
- Operators are added, reset or revoked only by a command on the server, with a reason.
- A recovery code works once. It only allows enrolling a new authenticator. It stays used if that enrollment is abandoned, and the old authenticator keeps working until a new one is confirmed.

### US-004 scenarios

```gherkin
Scenario: US-004-AC01 Operator signs in
  Given an active operator with an enrolled authenticator
  When they submit the correct password and a current code
  Then the admin portal opens
  And the sign-in is audited

Scenario: US-004-AC02 Password alone is not enough
  Given an operator has submitted only a correct password
  When they open an admin page or call an admin API directly
  Then access is denied

Scenario: US-004-AC03 Account without the Operator role is denied
  Given a synthetic consumer or brand account with a correct password
  When it signs in to the admin portal
  Then it gets the same response as a wrong password

Scenario: US-004-AC04 New operator completes setup
  Given a new operator with an unexpired setup code
  When they set a password and confirm an authenticator code
  Then they see their recovery codes once and enter the admin portal
  And the setup code no longer works

Scenario: US-004-AC05 Operator loses their authenticator
  Given an operator with a correct password and an unused recovery code
  When they submit the recovery code
  Then they can only enroll a new authenticator
  And enrolling it replaces every recovery code and ends all other sessions
  And both steps are audited

Scenario: US-004-AC06 Operator has no recovery option left
  When someone with server access resets the operator with a reason
  Then the old password, authenticator, recovery codes and sessions stop working
  And a new setup code is issued
  And the reset is audited

Scenario: US-004-AC07 Operator is revoked
  Given an operator is signed in
  When their access is revoked on the server
  Then their next request is denied
  And the revocation is audited with its reason

Scenario: US-004-AC08 Session ends
  Given a session passes 30 idle minutes or 8 hours, or the operator signs out
  When the old session is used
  Then access is denied and the portal shows the sign-in page without private data

Scenario: US-004-AC09 Repeated failures are limited
  Given five failed passwords or codes in a row for one account
  When the correct credentials are submitted within 15 minutes
  Then sign-in is still denied, without revealing that the account exists or is locked
```

## 4. Technical completion and evidence criteria

### TSP-03

- **Question:** do secure host-only cookies and CSRF checks work through the existing same-origin proxies?
- **Timebox:** 1 person-day. **Decision owner:** technical owner.
- **Fallback:** run the local web apps over HTTPS, or change how the proxy forwards requests.
- **TSP-03-E01** — A `__Host-` cookie with Secure, HttpOnly and SameSite=Strict signs in and out through the Vite proxy in Chromium and Firefox. The result states whether local HTTPS is needed.
- **TSP-03-E02** — Unsafe requests from the storefront or roaster portal are rejected, even though localhost ports share cookies. Locally, admin reads from those apps are not blocked.
- **TSP-03-E03** — Unsafe requests with a missing or wrong token, or a foreign Origin, are rejected.
- **TSP-03-E04** — A session survives an API restart and works on two API instances that share keys.

### TSP-14

- **Question:** can ASP.NET Core Identity support the policy in section 3 without a bypass?
- **Timebox:** 1 person-day. **Decision owner:** technical owner, with the founder for recovery policy.
- **Fallback:** replace the failing Identity component behind the same criteria. A policy change returns to the founder.
- **TSP-14-E01** — Two common authenticator apps enroll from a QR code made in the browser and produce accepted codes.
- **TSP-14-E02** — A reused code is rejected. The result states what must be added to Identity for this.
- **TSP-14-E03** — A working approach stores authenticator secrets encrypted and recovery codes hashed.
- **TSP-14-E04** — Every route around MFA is tried and denied: password only, recovery code only, unfinished setup, and an old session after reset.
- **TSP-14-E05** — Package versions and licenses, including the QR library, are recorded.

### TSP-16

- **Question:** can API telemetry stay useful without exposing sensitive values?
- **Timebox:** 1 person-day. **Decision owner:** technical owner.
- **Fallback:** export fewer signals or fields.
- **TSP-16-E01** — One trace ID links a request, its log records, its database work, its Problem Details body and its audit record.
- **TSP-16-E02** — Marker values sent as a password, code, token, email, reason and query string appear in no log, trace or metric, including when the database raises an error.
- **TSP-16-E03** — Synthetic sign-in failures trigger one alert, and normal traffic does not.
- **TSP-16-E04** — Telemetry volume per 1,000 synthetic requests is measured as input to the later cost and retention decision.

### TF-14

- **TF-14-TC01** — A change and its audit record commit together. If either fails, neither is saved.
- **TF-14-TC02** — The API database role can insert and read audit records but cannot update, delete or truncate them.
- **TF-14-TC03** — Each record holds actor, action, target, outcome, UTC time and trace ID, plus reason, scope and safe changes where they apply. Only explicitly allowed fields can enter safe changes.
- **TF-14-TC04** — Audit reads need an active operator session and `audit.read`. Results are paged and filterable, and each read is audited.
- **TF-14-TC05** — A failed sign-in stores the account ID when the account exists, a reason code, the time and the trace ID. It stores no email or IP address. An unknown email only increases a metric.
- **TF-14-TC06** — A signed-in account denied for lack of permission leaves an audit record. Anonymous denials only increase a metric.
- **TF-14-TC07** — The TSP-16 redaction, correlation and alert checks run as automated tests.
- **TF-14-TC08** — Architecture tests stop modules other than Audit from querying audit records.

### TF-06

- **TF-06-TC01** — Every `/api/v1` endpoint denies access unless it is explicitly public. A test lists the public endpoints.
- **TF-06-TC02** — Each request checks the current session, account status and role in the database, so revocation applies to the next request.
- **TF-06-TC03** — The session identifier changes after each sign-in step. An old identifier stops working.
- **TF-06-TC04** — The cookie follows the accepted TSP-03 result. No token is kept in localStorage or sessionStorage.
- **TF-06-TC05** — Every unsafe API request needs a valid CSRF token and an allowed Origin.
- **TF-06-TC06** — Unknown email, wrong password, wrong role and locked account give the same status and body, and all run a password hash.
- **TF-06-TC07** — Account lockout is shared by all API instances. A per-IP limit returns 429.
- **TF-06-TC08** — Passwords, recovery codes and setup codes are stored only as hashes, and authenticator secrets only encrypted.
- **TF-06-TC09** — Data Protection keys persist in the database. Outside Development, the API does not start unless a certificate encrypts them.
- **TF-06-TC10** — Two simultaneous uses of one recovery, setup or authenticator code give one success.
- **TF-06-TC11** — The operator command rejects a missing reason and never logs a setup code.

## 5. Solution design

Paths are new unless marked existing.

### 5.1 Structure

```text
src/
  BuildingBlocks/
    Auditing/           # AuditRecord, append and mapping helpers
    Security/           # IActorContext, permission names, endpoint extensions, IOperatorAdministration
  Modules/
    Audit/              # AuditModule, AuditDbContext, migration, Features/SearchAuditRecords
    Identity/           # existing module
      Domain/           # session and code rules
      Features/         # one folder per use case
      Infrastructure/   # Identity stores, cookie, CSRF, keys
  Tools/
    OperatorCli/        # add, reset, revoke
  Frontend/apps/system-admin/src/features/
    session/  setup/    # existing app
tests/WebApi.IntegrationTests/{Audit,Identity,Telemetry}/
```

Existing files that change: `Program.cs` in WebApi and MigrationService (module list), `ServiceDefaults/Extensions.cs`, `BuildingBlocks/Http`, `packages/api-client/src/client.ts`, `ArchitectureTests/Rules.cs`, `DatabaseFixture.cs`, `AppHost.cs`, `Directory.Packages.props`, `Origin.slnx`, `e2e/apps.spec.ts` and `tools/verify.mjs`.

Modules still expose only their `IModule` class. OperatorCli uses Identity through `IOperatorAdministration` in BuildingBlocks.

### 5.2 Audit

- The Audit module owns `audit.records` and its migration. Other modules map the same `AuditRecord` in their own DbContext, excluded from migrations, so one `SaveChanges` writes the change and the record.
- This shared mapping is an approved exception to the rule that each module uses only its own schema. It permits append only.
- Columns: `id` (UUIDv7), `occurred_at`, `actor_type`, `actor_id`, `action`, `target_type`, `target_id`, `scope_type`, `scope_id`, `outcome`, `reason`, `changes` (JSONB), `trace_id`. Indexes: time and ID; actor and time; target and time.
- The init script grants the API role full row access to new tables by default. The Audit migration therefore revokes `UPDATE` and `DELETE` on this table.
- No retention job exists. BRD-VAL-05 must set the period before real data.

First actions: `operator.added`, `operator.reset`, `operator.revoked`, `operator.signed_in`, `operator.sign_in_failed`, `operator.recovery_code_used`, `operator.authenticator_enrolled`, `operator.signed_out`, `access.denied`, `audit.read`.

### 5.3 Identity data

Schema `identity`: users, roles and user roles from ASP.NET Core Identity, plus `sessions`, `recovery_codes`, `setup_codes` and `data_protection_keys`. Identity types stay in `Infrastructure/`, because domain types may not depend on ASP.NET Core.

- A session holds its account, stage, creation, last activity, expiry, revocation and, during enrollment, the unconfirmed authenticator secret, encrypted. Stages are `mfa_required`, `enrolling`, `setup` and `active`. Only `active` satisfies a permission. Other stages expire after 10 minutes.
- Last activity is saved at most once a minute. Reading the session does not count as activity.
- Each account stores its failed-attempt count, lockout end and last accepted authenticator time step. Code use and these three fields are written only by conditional updates, so concurrent requests cannot both succeed. Identity saves must not write them, because a save of an older copy would undo a count.
- Identity stores authenticator secrets and recovery codes as plain text by default. A custom user store encrypts the secret with Data Protection. Recovery and setup codes are our own records, stored as SHA-256 hashes. Identity's recovery codes are not used.
- Authenticator codes are checked by our own RFC 6238 check: 6 digits, 30 seconds, one step either way. A code is accepted only if its time step is later than the last accepted one. Identity's authenticator token provider accepts a code twice and across two steps either way, so it is not used.
- Enrollment keeps the new secret on the session. A correct code saves it through the user store, because `UserManager` can only generate and save a key at once.

### 5.4 API

All paths start with `/api/v1/admin`.

| Method and path | Session needed | Result |
| --- | --- | --- |
| `GET /auth/csrf` | None | CSRF token |
| `POST /auth/sign-in` | None | Email and password; starts `mfa_required` |
| `POST /auth/verify-code` | `mfa_required` | Authenticator code; starts `active` |
| `POST /auth/recovery-code` | `mfa_required` | Uses one code; starts `enrolling` |
| `POST /auth/setup` | None | Email and setup code; starts `setup` |
| `GET /auth/enrollment` | `enrolling` or `setup` | Authenticator secret and URI, the same for one session |
| `POST /auth/enrollment` | `enrolling` or `setup` | Code, plus a new password in `setup`; returns 10 recovery codes once and starts `active` |
| `GET /auth/session` | Any | Stage, email and expiry |
| `POST /auth/sign-out` | Any | Ends the session |
| `GET /audit-records` | `active` with `audit.read` | Page of records, 50 by default and 100 at most, with a cursor |

- Error codes: `sign_in_failed` and `authentication_required` (401), `permission_denied` and `csrf_invalid` (403), `code_invalid` (400), `rate_limited` (429).
- All responses here use `Cache-Control: no-store`.
- `GET /platform/status` (existing) becomes explicitly public.
- The api-client fetches the CSRF token and sends it as a header on unsafe requests. It fetches a new one when the session stage changes. It never retries a mutation.

### 5.5 Security settings

- **Password:** 12 to 128 characters, no composition rules, ASP.NET Core Identity hashing.
- **Lockout:** 5 failures lock the account for 15 minutes. Password, authenticator and recovery failures share the count. Success at the final step resets it. Each attempt is counted in the database before the secret is checked, and given back if that step succeeds, so parallel guesses cannot exceed the limit. Identity's lockout methods are not used, because they lose counts from parallel requests.
- **IP limit:** 20 authentication requests per minute per IP on each API instance. Forwarded addresses are trusted only from configured proxies.
- **Setup code:** 128 random bits, single use, expires after 30 minutes. Interrupting setup does not use it up; completing setup does.
- **Host separation:** the cookie name is specific to the admin portal, and admin endpoints accept unsafe requests only from the configured admin origin.
- Locally, the portals stay on `localhost`. Ports share cookies, so a page on the roaster portal can read admin data while an operator is signed in, and the storefront server receives the admin cookie. This is accepted for local synthetic data only.
- Cookie-policy middleware adds the Secure flag, because ASP.NET Core antiforgery fails on plain HTTP when set to always Secure. Local HTTPS is not needed.
- Data Protection uses a fixed application name, so all API instances can read the same cookies.
- Lockout lets an attacker block a known operator for 15 minutes at a time. The server command does not remove a lockout without a full reset.

### 5.6 Operator command

```text
OperatorCli add    --email <email> --by <name> --reason <text>
OperatorCli reset  --email <email> --by <name> --reason <text>
OperatorCli revoke --email <email> --by <name> --reason <text>
```

- `add` and `reset` print the setup code once to the terminal.
- `reset` also clears the password. Otherwise a stolen password would be enough to enroll a new authenticator.
- It connects with the API database role. Access to the server and that connection string is the control, so production access rules must be agreed before launch.
- The audit actor is `server_command` with the `--by` name. That name is declared, not verified. Reasons are 10 to 300 characters and must not contain secrets.

### 5.7 Telemetry

- Allowed telemetry fields are explicit: route, status, error code, reason code, duration, trace ID, and for failures the exception type, SQLSTATE and stack frames. Emails, IDs from requests, reasons and bodies are excluded.
- Exception messages are never exported or printed by the API, because database and parsing errors can repeat submitted values. This applies even with EF Core sensitive logging and Npgsql error details off, which stay off.
- `ExceptionHandler` logs the exception type, SQLSTATE, stack frames and trace ID, never the exception object. Other API code follows the same rule.
- The API and OperatorCli turn off the `Microsoft.EntityFrameworkCore` `Query`, `Update` and `Database.Command` log categories. MigrationService keeps them, since it takes no user input.
- `ServiceDefaults` replaces any span that carries an exception event with a span that keeps only parent, timing, error status, database system and SQLSTATE.
- Add Npgsql tracing (`Npgsql.OpenTelemetry` 11.0.0) so database time appears in the request trace, without parameter values.
- Metrics count sign-in outcomes, denials, rate limits and CSRF failures. Labels use fixed values only.
- `ops/alerts/r1.json` holds one synthetic rule: 20 failed sign-ins in 5 minutes. It names an owner role, a threshold and a runbook. A test evaluates it against exported metrics. It is not an approved production threshold. The alert test exports metrics with delta temporality. Production temporality is decided with real alerting (TVAL-16).

### 5.8 Admin portal

```text
Sign in  ->  Authenticator code  ->  Admin home
                    |
                    +-> Recovery code -> Enroll authenticator -> Recovery codes -> Admin home
Setup code -> Enroll authenticator + password -> Recovery codes -> Admin home
```

- All copy is Thai. Forms use React Hook Form, Zod and `@origin/ui`, with states for loading, error, expired session and rate limit.
- Enrollment shows a QR code made in the browser with `qrcode.react` 4.2.0 and the same secret as text. The secret is never sent to another service.
- Recovery codes can be copied or downloaded. The operator confirms they are saved before continuing.
- Codes can be pasted, use `autocomplete="one-time-code"` and have no time limit in the page itself.
- A 401 clears cached private data and returns to sign-in. The portal shows what the server reports and makes no permission decisions.

### 5.9 Migration and rollback

Changes only add tables. The previous API version still runs against the new schema, so application rollback is safe. Rolling back removes sign-in but grants no access, because the earlier API has no admin endpoints.

## 6. Implementation Chunk Plan

One chunk per `cp-implement-spec` run. E01 to E03 use disposable code outside the repository. If a result changes a criterion, contract or design here, revise this spec first.

| Chunk | Scope and paths | Needs | Criteria | Focused verification | Done when |
| --- | --- | --- | --- | --- | --- |
| E01 | Disposable cookie, CSRF, host and key checks | — | TSP-03-E01 to E04 | Two browsers through the Vite proxy; two API instances | The owner accepts the cookie, CSRF and local HTTPS approach |
| E02 | Disposable MFA, recovery and bypass checks | E01 | TSP-14-E01 to E05 | Two authenticator apps; denied bypass attempts | The owners accept the MFA approach, recovery policy and packages |
| E03 | Disposable telemetry checks | — | TSP-16-E01 to E04 | Marker search in exported signals; alert sample | The owner accepts the redaction and alert approach |
| C01 | `BuildingBlocks/Auditing`, Audit module and migration, architecture rules | E03 | TF-14-TC01 to TC03, TC08 | Integration tests for rollback and database rights | Records commit with changes and the API role cannot alter them |
| C02 | `ServiceDefaults`, `BuildingBlocks/Http/ExceptionHandler.cs`, WebApi log filters, metrics, `ops/alerts`, telemetry tests | E03, C01 | TF-14-TC07 | Marker tests that force database and parsing errors, and search exported logs, traces, metrics and console output; correlation and alert tests | No marker appears in any exported signal or console output |
| C03 | Identity tables (`Microsoft.AspNetCore.Identity.EntityFrameworkCore` 11.0.1), encrypting user store, keys, `IOperatorAdministration`, OperatorCli, OperatorCli log filters | E02, C01 | TF-06-TC08, TC09, TC11 | Command, storage and startup tests | Operators can be added, reset and revoked with audit records |
| C04 | Sessions, auth endpoints, authenticator code check, atomic attempt counting, pending enrollment secret, CSRF, throttling, authorization, audit search, API contract | C02, C03 | TF-06-TC01 to TC07, TC10; TF-14-TC04 to TC06; API side of US-004-AC01 to AC09 | Integration tests with a fake clock and concurrent requests, including code reuse and parallel guesses; `api:check`; `api:compat` | Every bypass attempt is denied through the API |
| C05 | `api-client` CSRF support, admin `session` and `setup` features, `qrcode.react` | C04 | Portal side of US-004-AC01 to AC05 and AC08; TF-06-TC04 | Lint, types, Vitest and build | Each flow and error state works accessibly |
| C06 | AppHost synthetic operator, Playwright flows, `verify.mjs`, README, `docs/core-rules.md` | C05 | US-004-AC01 to AC09; recheck all | Full section 7 run from a clean checkout | Every criterion passes together |

E01 and E03 can run in either order. Owner decisions follow E01, E02 and E03. Integration checkpoints follow C04 (secure API) and C06 (everything).

For browser tests, AppHost adds a synthetic operator only in Development and only when `verify.mjs` asks. The setup code goes to a temporary file that is then deleted, never to a log.

## 7. Verification

| Check | Command | Covers |
| --- | --- | --- |
| Evidence review | Owner reviews E01 to E03 results | TSP-03, TSP-14, TSP-16 |
| .NET build and tests | `dotnet test --configuration Release` | TF-06, TF-14, US-004 API behavior |
| API contract | `npm run api:check` and `npm run api:compat` in `src/Frontend` | API changes |
| Frontend | `npm run lint`, `format:check`, `typecheck`, `test` and `build` in `src/Frontend` | US-004 portal |
| Browser flows | `npm run test:e2e` in `src/Frontend` with AppHost running | US-004, accessibility |
| Registry | `python docs/scripts/spec_index.py validate --all` | Spec metadata |
| Everything | `node tools/verify.mjs` | Final check for every item |

## 8. Decisions, approvals and risks

### Confirmed on 2026-12-27

1. #91, #102 and #104 join this slice as evidence items limited to local proof. Section 1 lists the deferred parts.
2. Operators use an authenticator app with single-use recovery codes.
3. Operators are managed by an audited server command.
4. R1 has one Operator role, with named permissions on endpoints.
5. Sessions end after 30 idle minutes or 8 hours.
6. Audit records use one shared, append-only table.
7. Audit reads are API only.
8. Failed sign-ins store the account ID and reason, without email or IP address.

9. TSP-03 is accepted. The portals stay on `localhost`, and TSP-03-E02 covers unsafe requests only. Retail Firefox and Safari were not tested.
10. TSP-16 is accepted with the redaction changes in §5.7. Database error messages are not available in API logs. The Aspire dashboard and CloudWatch were not tested.
11. TSP-14 is accepted. ASP.NET Core Identity is kept with the changes in §5.3 and §5.5. Enrollment and sign-in passed with Google Authenticator and Microsoft Authenticator.
12. An abandoned recovery enrollment leaves the recovery code used.

### Approval

The technical owner approved revision 1, including its criteria, design and chunk plan, on 2026-12-27, and confirmed that the founder accepts the access and recovery rules in section 3. This approval does not accept any evidence result. E01, E02 and E03 each need their own decision.

The technical owner approved revision 2 on 2026-12-27. It records the E01 decision and narrows TSP-03-E02.

The technical owner approved revision 3 on 2026-12-27. It records the E03 decision and changes the telemetry design and the scope of C02 and C03.

The technical owner approved revision 4 on 2026-12-27, and confirmed that the founder accepts the recovery rule in item 12. It records the E02 decision and changes the sign-in design and the scope of C03 to C05.

### Risks

- CI (R1-FS22) does not exist yet. The plan recommends it before this slice, but does not require it.
- Authenticator codes can be phished. Passkeys can be added later.
- One operator with no second person means recovery depends on server access.
- TVAL-03, TVAL-04, TVAL-16, BRD-VAL-01 and BRD-VAL-05 stay open. This slice covers only their local operator parts and does not approve real data.
- BRD 1.3 and TDD 1.3 are not formally signed off, and Architecture 0.6 cites older versions of them. Approval here accepts them as the baseline for this slice only.
