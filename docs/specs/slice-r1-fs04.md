---
revision: 2
core_baseline: "PRODUCT-0.7/ARCHITECTURE-0.6/BRD-1.3/TDD-1.3/R1-PLAN-2.1"
status: ready
planned_slice: R1-FS04
stories:
  "70":
    kind: technical
    story_revision: 1
    depends_on: ["69"]
    dependency_revisions: {"69": 4}
  "8":
    story_revision: 1
    depends_on: ["76", "85", "4"]
    dependency_revisions: {"76": 4, "85": 4, "4": 4}
  "5":
    story_revision: 1
    depends_on: ["70", "8"]
    dependency_revisions: {"70": 2, "8": 2}
  "6":
    story_revision: 1
    depends_on: ["5"]
    dependency_revisions: {"5": 2}
  "7":
    story_revision: 1
    depends_on: ["6"]
    dependency_revisions: {"6": 2}
---

# R1-FS04 — Brand onboarding and team access

## 1. Objective, scope and non-goals

An operator registers a brand and invites its owner by email. The owner activates an account with an authenticator app, then invites staff, gives them limited rights and removes them. Nobody can see or change another brand's data.

Revision 2 redesigns the admin portal, so that operators can edit records with many sections and see the work that waits for them. It adds screens for functions that R1-FS02 and R1-FS03 delivered as API only. The API, data and business rules do not change.

