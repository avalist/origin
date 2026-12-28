---
revision: 4
core_baseline: "PRODUCT-0.7/ARCHITECTURE-0.6/BRD-1.3/TDD-1.3/R1-PLAN-2.1"
status: ready
planned_slice: R1-FS03
stories:
  "95":
    kind: spike
    story_revision: 2
    depends_on: ["89"]
    dependency_revisions: {"89": 4}
  "96":
    kind: spike
    story_revision: 2
    depends_on: ["95"]
    dependency_revisions: {"95": 4}
  "98":
    kind: spike
    story_revision: 2
    depends_on: ["96"]
    dependency_revisions: {"96": 4}
  "72":
    kind: technical
    story_revision: 2
    depends_on: ["69", "95"]
    dependency_revisions: {"69": 4, "95": 4}
  "73":
    kind: technical
    story_revision: 1
    depends_on: ["72", "96"]
    dependency_revisions: {"72": 4, "96": 4}
  "85":
    kind: technical
    story_revision: 1
    depends_on: ["69", "77"]
    dependency_revisions: {"69": 4, "77": 4}
  "76":
    kind: technical
    story_revision: 1
    depends_on: ["73", "85", "98"]
    dependency_revisions: {"73": 4, "85": 4, "98": 4}
  "62":
    story_revision: 1
    depends_on: ["85", "4"]
    dependency_revisions: {"85": 4, "4": 4}
---

# R1-FS03 — Platform operations and stage controls

## 1. Objective, scope and non-goals

Real activities stay off until an operator records the founder's authorization, and an operator can pause them at once. Background work survives crashes, and its failures are visible. Operators get a notice when an activity is paused or reopened.