| Item | Included outcome |
| --- | --- |
| TF-07 (#70) | Seller module, memberships and rights, brand sign-in, and access checks that take the brand from the server |
| US-008 (#8) | Operator registers a brand, invites its owner and sees the invitation and email status. Also carries the admin portal redesign: record pages, home, notices, failed work and audit records. |
| US-005 (#5) | The invited owner activates the right brand once, with an authenticator app |
| US-006 (#6) | The owner invites staff and sets their rights |
| US-007 (#7) | The owner removes staff, effective on their next request. Private evidence needs a verified authenticator. |

Not included:

- Real invitations or real personal data. Everything here uses synthetic data.
- Verification, evidence, agreements, official channels and brand states after activation (R1-FS05).
- The product, storefront, complaint, report and evidence features that staff rights refer to. Test endpoints prove the rights.
- Open sign-up, one person in several brands, and screens for owner handover by the owner.
- Self-service password reset, changing an email address, and deleting accounts or old invitations.
- Suspending a brand (governance slices), AWS resources and new Playwright flows.
- In the admin portal: bulk editing, sorting by column, charts, totals that the API does not give, managing operators, notice preferences, and menu items for features that do not exist yet.

### Evidence deferred to later items

| Evidence | Owner |
| --- | --- |
| Brand sign-in on separate hosts | TF-18 (#81) |
| Tenant isolation of files, CMS content, reports and exports | The slice that builds each one; TSP-19 (#107) for the whole |
| Retention of invited email addresses and unfinished accounts | BRD-VAL-05, before real data |
| Real email provider and domain | TVAL-11, BRD-VAL-06, before real email |

## 2. Traceability and prerequisites

| Item | Source |
| --- | --- |
| TF-07 | TDD 1.3 §§3.2, 3.3, 4.1, 7.1; TDD-D03, D18; TVAL-04 |
| US-008 | BRD 1.3 §6 FEAT-01, §10.1; PD-11; BRD-D06, D24; SR-PD04; BR-R1-10 |
| US-008 admin portal | US-062 (#62), TF-10 (#73) and TF-13 (#76) in R1-FS03; TF-14 (#77) in R1-FS02; `DESIGN.md`, Back office |
| US-005 | BRD 1.3 §6 Foundation and FEAT-01; BRD-D06, D07; BR-R1-02 |
| US-006 | BRD 1.3 §3; BRD-D07; BR-R1-02 |
| US-007 | BRD 1.3 §3; BRD-D07, D22; SR-TD05; staff proof deferred from TSP-14 (#102) |

External prerequisites are #4, #69, #76 and #85, pinned at revision 4. All are closed in GitHub and merged to `main`.

The admin portal also uses the API of #62, #73 and #77, delivered in R1-FS02 and R1-FS03 revision 4.

From this revision, section 5.8 replaces these parts of earlier specs. Their approved files stay as they are:

| Earlier text | Now |
| --- | --- |
| R1-FS02 §1: no admin screen for reading the audit trail | Section 5.8, Audit records |
| R1-FS03 §1 and decision 6: failed work and notices are API only, and the portal gets one screen | Section 5.8, Notices and Failed work |
| R1-FS03 §5.8: layout of the stage control screen | Section 5.8, Stage controls. The US-062 scenarios and rules still hold. |

Internal order: TF-07 and US-008 → US-005 → US-006 → US-007.

Section 8 settles the parts of BRD-VAL-01 and TVAL-04 that this slice needs: the staff rights, owner change and account recovery.

## 3. Business rules and acceptance

### Shared rules

- A brand has a name and one or more of four categories: coffee, tea, matcha and craft chocolate. The list shows how many brands each category has. About 12 is a target, not a limit.
- A brand has at most one owner. A person belongs to at most one brand at a time. An operator account cannot join a brand.
- Every brand account signs in with a password and an authenticator code, with the same session, lockout and recovery-code rules as operators.
- An invitation is for one email address, one brand and one role. It works once and for 7 days. Resending creates a new link, restarts the 7 days and stops the old link.
- Sending, opening and accepting an invitation need the `brand_onboarding` activity to be allowed for that brand. Signing in, changing rights and removing staff do not, so a pause never blocks removal.
- A brand can have at most 20 staff, counting waiting invitations, and can send at most 10 staff invitation emails in 24 hours.
- To change the owner, an operator invites a new owner to the same brand and gives a reason. The current owner keeps access until the new owner accepts, and then loses it at once.
- Someone who loses their password, or both the authenticator and the recovery codes, is reset by the server command after an identity check outside the system.

### Rights

| Code | Lets staff | Sensitive |
| --- | --- | --- |
| `products.manage` | Edit product drafts, price, availability and freshness | No |
| `storefront.manage` | Edit the storefront and brand updates | No |
| `complaints.reply` | Reply to the brand's complaints | No |
| `reports.read` | Read the brand's totals | No |
| `evidence.access` | Open private evidence | Yes |

The owner holds all five. Team, agreement, verification, official channels, appeals and ownership belong to the owner alone and cannot be given to staff. New staff can start with no rights.

### US-008 scenarios

```gherkin
Scenario: US-008-AC01 Operator invites an owner
  Given a registered brand that is allowed to onboard
  When an operator invites an owner by email
  Then the address receives one link for that brand
  And the operator sees the invitation as waiting, with its expiry and email status
  And the invitation is audited without the address

Scenario: US-008-AC02 Onboarding is not allowed
  Given brand onboarding is not approved, or is paused, for the brand
  When an operator sends or resends an invitation
  Then it is refused and no email is sent

Scenario: US-008-AC03 Email fails
  Given the mail server refuses the address or stays unavailable
  When the operator opens the brand
  Then the invitation shows that the email failed
  And the operator can resend it or withdraw it

Scenario: US-008-AC04 Operator withdraws an invitation
  Given a waiting invitation
  When the operator withdraws it
  Then its link stops working and the status shows it as withdrawn

Scenario: US-008-AC05 No open sign-up
  Given a person without an invitation
  When they try to create a brand account or register a brand
  Then no page or API lets them

Scenario: US-008-AC06 Someone without permission is denied
  Given a person without an active operator session, including a brand owner
  When they read brands or manage invitations
  Then access is denied

Scenario: US-008-AC07 Operator changes the owner
  Given a brand with an active owner
  When an operator invites a new owner with a reason and the new owner accepts
  Then the new owner has access and the old owner's next request is denied
  And both changes are audited

Scenario: US-008-AC08 The target is not a limit
  Given 12 registered brands
  When an operator registers another
  Then it is accepted and the category counts are updated
```

### US-005 scenarios

```gherkin
Scenario: US-005-AC01 New owner activates
  Given a waiting invitation and an address without an account
  When the owner opens the link, sets a password, confirms an authenticator code and accepts
  Then they see their recovery codes once and become the owner of that brand only
  And the acceptance is audited

Scenario: US-005-AC02 Existing account accepts
  Given a waiting invitation for an address that already has a brand account
  When its holder signs in with password and authenticator code and accepts
  Then they become the owner without creating a second account

Scenario: US-005-AC03 Link no longer works
  Given an invitation that expired, was withdrawn, was replaced or was already accepted
  When its link is opened or accepted
  Then it is refused with one general message and no membership changes

Scenario: US-005-AC04 Link is used twice at once
  When two requests accept the same invitation at the same moment
  Then exactly one succeeds and one membership exists

Scenario: US-005-AC05 Wrong person
  Given someone signed in with a different address
  When they try to accept the invitation
  Then it is refused and the invitation still works for the invited address

Scenario: US-005-AC06 Authenticator is required
  Given the owner has set up only a password, or has entered only a password
  When they try to accept or open a brand page or API
  Then access is denied

Scenario: US-005-AC07 Person cannot join
  Given the invited address belongs to an operator, a revoked account or an active member of another brand
  When they open or accept the link
  Then they are told that this account cannot join and to contact the sender
  And the sender is not told why
```

### US-006 scenarios

```gherkin
Scenario: US-006-AC01 Owner invites staff
  Given an active owner
  When they invite an address with chosen rights and the person accepts
  Then that person can use exactly those rights in that brand

Scenario: US-006-AC02 Owner changes rights
  Given an active staff member
  When the owner adds or removes a right
  Then the staff member's next request follows the new rights
  And the change is audited with the old and new rights

Scenario: US-006-AC03 Staff cannot act as owner
  Given a staff member with every right
  When they call a team or other owner-only function directly
  Then access is denied and audited

Scenario: US-006-AC04 Another brand is out of reach
  Given an owner or staff member of brand A
  When they use an ID that belongs to brand B
  Then the answer is the same as for an ID that does not exist
  And nothing in brand B changes

Scenario: US-006-AC05 Rights cannot be invented
  When an owner submits an unknown right, an owner-only right or a different brand
  Then it is refused or ignored, and no extra access is given

Scenario: US-006-AC06 Limits apply
  Given a brand with 20 staff and waiting invitations, or 10 invitation emails in 24 hours
  When the owner invites or resends again
  Then it is refused with an explanation

Scenario: US-006-AC07 Two changes at once
  Given the owner opened the same staff member in two pages
  When the second page saves over a newer change
  Then it is refused and shows the current rights
```

### US-007 scenarios

```gherkin
Scenario: US-007-AC01 Owner removes staff
  Given a staff member is signed in
  When the owner removes them
  Then their next request to any brand function is denied
  And the removal is audited

Scenario: US-007-AC02 Removal works during a pause
  Given brand onboarding is paused
  When the owner removes staff or withdraws an invitation
  Then it succeeds

Scenario: US-007-AC03 Private evidence needs a verified authenticator
  Given a member with the private evidence right
  When they use it without a session verified by an authenticator code
  Then access is denied, whatever their role

Scenario: US-007-AC04 Private evidence needs the right
  Given signed-in staff without the private evidence right
  When they call a private evidence function directly
  Then access is denied and audited

Scenario: US-007-AC05 Reset ends evidence access
  Given a member with the private evidence right
  When their account is reset on the server
  Then their sessions end, and access returns only after a new authenticator is confirmed

Scenario: US-007-AC06 Removed person returns
  Given a removed staff member
  When the owner invites them again and they accept
  Then they have only the rights of the new invitation

Scenario: US-007-AC07 Owner cannot be removed here
  When an owner tries to remove themselves or change their own rights
  Then it is refused
```

## 4. Technical completion criteria

### TF-07

- **TF-07-TC01** — Only the Seller module stores and decides brands, memberships and rights. Other modules ask through contracts in BuildingBlocks.
- **TF-07-TC02** — The brand comes only from the caller's active membership, read from the database on every request. No brand endpoint takes a brand ID.
- **TF-07-TC03** — Database constraints prevent two active owners of a brand, two active memberships of an account, two waiting owner invitations for a brand, and a right attached to a membership of another brand. A model test fails if a brand-owned table refers to another one without the brand ID.
- **TF-07-TC04** — Tests with brands A and B cover every brand endpoint with an ID. A test lists the endpoints, so that a new one cannot be missed.
- **TF-07-TC05** — Removed members, members of no brand and reset accounts are denied on the next request with their old session.
- **TF-07-TC06** — An admin session does not work on brand endpoints, and a brand session does not work on admin endpoints. Each area accepts unsafe requests only from its own portal's origin.
- **TF-07-TC07** — Every `/api/v1/brand` endpoint names a member, owner or right requirement, or is on a tested list of exceptions.
- **TF-07-TC08** — Link tokens and email addresses appear in no log, trace, metric, audit record, event or stored error. Tokens are stored only hashed and encrypted, and the encrypted copy is deleted when the invitation ends.
- **TF-07-TC09** — Approving or pausing an activity for one brand is refused if the brand does not exist. This closes the check deferred by R1-FS03.
- **TF-07-TC10** — Existing operator sign-in, recovery and stage controls behave as before.

### US-008 admin portal

- **US-008-TC01** — A brand and an activity each have their own page. Every section opens for reading, and is edited and saved on its own. One form is open at a time.
- **US-008-TC02** — The portal asks before it discards unsaved text, whether the operator opens another form, cancels or leaves the page. Closing the tab gives the browser's own warning.
- **US-008-TC03** — When someone else changed a brand first, the form keeps what was typed and shows the newer value beside it. A field that was not touched follows the newer value. Saving again uses the newer version.
- **US-008-TC04** — A stage change is made for the whole activity, or for one brand chosen by name or ID. The form shows the status before and after the change by the rule in R1-FS03 §3: a pause of either one wins, and otherwise an approval of either one is enough. Links with `?activity=` still open the right page.
- **US-008-TC05** — The portal side of US-062-AC01, AC04, AC06, AC07 and AC09 still holds on the new page.
- **US-008-TC06** — Home lists paused activities, failed work, expired owner invitations and unread notices, each with a link. A count covers only what is loaded and says so. A list that cannot be read is shown as unknown, never as no work.
- **US-008-TC07** — An operator reads their notices, unread first, and marks one as read. The menu shows a mark while a loaded notice is unread, and keeps it if saving fails.
- **US-008-TC08** — An operator replays one failed item at a time with a reason. An item that can no longer be replayed is explained, and the list is read again.
- **US-008-TC09** — An operator filters audit records by event, result, actor, target and whole days in Thailand. The filters are in the address. The page changes nothing and reads again only when the operator asks, because every read is audited.
- **US-008-TC10** — Every page works by keyboard and at 390 px without scrolling sideways. Focus moves to what opened or to the result, and every status is a word.

## 5. Solution design

Paths are new unless marked existing. TDD's `SellerId` is `BrandId` in code, as in the existing `IActivityGate`.

### 5.1 Structure

```text
src/
  BuildingBlocks/Security/      # existing; adds brand access and account contracts
  Modules/
    Seller/                     # SellerModule, SellerDbContext, migration
      Domain/                   # brand, invitation, membership, rights
      Features/                 # one folder per use case
      Infrastructure/
    Identity/                   # existing; portal-specific sessions, brand accounts
    Notification/               # existing; invitation emails
    Operations/                 # existing; brand check
  Frontend/
    packages/account/           # sign-in and setup screens shared by both portals
    apps/roaster-portal/src/features/{invitation,team}/
    apps/system-admin/src/features/{brands,stage-controls,notices,failed-work,audit-records}/
    packages/ui/                # existing; adds the back-office frame, tables and confirmation dialog
tests/WebApi.IntegrationTests/Seller/
```

Existing files that change: `Program.cs` in WebApi, MigrationService and BackgroundJobs, `AppHost.cs`, `Origin.slnx`, `ApiSecurityExtensions.cs`, `Permissions.cs`, `AuditActions.cs`, `appsettings.Development.json`, `ApiAccessTests.cs`, the test `ReferenceModule`, and `e2e/apps.spec.ts`.

Modules still expose only their `IModule` class and meet through these contracts:

| Contract | Implemented by | Purpose |
| --- | --- | --- |
| `IBrandContext` | Seller | The current brand, membership and role, after an access check has passed |
| `IBrandDirectory` | Seller | Whether a brand exists, and brand names |
| `IInvitationMail` | Seller | Address, brand name, role and link of a waiting invitation, asked just before sending |
| `IBrandAccounts` | Identity | State of an address, start of first setup, and addresses of accounts |
| `IInvitationEmailStatus` | Notification | Email status of given invitations |

### 5.2 Data

Schema `seller`:

- `brands`: ID, name, categories, created time and `version`.
- `invitations`: ID, brand, role, email, normalized email, rights, issue number, token hash, encrypted token, expiry, status (`pending`, `accepted`, `revoked`), inviter, reason for an owner change, and times. Expired is worked out from the expiry time and never stored.
- `invitation_sends`: one row per issue with its time, for the daily limit.
- `memberships`: ID, brand, account, role, start, end, who ended it and `version`. Rows are never deleted.
- `membership_rights`: brand, membership and right.
- `outbox_messages`.

Keys and indexes:

- Each brand-owned table has a unique key on brand and ID. References between them include the brand ID.
- Unique while active: one membership per account, and one owner per brand.
- Unique while pending: one owner invitation per brand, and one invitation per brand and normalized email.
- Token hash is unique.

Changes to people in one brand first lock the brand row, so limits, acceptance, resending and removal run one after another.

Other schemas:

- `identity.sessions` gains `audience` (`admin` or `brand`). Existing rows become `admin`.
- `notification.emails`: `notice_id` becomes optional, with `invitation_id` and `issue_number` added. A check constraint requires exactly one kind. Invitation and issue are unique together.

### 5.3 Accounts and sessions

- `/api/v1/brand` uses its own cookie, `__Host-origin-brand`, and accepts unsafe requests only from `Brand:Origin`. All other API paths keep the admin cookie and `Admin:Origin`. Responses under `/api/v1/brand` also use `no-store`.
- A session works only in the area it was started for. The admin area gives operator permissions. The brand area gives none, and brand access is decided by Seller.
- The CSRF cookie is renamed to `__Host-origin-csrf`, because both areas use it. The client already reads a new token before each change.
- The existing sign-in, code, recovery, setup, enrollment, session and sign-out handlers take the area as a parameter and are mapped twice. The brand area refuses operator accounts, and the admin area refuses others, both with the general sign-in answer.
- A brand account may sign in without a membership, because it needs a session to accept an invitation. It then reaches nothing else.
- `IBrandAccounts` reports one of four states for an address:

| State | Meaning | Next step |
| --- | --- | --- |
| `new` | No account, or first setup was never finished | Set up from the link |
| `ready` | Password and authenticator exist | Sign in |
| `reset` | Reset on the server and not set up again | Setup code from the command. The link alone is not enough. |
| `unavailable` | Operator, or revoked on the server | Refused |

- Finishing first setup sets the existing `EmailConfirmed` field, which tells `new` from `reset`.
- Starting setup from a link creates the account if needed, issues an internal setup code that nobody sees, and starts a `setup` session. The existing enrollment step then uses that code.
- The server command's `reset` and `revoke` already work on any account. Its texts change from operator to account, and audit records name the right kind of account. `add` stays for operators only.
- Audit actor type is `operator` or `brand_user`. Brand sign-in events use `brand_user.*` names that match the operator ones.

### 5.4 Brand access

- Endpoints use `RequireBrandMember()`, `RequireBrandOwner()` or `RequireBrandRight(right)` from BuildingBlocks. A Seller authorization handler reads the active membership and rights once per request and fills `IBrandContext`. Nothing is cached between requests.
- The handler needs an `active` session from the brand area, which always means that an authenticator code was checked. For a sensitive right it checks this again itself, so a later sign-in change cannot weaken evidence access unnoticed.
- Handlers filter every query by `IBrandContext.BrandId`. An ID from another brand gives the same 404 as an unknown one.
- A denied signed-in user gets `permission_denied` and an audit record, as today.
- The test `ReferenceModule` gets one endpoint per right and one brand-owned table to prove this for later slices.

### 5.5 Invitations

```text
issue -> seller outbox -> email row + notification outbox -> IInvitationMail -> send
link  -> open -> set up or sign in -> accept -> membership
```

- The token has 256 random bits. The link is `{Brand:Origin}/invitation#{token}`. The part after `#` is not sent to servers, and the portal removes it from the address bar and keeps it only in memory.
- The token is encrypted with Data Protection, so that a retried email carries the same link. The API and worker already share those keys.
- `seller.invitation_issued.v1`, defined in BuildingBlocks like the stage events, holds only the invitation ID and issue number. Before sending, `IInvitationMail` checks that this issue is still pending and unexpired and asks `IActivityGate`. A replaced or ended issue is skipped. A denied activity fails the attempt and is retried by the normal rules.
- Email status is one of `waiting`, `accepted_by_server`, `retrying`, `failed`, `off`. It is read from Notification's own email, attempt and outbox tables, so an item that ends as `worker_lost` also shows as failed. The screen never says delivered.
- When email is off, the worker records the email as skipped, and the status is `off`.
- Emails are Thai, versioned templates that name the brand, role, expiry and link. They do not name the inviter or list rights. `EmailMessage` gains an optional link.

**Accepting** happens in one Seller transaction:

1. Check the activity for the brand, then lock the brand row.
2. Change the invitation from `pending` to `accepted`, only if the token hash matches, it has not expired and the signed-in account has the invited address.
3. For an owner, end the current owner's membership. If the new owner is staff of the same brand, end that membership too.
4. Refuse if the account is active in another brand. This undoes the whole transaction.
5. Add the membership and rights, delete the encrypted token and write the audit records.

An account without a membership has no access, so account setup and acceptance need no shared transaction.

### 5.6 API

Operator endpoints start with `/api/v1/admin`:

| Method and path | Permission | Result |
| --- | --- | --- |
| `GET /brands` | `brand.read` | Paged brands with owner state, plus totals per category |
| `POST /brands` | `brand.manage` | Registers a name and categories |
| `GET /brands/{id}` | `brand.read` | Brand, owner address and owner invitations with email status |
| `PUT /brands/{id}` | `brand.manage` | Changes name or categories, with the version seen |
| `POST /brands/{id}/owner-invitations` | `brand.manage` | Email, plus a reason if the brand has an owner |
| `POST /brands/{id}/owner-invitations/{invitationId}/resend` | `brand.manage` | New link and expiry |
| `POST /brands/{id}/owner-invitations/{invitationId}/revoke` | `brand.manage` | Withdraws it |

Brand endpoints start with `/api/v1/brand`:

| Method and path | Access | Result |
| --- | --- | --- |
| `/auth/*` | As in the admin area | The same nine sign-in and setup endpoints |
| `POST /invitations/open` | Public, limited per address | Brand name, role, invited address, expiry and next step |
| `POST /invitations/start-setup` | Public, limited per address | Starts a `setup` session for a `new` address |
| `POST /invitations/accept` | Active session | Creates the membership |
| `GET /access` | Active session | Brand, role and rights, or no brand |
| `GET /team` | Owner | Members, waiting invitations and their email status |
| `POST /team/invitations` | Owner | Email and rights |
| `POST /team/invitations/{id}/resend` | Owner | New link and expiry |
| `POST /team/invitations/{id}/revoke` | Owner | Withdraws it |
| `PUT /team/members/{id}/rights` | Owner | Complete list of rights, with the version seen |
| `POST /team/members/{id}/revoke` | Owner | Removes the staff member |

- The Operator role gets `brand.read` and `brand.manage`.
- Names are 1 to 120 characters without control characters. Reasons are 10 to 300 characters.
- Inviting an address always gives the same answer, whether or not it has an account or another brand.
- Error codes: `invitation_invalid` (400), `invitation_not_for_account` (403), `account_unavailable` (409), `invitation_pending` (409), `team_limit` (409), `brand_changed` and `member_changed` (409), `brand_unknown`, `member_unknown` and `invitation_unknown` (404), `invitation_limit` (429), plus the existing activity, validation and security codes.
- Audit actions: `brand.registered`, `brand.changed`, `invitation.issued`, `invitation.resent`, `invitation.revoked`, `invitation.accepted`, `membership.started`, `membership.rights_changed`, `membership.ended`. Each names the brand as its scope and holds no address.
- Stage approve and pause return `brand_unknown` for a brand that does not exist. The stage list gains the brand name.

### 5.7 Portals

`@origin/account` takes the existing sign-in, code, recovery, setup and enrollment screens, the session query and their shared parts from system-admin. Each portal passes in its own API calls and texts. Admin sign-in and setup must behave as before.

```text
Brand portal
  Link -> brand, role and address -> set up or sign in -> recovery codes -> accept -> home
  Home: brand name, role, rights                     Owner only: link to team
  Team: members [rights] [remove] | invitations, status [resend] [withdraw] | [invite]
```

Section 5.8 describes the admin portal.

- All copy is Thai. The brand portal's name changes from พอร์ทัลโรงคั่ว to พอร์ทัลแบรนด์, because it serves four categories.
- Status uses text as well as color. Private evidence is marked as sensitive where rights are chosen.
- Removing staff, withdrawing an invitation and inviting a new owner ask for confirmation and name the person or brand.
- An invited person who is signed in with another address sees both addresses and can sign out.
- A signed-in person without a brand sees that they have no brand and whom to contact.
- Loading, empty, error, expired session, stale version and keyboard use are covered. The portals show what the server reports and make no access decisions.
- Both portals use the back-office look in `DESIGN.md`. The brand portal's functions do not change.

### 5.8 Admin portal

```text
Menu
  Home
  Manage:  Brands | Stage controls
  System:  Notices (mark while unread) | Failed work | Audit records

Record page (brand, activity)
  < All records
  Name                                        [link or action]
  Result of the last change
  Sections     | Section          status or [edit]
   - A         |   values, or the open form with [cancel] [save]
   - B unsaved | Section ...
```

| Page | Path | Content |
| --- | --- | --- |
| Home | `/` | Work that waits, recovery hold, system status |
| Brands | `/brands` | Totals per category, search and owner filter over loaded brands, table, [register] |
| Brand | `/brands/{id}` | General information; owner and invitations; what the brand may do now, read-only. Links to its audit records. |
| Stage controls | `/stage-controls` | Table of activities with status, last day and brands with their own record |
| Activity | `/stage-controls/{activity}?brand={id}` | Status and approval; brands; history. `?brand=` opens one brand. |
| Notices | `/notices?notice={id}` | List beside the chosen notice, [mark as read] |
| Failed work | `/failed-work` | Table, and one replay form with a reason |
| Audit records | `/audit-records?{filters}` | Filters, table and details of a record. Links to everything by that actor or on that target. |

Endpoints used, all existing: `GET /notices`, `POST /notices/{id}/read`, `GET /failed-work`, `POST /failed-work/{module}/{id}/replay` and `GET /audit-records`, with the stage control and brand endpoints.

- A feature does not import another feature. `app` joins them on the home page and the brand page, and shared parts are in `shared`.
- The router becomes a data router, because only that kind can stop a navigation that would lose text.
- `@origin/ui` gains `radix-ui` 1.10.1 for the confirmation dialog. It is used only before something that cannot be undone or that discards text.
- Stage forms send the version that the operator saw when opening them, even if the page refreshed since.
- When only a brand's own approval is revoked while the whole activity is approved, the form says that the brand keeps working and that a pause stops it.
- `decision.ts` repeats the order of `StageDecision.cs` for the preview. The status shown after saving comes from the server.
- Home, notices, failed work and stage controls refresh every 60 seconds. Brand lists do not. Audit records never refresh on their own.
- The API cannot search brands by name and gives no totals of work. The pages say when more items are not loaded.
- To roll back, deploy the earlier portal. No data or API changes with it.

### 5.9 Settings, migration and rollback

- `Brand:Origin` is new for the API and the worker. Without it, the API refuses unsafe brand requests and invitation emails fail with `brand_origin_missing`. Outside Development it must use HTTPS. AppHost sets `http://localhost:3001`.
- Migrations add one schema, one column with a default, and optional columns. Existing local databases can be migrated in place.
- To roll back, stop the worker first. The earlier API ignores the new schema and has no brand area. The earlier worker cannot send waiting invitation emails, so they retry and then fail.

## 6. Implementation Chunk Plan

One chunk per `cp-implement-spec` run. If the work shows that a criterion, contract or design here must change, revise this spec first.

| Chunk | Scope and paths | Read first | Needs | Criteria | Focused verification | Done when |
| --- | --- | --- | --- | --- | --- | --- |
| C01 | Seller module, whole `seller` schema, brand endpoints for operators, `IBrandDirectory`, brand check in stage controls, host lists, API contract | §§5.1, 5.2, 5.6; `OperationsModule.cs`, `OperationsDbContext.cs`, `ApproveStage.cs`, `ModuleListTests.cs` | — | TF-07-TC01, TC03, TC09; US-008-AC08; US-008-AC06 for brands | Constraint, model and stage tests, with existing stage tests changed to register their brands; architecture tests; `api:check`; `api:compat` | Operators can register brands, and constraints refuse each invalid state |
| C02 | Session audience, brand cookie and origin, `/brand/auth/*`, `IBrandAccounts`, server command texts and audit names | §5.3; `SessionAuthentication.cs`, `AuthenticationSetup.cs`, `ApiSecurityExtensions.cs`, `StartSetup.cs`, `CompleteEnrollment.cs`, `AdminApi.cs` | — | TF-07-TC06, TC10 | Identity tests for both areas, crossed cookies and origins; `api:check`; `api:compat` | Both areas pass the same sign-in tests, and neither accepts the other's session |
| C03 | Access requirements, `IBrandContext`, `GET /brand/access`, `ReferenceModule` endpoints and table | §§3 Rights, 5.4; `Permissions.cs`, `RunActivity.cs`, `ApiAccessTests.cs` | C01, C02 | TF-07-TC02, TC04, TC05, TC07; US-007-AC03, AC04 | Brand A/B, removed member, reset account and password-only tests | Every denial is proven with test endpoints |
| C04 | Owner invitation issue, resend and revoke, event, invitation email, email status, `Brand:Origin`, AppHost | §§5.2, 5.5, 5.6; `EmailRequestedHandler.cs`, `StageNoticeHandler.cs`, `NoticeTests.cs`, `PendingSecrets.cs` | C01 | US-008-AC01 to AC04, AC06; TF-07-TC08 | Integration tests with the real worker and simulated mail failures; marker search | A link reaches the test mail server, and each failure shows in the status |
| C05 | Open, start setup and accept, owner change | §§5.3, 5.5; C02 to C04 results | C03, C04 | US-005-AC01 to AC07; US-008-AC05, AC07 | Expiry, replay, parallel acceptance, wrong account and owner change tests | An invited owner reaches only their brand through the API |
| C06 | Team endpoints, rights, limits and removal | §§3, 5.4, 5.6; C05 features | C05 | US-006-AC01 to AC07; US-007-AC01, AC02, AC05 to AC07; recheck TF-07-TC04 | Brand A/B tests for each ID; old session after removal; limits and stale versions | Every team rule holds through the API |
| C07 | `packages/account`, moved from system-admin | §5.7; `SessionGate.tsx`, `shared/session.ts`, `features/{session,setup}`, `import-boundaries.mjs` | C02 | TF-07-TC10 for the admin portal | Existing `SignIn.test.tsx`, lint, types, Vitest and build | The admin portal uses the package with no change in behavior |
| C08 | Brand portal: sign-in, invitation, home and team; adapted browser tests | §§3, 5.7; `packages/account`, `StageControls.tsx`, `fake-api.ts`, `e2e/apps.spec.ts` | C06, C07 | Portal side of US-005, US-006 and US-007 | Lint, types, Vitest and build; existing browser tests | Each flow and error state works |
| C09 | Admin portal: brands and owner invitations, brand names in stage controls | §5.7; `StageControls.tsx`, `ChangeForm.tsx`, `queries.ts` | C05, C07 | Portal side of US-008 | Lint, types, Vitest and build | Each action, status and error state works |
| C11 | Back-office parts in `@origin/ui`, data router, `shared/` form and section parts, brand page, stage control list and activity page | §§4 US-008 admin portal, 5.8; `DESIGN.md`; `StageDecision.cs`; R1-FS03 §§3, 5.4 | C09 | US-008-TC01 to TC05; TC10 for these pages | `Brands.test.tsx`, `StageControls.test.tsx`; lint, types and build | A brand and an activity can be edited section by section without losing text |
| C12 | Grouped menu, home, notices, failed work, audit records | §§4 US-008 admin portal, 5.8; `NoticeResponse`, `FailedWorkResponse` and `AuditRecordResponse` in the API client | C11 | US-008-TC06 to TC09; TC10 for these pages | `App.test.tsx`, `Notices.test.tsx`, `FailedWork.test.tsx`, `AuditRecords.test.tsx`; lint, types and build | Each page works, including its error states |
| C10 | README (stage controls, failed work and notices now have screens), `docs/core-rules.md`, `docs/ARCHITECTURE.md` where affected | §§5, 7 | C08, C11, C12 | Recheck all | Full section 7 run from a clean checkout | Every criterion passes together |

C10 keeps its ID and stays last. C01 and C02 can run in either order, and so can C08 and C09. Integration checkpoints follow C05 (invite to active owner through the API), C06 (full API) and C10 (everything).

## 7. Verification

| Check | Command | Covers |
| --- | --- | --- |
| .NET build and tests | `dotnet test --configuration Release` | TF-07 and the API side of every story |
| API contract | `npm run api:check` and `npm run api:compat` in `src/Frontend` | API changes |
| Frontend | `npm run lint`, `format:check`, `typecheck`, `test` and `build` in `src/Frontend` | Both portals and the shared package |
| Existing browser tests | `npm run test:e2e` in `src/Frontend` with AppHost running | Portals still load, are accessible and recover |
| Manual check | With AppHost running, by mouse and by keyboard: register a brand, approve onboarding, invite an owner, open the link from Mailpit, activate, invite staff, change rights, remove them, change the owner | US-008-AC01, AC07; US-005-AC01; US-006-AC01, AC02; US-007-AC01 |
| Manual admin check | With AppHost running, by mouse and by keyboard, at desktop width and 390 px: approve one brand while its activity is not approved and confirm that its invitation is sent; pause and reopen; revoke; mark a notice as read; make an email fail and replay it; filter audit records and go back | US-008-TC01, TC02, TC04 to TC10 |
| Registry | `python docs/scripts/spec_index.py validate --all` | Spec metadata |
| Everything | `node tools/verify.mjs` | Final check for every item |

Admin portal tests render the whole `<App />` and replace only the API (`fake-api.ts`). Internal parts such as `decision.ts` have no tests of their own. These tests cannot show that the API really answers as the fake one does, or how a page looks.

This slice adds no new Playwright flows, as in R1-FS03. The existing browser tests change only because the brand portal now opens on its sign-in form. The manual check result is reported in the C10 handoff.

## 8. Decisions, approvals and risks

### Confirmed on 2026-12-28

1. Every brand account, owner or staff, uses an authenticator app.
2. Staff can be given five separate rights. Private evidence is the only sensitive one. All other powers stay with the owner.
3. Each brand has one owner. An operator changes the owner by inviting a new one with a reason.
4. Lost access is restored by the audited server command after an identity check outside the system.

5. The admin portal shows one record per page, with sections that are read first and edited in place. It keeps the current colors and may use shadcn/Radix for complex parts.
6. The redesign covers only functions whose API exists: home, brands, stage controls, notices, failed work and audit records.
7. The change stays in this slice and branch, under US-008 (#8), instead of a new slice.
8. Admin portal tests use one seam: the whole app with a fake API.

Decisions 1 to 4 settle BRD-VAL-01 and TVAL-04 for this slice only.

### Approval

The technical owner approved revision 1 on 2026-12-28, including its criteria, design and chunk plan, and confirmed that the founder agrees to the business rules in section 3.

The technical owner approved revision 2 on 2026-12-28. It adds the admin portal criteria, section 5.8 and chunks C11 and C12.

### Risks

- Anyone who can read the invited mailbox can use the link. Operators must confirm the address with the brand before inviting.
- Every reset needs someone with server access. That suits about 12 brands. Revisit it before the pilot grows.
- A brand whose owner has lost access can still be used by its staff until an operator invites a new owner.
- Opening a link creates an account even if the person never finishes. Unfinished accounts and invited addresses stay until BRD-VAL-05 sets a retention period.
- Attempts to use another brand's ID look like unknown IDs and are not audited one by one.
- Locally, all portals share cookies because they run on `localhost`. Separate hosts are proven later in TF-18.
- An email can arrive twice, and acceptance by the mail server does not prove that it was read.
- The status preview in the stage form repeats a server rule in the browser. If the two drift apart, an operator could be told the wrong effect before confirming. The manual check covers the brand case.
- Opening or filtering audit records adds an audit record each time.
- Home can miss older work, because it counts only loaded items.
- BRD-VAL-01 (for later slices), 02, 05, 06 and 07, VAL-27 to 29 and TVAL-03, 04, 11 and 19 stay open. This slice authorizes no real invitation, activity or data.
- BRD 1.3 and TDD 1.3 are not formally signed off, and Architecture 0.6 cites older versions of them. Approval here accepts them as the baseline for this slice only.