| Item | Included outcome |
| --- | --- |
| TSP-07 (#95) | Local evidence for a separate worker using our own PostgreSQL dispatcher |
| TSP-08 (#96) | Local evidence for outbox crash, replay, duplicate and ordering behavior |
| TSP-10 (#98) | Local evidence for email sending, retry and failure through SMTP |
| TF-09 (#72) | Separate worker process with bounded, restartable work |
| TF-10 (#73) | Transactional outbox, receipts, retry, failed-work list and replay |
| TF-22 (#85) | Approval records and the activity check used by API endpoints and jobs |
| TF-13 (#76) | Notices, versioned templates and email sending |
| US-062 (#62) | Admin screen to approve, pause, reopen and revoke activities |

Not included:

- Real authorization of any activity. Local records are synthetic.
- The activities themselves. No business endpoint is gated yet, so a test module proves the check.
- Hangfire and its dashboard, scheduled jobs, and any campaign, membership, commerce or payment activity.
- Screens for failed work or the notice inbox. Both are API only.
- A real email provider, sending domain, bounce events, notice preferences and the full notice matrix.
- Category scope, AWS resources and new Playwright tests.

### Evidence deferred to later items

| Evidence | Owner |
| --- | --- |
| Real provider, domain, bounces and recipient policy | TVAL-11 and BRD-VAL-06, before real email |
| Worker sizing and database load on AWS | TSP-11 (#99), TF-18 (#81) |
| Full restore drill using the recovery hold | TF-19 (#82), TSP-17 (#105) |
| Check that a brand ID exists | R1-FS04 |
| Publication version acknowledgement with the CMS | TF-11 (#74) |
| Trace correlation through the CMS | TF-11 (#74) |

## 2. Traceability and prerequisites

| Item | Source |
| --- | --- |
| TSP-07, TSP-08, TSP-10 | TDD 1.3 §13.3; TVAL-08, TVAL-09, TVAL-11 |
| TF-09, TF-10 | TDD 1.3 §§3.3, 6.2; D12 (changed, see section 8), D13 |
| TF-13 | TDD 1.3 §6.3; D15; BRD-D23 |
| TF-22 | TDD 1.3 §§9.4, 13.6; BRD 1.3 §10.1; SR-PD03, SR-PD04 |
| US-062 | BRD 1.3 §§4.2 (BR-R1-10), 10.1; AP-D08 |

External prerequisites are #4, #69, #77 and #89, pinned at revision 4. They are closed in GitHub and merged to `main` in PRs #130 and #131.

Internal order: TSP-07 → TSP-08 → TSP-10; TSP-07 → TF-09; TF-09 and TSP-08 → TF-10; TF-22 → US-062; TF-10, TF-22 and TSP-10 → TF-13.

The three spikes do not block approval of this spec. Each blocks the chunks that depend on it.

## 3. Business rules and acceptance

- An activity is denied unless a current approval allows it. A role or permission alone never enables one.
- An operator can pause alone, with a reason. Approving and reopening also need the founder's authorization: name, date and evidence reference. The system records this statement and cannot verify it.
- A pause wins over every approval. A pause of the whole activity also covers every brand.
- An approval of the whole activity covers every brand that is not paused. An approval for one brand works without one for the whole activity.
- Revoking an approval ends it. Revoking the whole activity's approval also revokes its brand approvals.
- Complaint access and appeal access are separate activities. Pausing anything else never affects them. Pausing one of them requires naming the safe alternate channel.
- An approval may have an end date. History is never edited or deleted.

### Activities

| Code | Covers | Brand scope |
| --- | --- | --- |
| `brand_onboarding` | Real invitations, verification and agreements | Yes |
| `public_publishing` | Listing approval, public pages, media and outbound links | Yes |
| `visitor_events` | Visitor event collection and aggregation | No |
| `consumer_accounts` | Registration, favorites, follows and feed | No |
| `complaint_access` | Complaint intake and existing case access | No |
| `appeal_access` | Brand appeals and existing remedy work | No |

Campaigns, paid membership and commerce have no code. A request naming one is rejected as unknown.

### US-062 scenarios

```gherkin
Scenario: US-062-AC01 Operator records an approval
  Given an activity without an approval
  When an operator submits its gates, policy version, evidence and the founder's authorization
  Then the activity is allowed in this environment
  And the approval is in the history and audited

Scenario: US-062-AC02 Missing authority blocks the activity
  Given an activity whose approval is missing, expired, revoked or for another environment
  When someone attempts the activity
  Then it is denied, whatever their role

Scenario: US-062-AC03 Approval for one brand does not cover another
  Given only brand A is approved for onboarding
  When onboarding is attempted for brand B
  Then it is denied

Scenario: US-062-AC04 Operator pauses an activity
  Given an approved activity
  When an operator pauses it with a reason
  Then the next request and the next job for it are denied
  And the pause is audited

Scenario: US-062-AC05 Safe case access continues
  Given complaint access and appeal access are approved
  When every other activity is paused
  Then complaint access and appeal access are still allowed

Scenario: US-062-AC06 Pausing case access needs an alternative
  When an operator pauses complaint access without naming a safe alternate channel
  Then the pause is refused with an explanation

Scenario: US-062-AC07 Reopening needs founder authorization
  Given a paused activity
  When an operator reopens it without the founder's name, date and evidence reference
  Then it stays paused
  And with them, it returns to its earlier approval and the reopening is audited

Scenario: US-062-AC08 Someone without permission is denied
  Given a person without an active operator session
  When they read or change stage controls
  Then access is denied

Scenario: US-062-AC09 Two operators act at once
  Given two operators opened the same activity
  When one pauses it and the other then submits an approval, reopening or revocation from the old page
  Then the second change is refused and the activity stays paused
```

## 4. Technical completion and evidence criteria

### TSP-07

- **Question:** can our own dispatcher in a separate worker replace Hangfire for R1?
- **Timebox:** 1 person-day. **Decision owner:** technical owner.
- **Fallback:** test Hangfire with PostgreSQL storage, then revise this spec.
- **TSP-07-E01** — Work left by a killed worker is finished after a restart. The time to recover is recorded.
- **TSP-07-E02** — Two workers running together share the work, and each item has one current lease holder.
- **TSP-07-E03** — Concurrency and database connections stay under a set limit during a backlog.
- **TSP-07-E04** — The worker's database role can do its work, and cannot change schemas or alter audit records.
- **TSP-07-E05** — The result compares this approach with Hangfire on license, effort and missing features, and lists later R1 needs for scheduled jobs.

### TSP-08

- **Question:** does the claim, receipt and retry design hold under crashes, duplicates and wrong order?
- **Timebox:** 2 person-days. **Decision owner:** technical owner.
- **Fallback:** change the claim or receipt design before TF-10 starts.
- **TSP-08-E01** — A change and its event are saved together or not at all.
- **TSP-08-E02** — Crashes before the handler, after its commit, after an external call and before the acknowledgement are each forced. Database effects happen once. Any repeated external call is recorded.
- **TSP-08-E03** — A worker whose lease expired cannot acknowledge or fail an item that another worker now holds.
- **TSP-08-E04** — An older event arriving after a newer one does not overwrite newer state.
- **TSP-08-E05** — An item that always fails, or always kills the worker, ends as failed and does not block others.

### TSP-10

- **Question:** can email be sent and retried through SMTP without leaking data or hiding failure?
- **Timebox:** 1 person-day. **Decision owner:** technical owner.
- **Fallback:** another SMTP library, or notices without email and manual follow-up.
- **TSP-10-E01** — Thai subject and body arrive correctly in Mailpit as text and HTML.
- **TSP-10-E02** — Simulated temporary failures, permanent refusals and timeouts are told apart.
- **TSP-10-E03** — Addresses, message text and server replies appear in no log, trace, metric or stored error.
- **TSP-10-E04** — The result states when a duplicate email is possible, and what "accepted by the server" does not prove.
- **TSP-10-E05** — MailKit and Mailpit versions and licenses are recorded.

### TF-09

- **TF-09-TC01** — Background work runs only in the worker process. A test fails if the API registers the dispatcher.
- **TF-09-TC02** — Work continues after a worker stops, crashes or loses the database, without manual steps.
- **TF-09-TC03** — Concurrency, handler time and database connections have configured limits.
- **TF-09-TC04** — The worker uses its own database login. It cannot change schemas or alter audit records or stage history.
- **TF-09-TC05** — The worker exposes only `/health` and `/alive`. Health fails when the database is unreachable or the dispatcher has stopped looping.
- **TF-09-TC06** — One trace links the request, its outbox item and the work done for it. The R1-FS02 redaction rules hold in the worker.

### TF-10

- **TF-10-TC01** — A module's change, audit record and outbox item commit together or not at all.
- **TF-10-TC02** — Handling the same event twice, also at the same time, changes the database once.
- **TF-10-TC03** — Only the current lease holder can finish or fail an item.
- **TF-10-TC04** — A failed item is retried after growing delays and is marked failed after 8 attempts. A permanent failure is marked failed at once. A crash counts as an attempt.
- **TF-10-TC05** — When one of several handlers fails, the retry does not repeat the ones that succeeded.
- **TF-10-TC06** — A version-aware handler ignores an event older than the state it holds.
- **TF-10-TC07** — Operators with permission can list failed and quarantined items and replay one with a reason. The list shows no payload. Replay is audited, and receipts and activity checks still apply.
- **TF-10-TC08** — Stored errors hold only a fixed code, exception type and SQLSTATE.
- **TF-10-TC09** — A failed item or an old waiting item triggers the synthetic alert. Normal traffic does not.
- **TF-10-TC10** — Processed items are deleted after 7 days. Failed and quarantined items are kept.
- **TF-10-TC11** — An item that kills the worker every time ends as failed with the code `worker_lost`. Items that ran beside it still finish.

### TF-22

- **TF-22-TC01** — The check denies when an approval is missing, expired, revoked, paused, for another brand, for another environment or from an earlier recovery period. Each case has a test.
- **TF-22-TC02** — The check reads the database every time. If the read fails, the activity is denied.
- **TF-22-TC03** — A test endpoint and a test job are both denied right after a pause.
- **TF-22-TC04** — A denied caller gets one general error. The reason appears only in a metric with fixed labels and on the admin screen.
- **TF-22-TC05** — Stage history can be added and read, never changed or deleted, by the API and worker roles.
- **TF-22-TC06** — During a recovery hold no activity is allowed and no background work starts. Missing or invalid settings count as a hold. The separate case-access setting is the only exception, and it still needs its own approval.
- **TF-22-TC07** — After a new recovery period starts, restored approvals no longer allow anything and restored outbox items are quarantined. Restored pauses still apply.
- **TF-22-TC08** — A pause succeeds even when another change to the same activity happens at the same time.

### TF-13

- **TF-13-TC01** — Pausing or reopening an activity creates one notice and one email for each active operator, even if the event is handled twice.
- **TF-13-TC02** — Notices and emails name the activity and the action. They contain no reason, evidence, founder name or brand ID.
- **TF-13-TC03** — Each notice keeps its template key and version, so an old notice reads the same after a template changes.
- **TF-13-TC04** — Operators can read only their own notices, mark them as read and refetch them.
- **TF-13-TC05** — Every email attempt is recorded with its time and result, without the address. "Accepted" is never shown as delivered.
- **TF-13-TC06** — An email failure never undoes the pause or reopening. It appears in the failed-work list.
- **TF-13-TC07** — An operator revoked before sending gets no email.
- **TF-13-TC08** — Outside Development, sending requires TLS and credentials, and stays off unless configured. In Development only a loopback host is accepted.
- **TF-13-TC09** — The email provider is chosen by configuration. A test provider can replace SMTP without changing notices, templates or retry code, and only the SMTP provider uses MailKit. An unknown provider name stops the worker at startup.

## 5. Solution design

Paths are new unless marked existing.

### 5.1 Structure

```text
src/
  Aspire/BackgroundJobs/      # worker host
  BuildingBlocks/
    Outbox/                   # item, receipt, mapping, dispatcher, IOutboxAdministration
    Stages/                   # Activity, IActivityGate, RequireActivity, recovery settings
    Security/                 # existing; adds IOperatorDirectory and permissions
  Modules/
    Operations/               # stage controls and failed-work endpoints
    Notification/             # notices, templates, email adapter
  Frontend/apps/system-admin/src/features/stage-controls/
tests/WebApi.IntegrationTests/{Outbox,Operations,Notification}/
```

Existing files that change: `Program.cs` in WebApi and MigrationService, `AppHost.cs`, `01-roles-and-databases.sql`, `ServiceDefaults/Extensions.cs`, `BuildingBlocks/Security/Permissions.cs`, `AuditActions.cs`, `ModuleListTests.cs`, `Rules.cs`, `DatabaseFixture.cs`, the test `ReferenceModule`, `Directory.Packages.props`, `Origin.slnx`, and `SessionGate.tsx` and `HomePage.tsx` in system-admin.

Modules still expose only their `IModule` class. They meet through interfaces in BuildingBlocks: Operations implements `IActivityGate`, and Identity implements `IOperatorDirectory`, which lists active operators and gives one operator's address at sending time.

### 5.2 Outbox

The starting point is nexio's outbox. Three parts change: work runs outside the claiming transaction, receipts are added, and exception messages are not stored.

- Each module that publishes events has its own `outbox_messages` table in its schema. Each module that handles events has its own `handler_receipts` table.
- Item columns: `id` (UUIDv7, also the event ID), `type`, `payload` (JSONB), `aggregate_id`, `aggregate_version`, `occurred_at`, `recovery_period`, `trace_parent`, `attempts`, `next_attempt_at`, `lease_id`, `lease_until`, `processed_at`, `failed_at`, `error_code`. A partial index covers waiting items.
- `type` is a stable name with a version, such as `operations.activity_paused.v1`, not a .NET class name.
- **Claim:** one short statement picks due items with `FOR UPDATE SKIP LOCKED`, sets a new lease and adds one attempt. No transaction stays open during the work.
- **Finish or fail:** an update that also checks `lease_id`. If it changes no row, the lease was lost and the result is dropped.
- **Receipt:** a row for event and handler, saved in the same transaction as the handler's database changes. The primary key stops a second run.
- Lease and retry times use the database clock, so differences between server clocks do not matter.
- An expired lease makes an item due again. If it has no attempts left, the claim step marks it failed with the code `worker_lost`.
- An item whose lease expired runs alone: the worker takes no new items, lets running ones finish, then runs it by itself. Otherwise an item that kills the worker would use up the attempts of the items beside it.
- Just before an external call, the handler checks that it still holds the lease. A worker that was frozen and woke up would otherwise repeat the call.
- An unknown type is retried like any failure, so a worker that is briefly older than the API does not lose events.
- No order is guaranteed. A handler that keeps state compares `aggregate_version`.
- Delivery is at least once. Nothing here claims exactly-once for email or other external calls.

| Setting | Default |
| --- | --- |
| Poll interval when idle | 2 seconds |
| Items worked on at once | 4 |
| Handler time limit | 30 seconds |
| Lease | 2 minutes |
| Attempts | 8 |
| Delay between attempts | 30 seconds, doubling up to 1 hour, with random variation |
| Database connections for each worker process | 10 |

### 5.3 Worker

- `Origin.BackgroundJobs` is a small web host, because modules register services that need one. It maps only the two health endpoints, not module endpoints.
- It registers the same modules as the API. `ModuleListTests` covers all three hosts.
- The init script adds a `business_worker` login that is a member of `business_app`. It inherits the same table rights and limits, including the audit restrictions, and has a connection limit of 20. All workers share that limit, so it leaves room for two workers to overlap during a deployment.
- On shutdown it stops claiming and gives running work 20 seconds. Anything unfinished returns when its lease ends.
- Log and span rules from R1-FS02 §5.7 apply, including `HideDatabaseErrorMessages`.

### 5.4 Stage controls

Schema `operations`:

- `stage_states`: one row per activity and optional brand, with the current approval, the current pause and a `version`. A unique index treats a missing brand as a value.
- `stage_history`: one row per change with the full values, actor and time. The migration revokes `UPDATE` and `DELETE` from `business_app`.
- An approval holds environment, recovery period, gates (`L1`, `L2`), policy version, evidence reference, founder name, authorization date and optional end date.
- Approve, reopen and revoke need the version the operator saw, and return 409 if it changed. Pause needs no version and retries on conflict. Pausing twice succeeds and records only the first pause.
- Reopening only lifts the pause. If the approval has expired, been revoked or belongs to an earlier recovery period, a new approval is needed.
- State, history, audit record and outbox item are saved together.

`IActivityGate.CheckAsync(activity, brandId?)` evaluates in this order:

1. Recovery settings are valid and there is no hold for this activity.
2. The whole activity is not paused.
3. The brand, if given, is not paused.
4. The brand or the whole activity has a current approval for this environment and recovery period.

Endpoints use `RequireActivity(activity)`, or call the gate when the brand is known only inside the handler. Jobs call it just before each effect. There is no cache. A request that passed the check just before a pause may still finish.

### 5.5 Recovery settings

These live in environment configuration, so restoring a database cannot change them.

| Setting | Values |
| --- | --- |
| `Operations:Environment` | Name stored on approvals, such as `local` |
| `Operations:RecoveryHold` | `off`, `on`, or `except_case_access` |
| `Operations:RecoveryPeriod` | Any label. Change it after a restore |

- `except_case_access` keeps the hold but lets `complaint_access` and `appeal_access` through if they are approved in the current period.
- During a hold operators can still sign in, read, pause and record approvals. Approvals take effect when the hold ends.
- AppHost supplies values for local use with the hold off. No other default exists.

### 5.6 Notices and email

Schema `notification`: `notices` (unique by event and account), `emails` (one per notice), `email_attempts`, `outbox_messages` and `handler_receipts`.

```text
pause saved -> operations outbox -> notices + emails + notification outbox -> send -> attempt result
```

- Saving notices publishes `notification.email_requested.v1` for each email, holding only the email ID.
- The sender checks that the operator is still active, asks Identity for the address, records a started attempt, checks its lease, sends, and records the result. An attempt left as started means the outcome is unknown. The retry may send a second copy with the same Message-ID.
- Every provider returns one of these results and a fixed code. No server reply or exception text is stored or logged, because MailKit's exceptions contain the address.

| Result | When, for SMTP | Next step |
| --- | --- | --- |
| `accepted` | The server confirmed the message, even if the connection then drops | Done |
| `rejected` | A 5xx reply for the recipient or the message | Failed at once |
| `temporary_failure` | Any other failure before the content is sent, or a 4xx reply. Includes sign-in, TLS and a refused sender, which are usually our own setup | Retry |
| `unknown` | Timeout or lost connection after the content started | Retry, so a second copy is possible |

- Codes are `smtp_` plus the status, `timeout`, `connection`, `tls` and `authentication`. Another provider adds its own fixed codes.
- One send may take at most 20 seconds, which is less than the handler limit.
- Templates are Thai, versioned and kept in code. Old versions stay while notices use them.
- `IEmailSender` is the only thing the rest of the module knows about sending. Its message and result name no provider. Each provider has its own folder under `Infrastructure/Email/`.
- `Email:Provider` selects the provider. The only value now is `smtp`, built with MailKit 5.2.0. Without a provider, email stays off and notices still work.
- SMTP settings are host, port, TLS mode, user name, password, sender address and sending host name. The host name is set because MailKit otherwise puts the machine's name in each email. Emails use UTC dates and an `Auto-Submitted` header.
- For local use, AppHost starts Mailpit v1.35.1 and points the `smtp` provider at it.
- A later provider, such as Amazon SES, is a settings change if its SMTP endpoint is enough. Using its own API, for example for bounce events, means one new `IEmailSender`. Neither is part of this slice.
- Operator notices are not gated by an activity approval. They do wait during a recovery hold.

### 5.7 API

All paths start with `/api/v1/admin` and need an active operator session.

| Method and path | Permission | Result |
| --- | --- | --- |
| `GET /stage-controls` | `stage.read` | Every activity with its status, approval, pause, brands and version |
| `GET /stage-controls/{activity}/history` | `stage.read` | Paged history, optionally for one brand |
| `POST /stage-controls/{activity}/approve` | `stage.manage` | Records an approval |
| `POST /stage-controls/{activity}/pause` | `stage.manage` | Reason, plus alternate channel for case access |
| `POST /stage-controls/{activity}/reopen` | `stage.manage` | Reason and founder authorization |
| `POST /stage-controls/{activity}/revoke` | `stage.manage` | Reason |
| `GET /failed-work` | `work.read` | Paged failed and quarantined items: module, ID, type, times, attempts, error code |
| `POST /failed-work/{module}/{id}/replay` | `work.replay` | Reason. Resets attempts and moves the item to the current recovery period |
| `GET /notices` | `notice.read` | The operator's own notices, paged |
| `POST /notices/{id}/read` | `notice.read` | Marks one as read. Another operator's notice returns 404 |

- The Operator role gets all five permissions.
- Reasons are 10 to 300 characters. The brand ID goes in the body of a change.
- Error codes: `activity_unavailable` (403), `activity_unknown` (404), `stage_changed` (409), `item_not_replayable` (409), plus the existing validation and security codes.
- Audit actions: `stage.approved`, `stage.paused`, `stage.reopened`, `stage.revoked`, `work.replayed`.

### 5.8 Admin portal

```text
Home -> Stage controls
  +----------------------------------------------+
  | Recovery hold banner, only when it is on     |
  | Activity            Status         [Actions] |
  |   Brand exceptions  Status         [Actions] |
  | History of the selected activity             |
  +----------------------------------------------+
```

- All copy is Thai. Each status uses text as well as color: not approved, approved, paused, expired, revoked.
- Pause needs one form with a reason. Approve and reopen show the founder fields and say that the system does not verify them.
- Pausing `complaint_access` or `appeal_access` shows the alternate channel field.
- On `stage_changed` the form keeps its text, reloads the current status and asks the operator to check again.
- Loading, empty, error, expired session and keyboard use are covered. The page refetches after each change and every 60 seconds.
- `HomePage` links to the screen and no longer says that there are no tools.

### 5.9 Telemetry and alerts

- Metrics: items processed, retried and failed; age of the oldest waiting item; activity denials by activity and reason; email results. Labels use fixed values only.
- `ops/alerts/failed-background-work.json` and its runbook define one synthetic rule: any failed item, or a waiting item older than 15 minutes. It is not an approved production threshold.

### 5.10 Migration and rollback

Changes add two schemas and one database login. An existing local database must be recreated, because the init script runs only once. Rolling back the API and worker is safe: earlier code ignores the new tables and has no gated activity. Stop the worker before rolling back the API.

## 6. Implementation Chunk Plan

One chunk per `cp-implement-spec` run. E01 to E03 use disposable code outside the repository. If a result changes a criterion, contract or design here, revise this spec first.

| Chunk | Scope and paths | Needs | Criteria | Focused verification | Done when |
| --- | --- | --- | --- | --- | --- |
| E01 | Disposable worker and dispatcher | — | TSP-07-E01 to E05 | Kill, restart, two workers, backlog | The owner accepts the dispatcher in place of Hangfire |
| E02 | Disposable outbox failure checks | E01 | TSP-08-E01 to E05 | Forced crash at each point; duplicates; wrong order | The owner accepts the claim, receipt and retry design |
| E03 | Disposable email checks with Mailpit | E02 | TSP-10-E01 to E05 | Simulated SMTP failures; marker search | The owner accepts MailKit and the failure rules |
| C01 | `BuildingBlocks/Stages`, Operations module, migration, stage endpoints, API contract | — | TF-22-TC01, TC02, TC04, TC05, TC08; TC03 for endpoints; TC06 and TC07 for activities; API side of US-062-AC01 to AC09 | Integration tests with a fake clock, concurrent changes and each denial; `api:check`; `api:compat` | Every denial case is proven through the API |
| C02 | `BuildingBlocks/Outbox`, worker host, `business_worker` login, AppHost, architecture tests | E02, C01 | TF-09-TC01 to TC06; TF-10-TC01 to TC06, TC08, TC10, TC11; TF-22-TC03 for jobs; TC06 and TC07 for background work | Integration tests that kill the worker process, race two workers and repeat events | The E02 crash cases pass in repository code |
| C03 | Failed-work endpoints, metrics, alert and runbook | C02 | TF-10-TC07, TC09 | Replay, permission and alert tests | A failed item can be found and replayed safely |
| C04 | Notification module, `IOperatorDirectory`, stage events, MailKit, Mailpit | E03, C03 | TF-13-TC01 to TC09 | Integration tests with simulated failures and a replacement provider; marker search | A pause reaches Mailpit and the notice API once per operator |
| C05 | `stage-controls` feature, home page link | C01 | Portal side of US-062-AC01, AC04, AC06, AC07 and AC09 | Lint, types, Vitest and build | Each action and error state works |
| C06 | README, `docs/core-rules.md`, `docs/ARCHITECTURE.md` and TDD wording for D12 | C04, C05 | Recheck all | Full section 7 run from a clean checkout | Every criterion passes together |

C01 and C05 do not depend on any spike, so stage controls can be built while the evidence is gathered. Owner decisions follow E01, E02 and E03. Integration checkpoints follow C02 (durable work), C04 (pause to email) and C06 (everything).

## 7. Verification

| Check | Command | Covers |
| --- | --- | --- |
| Evidence review | Owner reviews E01 to E03 results | TSP-07, TSP-08, TSP-10 |
| .NET build and tests | `dotnet test --configuration Release` | TF-09, TF-10, TF-13, TF-22, US-062 API behavior |
| API contract | `npm run api:check` and `npm run api:compat` in `src/Frontend` | API changes |
| Frontend | `npm run lint`, `format:check`, `typecheck`, `test` and `build` in `src/Frontend` | US-062 portal |
| Manual portal check | With AppHost running: approve, pause and reopen by mouse and by keyboard; read the emails in Mailpit | US-062-AC01, AC04, AC06, AC07; TF-13-TC01, TC02 |
| Registry | `python docs/scripts/spec_index.py validate --all` | Spec metadata |
| Everything | `node tools/verify.mjs` | Final check for every item |

This slice adds no Playwright tests. The existing browser tests still run in `verify.mjs`, and change only if the new home page breaks them. The manual check result is reported in the C06 handoff.

## 8. Decisions, approvals and risks

### Confirmed on 2026-12-28

1. No new Playwright tests. .NET integration tests and Vitest stay.
2. #95, #96 and #98 join this slice as evidence items limited to local proof. Section 1 lists the deferred parts.
3. Our own PostgreSQL dispatcher replaces Hangfire. This changes TDD-D12, so TF-09 and TSP-07 move to source revision 2.
4. An operator records the founder's authorization to approve or reopen, and can pause alone. There is no Founder account.
5. Approvals and pauses apply to a whole activity or, optionally, one brand.
6. The portal gets the stage control screen only.
7. Email is proven through SMTP with local Mailpit.
8. Pause and reopen notices go to every active operator.
9. TSP-07 is accepted. Our own dispatcher replaces Hangfire, with the connection limits and database clock in §§5.2 and 5.3. A full 2-minute lease, graceful shutdown and AWS were not tested.
10. TSP-08 is accepted with two changes in §5.2: interrupted items run alone, and the lease is checked before each external call. The trial used plain SQL and shortened times, so C02 must prove the same cases through EF Core.
11. TSP-10 is accepted. Mailpit is the local mail server. SMTP is the first email provider, behind an interface so that another one, such as AWS, can replace it. A real provider, bounces and how emails look in mail apps were not tested.

### Approval

The technical owner approved revision 1 on 2026-12-28, including its criteria, design, chunk plan and the slice replan, and confirmed that the founder agrees to section 3 and to decision 3. This approval does not accept any evidence result. E01, E02 and E03 each need their own decision.

The technical owner approved revision 2 on 2026-12-28. It records the E01 decision and sets the worker connection limits and the clock used for leases.

The technical owner approved revision 3 on 2026-12-28. It records the E02 decision, changes how interrupted items run, and adds TF-10-TC11.

Revision 4 on 2026-12-28 follows the technical owner's reply to the E03 result: use Mailpit locally, and build SMTP as a provider that can be replaced later. It also records the failure rules proposed with that result, and adds TF-13-TC09.

### Risks

- An operator can enter a founder authorization that was never given. The audit trail shows who recorded it, but nothing prevents it.
- Brand IDs are not checked until R1-FS04, so a mistyped ID creates an approval or pause that affects nobody.
- An email can be sent twice if the worker crashes or freezes while sending, and acceptance by the mail server does not prove that it was read.
- Retries end after about 64 minutes. Emails caught in a longer mail outage are marked failed and need a replay by an operator.
- Without Hangfire, freshness reminders, overdue cases, report totals and data cleanup need a small scheduler in a later slice.
- Work interrupted by a crash can wait about 2 minutes, until its lease ends. An item that kills the worker every time takes at least 16 minutes to be marked failed.
- Without browser tests, the new screen's behavior in a real browser depends on the manual check.
- TVAL-08, 09, 11, 19 and 23 and BRD-VAL-01, 02, 04, 05, 06 and 07 stay open. This slice authorizes no real activity or data.
- BRD 1.3 and TDD 1.3 are not formally signed off, and Architecture 0.6 cites older versions of them. Approval here accepts them as the baseline for this slice only.
