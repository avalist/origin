---
revision: 3
core_baseline: "PRODUCT-0.7/ARCHITECTURE-0.6/BRD-1.3/TDD-1.3/R1-PLAN-2.1"
status: ready
planned_slice: R1-FS15
stories:
  "1":
    kind: story
    story_revision: 3
    depends_on: ["68", "76"]
    dependency_revisions: {"68": 4, "76": 4}
  "2":
    kind: story
    story_revision: 3
    depends_on: ["1"]
    dependency_revisions: {"1": 3}
  "3":
    kind: story
    story_revision: 3
    depends_on: ["2", "68", "76", "170"]
    dependency_revisions: {"2": 3, "68": 4, "76": 4, "170": 3}
  "170":
    kind: story
    story_revision: 2
    depends_on: ["2"]
    dependency_revisions: {"2": 3}
  "171":
    kind: story
    story_revision: 1
    depends_on: ["2", "76", "79", "170"]
    dependency_revisions: {"2": 3, "76": 4, "79": 1, "170": 3}
---

# R1-FS15 — Consumer account lifecycle

## 1. Objective, scope and non-goals

A visitor opens an account with LINE, Facebook, Google or Microsoft, signs in and out, keeps more than one way in, and can delete the account. Everything that is open today stays open without an account.

Email codes are built but **off by default** since revision 3. "Codes on" and "codes off" below mean the setting `ConsumerEmailCodes:Enabled` (§3, While email codes are off). Every rule about codes holds only while they are on.

| Item | Included outcome |
| --- | --- |
| US-001 (#1) | Open an account with a 6-digit email code. Built, off for now. |
| US-002 (#2) | Sign in, stay signed in, return to the same page, sign out |
| US-003 (#3) | Add or change the email, sign out on all devices |
| US-072 (#170) | Open an account and sign in with a provider, connect and disconnect one |
| US-073 (#171) | Delete the account and the record of which brands the consumer engaged with |

Also included:

- Views and clicks of signed-in consumers are counted as such (§5.9).
- A simulated provider for local use, and a page for the privacy notice with placeholder text.

Not included:

- Sign in with Apple. The Founder left it out on 2027-01-02.
- Passwords, phone codes, profiles, data export, and deletion by an operator.
- Favorites, follows and complaints (R1-FS16, R1-FS17).
- Registering the app with the real providers.
- The real text of the privacy notice, and a minimum age.

Everything is L0: Development and test hosts, synthetic data.

## 2. Traceability and prerequisites

- Sources: issues #1 to #3 at revision 3, #170 at revision 2, #171 at revision 1, and the [R1-FS15 replan](../plans/release-1.md#r1-fs15-replan-2027-01-02). Trace: Foundation, BRD-D02, BRD-D07, BR-R1-04, SR-TD05.
- GitHub [#122](https://github.com/avalist/origin/issues/122) is the parent of these five issues. It was checked on 2027-01-02 and matches the registry.
- #68, #76 and #79 are closed, and their contracts are on `main`. [#79, section 4.6](issue-79.md#46-what-later-slices-rely-on) says what deletion must do.
- Internal order: US-001 → US-002 → US-072 → US-003 and US-073.

## 3. Business rules and acceptance

### The account

- It holds an email, if there is one, and the connected providers. It never holds a name, picture or birthday.
- An email is stored only after it was confirmed, by code or by a provider that says it checked it. It belongs to at most one account, and is compared without regard to capital letters.
- A provider account is known by the provider's own user ID. It belongs to at most one account, and an account has at most one of each provider.
- An account always has at least one way in: a provider or, with codes on, its email.
- It is separate from operator and brand accounts, also with the same email, and opens neither portal.

### The code

| Rule | Value |
| --- | --- |
| Form | 6 digits |
| Works | Once, for 10 minutes, for 5 tries, in the browser that asked |
| A new code in the same browser | Ends the old one |
| Limit for one address | 5 codes in an hour and 10 in a day, for signing in and changing the email together |
| Limit for one network address | 20 requests a minute over everything that sends or checks a code or starts a provider |

- Registering and signing in are one flow. The answer never says whether an account exists, also when a limit is reached.
- Wrong, expired, used and replaced codes, and codes from another browser, all get the same refusal.

### The session

- It ends after 30 days without use, and always 90 days after signing in. Opening any shop, product or account page counts as use.
- A sign-in is **fresh** for 15 minutes. Adding or changing the email, connecting or disconnecting a provider, and deleting the account need a fresh one. Signing in again, in any way that the account has, makes it fresh.
- After signing in, the consumer returns to the page they came from.

### Providers

| Provider | The email counts as confirmed |
| --- | --- |
| Google | If `email_verified` is true |
| Microsoft | If `xms_edov` is true |
| LINE, Facebook | Never. We do not ask them for it. |

What happens when a provider sends the person back:

| The provider account is | In the browser | Result |
| --- | --- | --- |
| Connected to account A | Nobody, or A, is signed in | Signed in to A, and fresh |
| Connected to account B | A is signed in | Nothing changes. The page says that it belongs to another account. |
| Not known | Nobody is signed in | The page offers to open an account, or to sign in to an existing one and connect there |
| Not known | A is signed in | The page asks whether to connect it to A |
| Cancelled or failed | Anyone | Back to sign-in with a message. Other ways still work. |

- An account is opened or connected only after the person presses the button for it, never by returning from the provider.
- If the confirmed email already has an account, no second one is opened. The page says so and offers the code to that address.
- Without a confirmed email, the person can enter one and confirm it by code, or continue without. If that address has an account, the code signs in to it, and the page then asks whether to connect the provider.
- All four providers are always shown, also inside app browsers, if they are set up. The order is LINE, Facebook, Google, Microsoft.

### Email change and recovery

- The code goes to the new address. The old address is told that the email was changed, without the new one.
- If the new address belongs to another account, the consumer learns that only after entering the correct code.
- With codes on, an account without an email shows a warning that it cannot be recovered without its provider. With codes off, every account with one provider shows it, and the warning suggests connecting another.
- If every way in is lost, nobody can recover the account.

### Deletion

- The page lists what is deleted and says that it cannot be undone. It needs a fresh sign-in and a ticked confirmation.
- The account, email, provider connections, codes and sessions are gone at once. The record of which brands the consumer engaged with follows within a minute while the worker runs. Totals stay.
- If there was an email, one last message goes to it. The address is deleted after sending, and after 24 hours at the latest.
- The same email or provider can open a new, empty account.

### While `consumer_accounts` is not allowed

| Still works | Stops |
| --- | --- |
| Signing in to an existing account, signing out, disconnecting, deleting | Opening an account, adding or changing the email, connecting a provider |

A code is then sent only to an address that has an account. The screen says to everyone that new accounts cannot be opened now, and that a code was sent if the address has an account.

### While email codes are off

- No page offers a code, none is sent, and none is accepted, also one that was sent before.
- The email cannot be added or changed. A confirmed email from Google or Microsoft is still stored with a new account, and still gets the last message after deletion.
- The email is no way in. The last connected provider cannot be disconnected, also if the account has an email.
- Only a connected provider makes a sign-in fresh.
- If the confirmed email of a provider that is not known already has an account, the page says so and offers two ways: sign in with a provider of that account and then connect, or open a new account without an email. It does not say which providers that account has.
- Without a confirmed email, the account opens without one.
- Everything else of §3 stays, also what stops while `consumer_accounts` is not allowed.

### Scenarios

Scenarios that use a code assume codes on. Those that say "codes off" assume the default.

```gherkin
Feature: US-001 Open an account with an email code

  Scenario: US-001-AC01 Open
    When a visitor enters an email and then the code from that email
    Then an account exists and the visitor is signed in
    But before the code was entered no account existed

  Scenario: US-001-AC02 Same answer
    When codes are asked for an address with an account and for one without
    Then both answers are the same

  Scenario: US-001-AC03 The code
    When a code is wrong, older than 10 minutes, used, replaced, tried a sixth time or entered in another browser
    Then it is refused with one and the same answer
    And the visitor can ask for another

  Scenario: US-001-AC04 Limits
    When an address gets more than 5 codes in an hour or 10 in a day, also by requests at the same moment
    Then no further code is sent

  Scenario: US-001-AC05 Notice
    Then the privacy notice can be read from the page where the email is entered

  Scenario: US-001-AC06 Not allowed now
    Given consumer_accounts is paused
    When codes are asked for an address with an account and for one without
    Then both answers are the same, and only the first address gets an email
    And no account can be opened

  Scenario: US-001-AC07 Codes off
    Given email codes are off
    When a code is asked for, or one that was sent before is entered, for signing in or for changing the email
    Then it is refused, no email is sent and nothing changes
    And no page offers a code

Feature: US-002 Sign in and out

  Scenario: US-002-AC01 Existing account
    When a consumer enters the code for their email, or comes back from a connected provider
    Then they are signed in to the same account as before

  Scenario: US-002-AC02 Return
    When a consumer signs in after coming from a page of the storefront
    Then they return to that page
    But an address outside the storefront is never followed

  Scenario: US-002-AC03 End
    Then a session stops working after 30 days without use, and after 90 days in any case

  Scenario: US-002-AC04 Sign out
    When the consumer signs out
    Then the session no longer works, also if its cookie was copied
    And going back in the browser shows nothing private

  Scenario: US-002-AC05 Guests and portals
    Then guests can open every page that was open before and follow links to channels
    And a consumer session is refused by both portals, and a portal session by the account page

Feature: US-003 Keep and regain access

  Scenario: US-003-AC01 Another way in
    Given an account with an email and a provider, or with two providers and codes off
    Then the consumer can sign in with either one alone

  Scenario: US-003-AC02 Change the email
    Given a fresh sign-in
    When the consumer confirms a new address by code
    Then only the new address signs in, and the old one is told

  Scenario: US-003-AC03 Address of another account
    When the consumer asks for a code to an address of another account
    Then the answer is the same as for a free address
    And only the correct code reveals that the address is taken

  Scenario: US-003-AC04 All devices
    When the consumer signs out on all devices
    Then every session of the account has ended, and those of others have not

  Scenario: US-003-AC05 One way in
    Given an account without an email, or one with a single provider and codes off
    Then the account page warns that the account cannot be recovered without its provider

  Scenario: US-003-AC06 Not fresh
    Given the sign-in was more than 15 minutes ago
    When the consumer changes the email or a provider, or deletes the account
    Then it is refused until they sign in again

Feature: US-072 Sign in with a provider

  Scenario: US-072-AC01 Open and sign in
    When a visitor comes back from a provider for the first time and presses the button to open an account
    Then the account exists, and the same provider account signs in to it later
    And it still does after its email changed at the provider

  Scenario: US-072-AC02 Unconfirmed email
    When the provider does not say that it checked the email
    Then that email is not used
    And the person can confirm one by code or continue without
    But with codes off they can only continue without

  Scenario: US-072-AC03 Email with an account
    Given the confirmed email already has an account
    Then no account is opened and nothing is connected
    And after signing in by code, or with a provider of that account, the consumer can connect the provider
    But with codes off the person can also open a new account without an email, and the other account does not change

  Scenario: US-072-AC04 Connect and disconnect
    Given a fresh sign-in
    Then the consumer can connect a provider and disconnect it
    But not connect one that belongs to another account, nor remove the last way in
    And of two removals at the same moment, one way in is left
    And with codes off an email does not count as a way in

  Scenario: US-072-AC05 Cancel or failure
    When the person cancels, or the provider fails or answers with something forged
    Then they are back at sign-in with a message, and nobody is signed in by it

Feature: US-073 Delete the account

  Scenario: US-073-AC01 Delete
    Given a fresh sign-in and the confirmation
    When the consumer deletes the account
    Then no session and no way in works, and nothing in the database holds the email, provider user ID or engagement record
    But totals stay, and the address for the last message only until it is sent
    And the limit of codes for an address stays as it was, without the address

  Scenario: US-073-AC02 Last message
    Then an account with an email gets one message, and one without gets none

  Scenario: US-073-AC03 Start again
    When the same email or provider is used again
    Then a new account without anything of the old one is opened

  Scenario: US-073-AC04 Others
    Then no other account or its records change
```

## 4. Technical completion

All items are stories, so the scenarios are the criteria. These also hold:

- No log, trace, metric, audit record or event holds an email, code, token or provider user ID.
- The storefront pages work without JavaScript and have no WCAG 2.2 AA violations that axe finds.

## 5. Solution design

Names of new types can change during implementation. Routes, fields, codes, tables, events, cookie names and settings cannot without a spec revision.

### 5.1 Data

One migration in schema `identity` for each chunk that needs one. Existing tables do not change.

| Table | Columns and keys |
| --- | --- |
| `consumers` | `id` (key), `email` (nullable, unique, lower case, 254), `created_at` |
| `consumer_logins` | `provider`, `subject` (key together), `consumer_id`, `created_at`. Unique: `consumer_id`, `provider`. |
| `consumer_sessions` | `id` (key), `consumer_id`, `token_hash` (unique), `signed_in_at`, `last_used_at`, `expires_at` |
| `consumer_codes` | `id` (key), `purpose` (`sign_in`, `change_email`), `consumer_id` (only for `change_email`), `email`, `protected_code`, `browser_hash` (unique), `with_provider`, `tries`, `created_at`, `expires_at`, `used_at`. Index: `email`, `created_at`. |
| `consumer_code_counts` | `id` (key, that of the code), `address_hash`, `created_at`. Index: `address_hash`, `created_at`. |
| `consumer_address_keys` | `id` (key, always 1), `protected_key` |
| `consumer_notices` | `id` (key), `kind` (`email_changed`, `account_deleted`), `address`, `created_at` |

- `consumer_id` references `consumers` and deletes with it, in all three tables that have it. `consumer_notices` and `consumer_code_counts` have no reference on purpose.
- `address_hash` is an HMAC-SHA-256 of the address. Its random key is made once and stored encrypted with Data Protection. A plain hash could be found by trying addresses.
- A session that ends is deleted, not marked. Signing in also deletes the expired sessions of that account.
- The code is stored only encrypted with Data Protection, as `InvitationTokens` does. A hash of 6 digits would be easy to reverse.
- Identity gets an outbox: `MapOutbox`, `MapHandlerReceipts` and `AddOutbox`. The operator command line registers this module too and must still work without the `Operations` settings.
- `notification.emails` gets a nullable unique `consumer_mail_id`, as a fourth kind in its check.

### 5.2 Codes

Asking for a code, in one transaction:

1. Take a PostgreSQL advisory lock for the address, then count its rows in `consumer_code_counts` of the last hour and day.
2. End the code that belongs to the browser's current cookie.
3. Add the code with a new random browser token, its count, and the two events of §5.3.

The counts stay for 24 hours, also after use and after an account is deleted. Otherwise anyone could reset the limit of somebody else's address by deleting the account that asked. Codes stay as long, unless an account is deleted. The browser token goes only into the cookie `__Host-origin-code`, and its hash into the row.

Checking a code:

1. Find the row by the cookie. Raise `tries` with a conditional update that needs fewer than 5, no use yet and time left. This is saved even if the code is wrong.
2. Compare in constant time.
3. In one transaction, set `used_at` with a conditional update, find or add the account, end the browser's current session and start a new one. If two codes open the same address at once, the unique email decides, and the second signs in to that account.

If no account exists, ask `IActivityGate` for `ConsumerAccounts` just before adding it.

### 5.3 Email and events

Contracts for other modules go to a new folder `src/BuildingBlocks/Consumers`.

| Event | Raised | Handled by |
| --- | --- | --- |
| `identity.consumer_mail_requested.v1` | With each code and notice. Its ID is that of the row. | Notification, `consumer-emails`: adds the email and `EmailRequested` |
| `identity.consumer_mail_due.v1` | At the same time, for 24 hours later | Identity, `delete-consumer-mail`: deletes that code with its count, or that notice |
| `identity.consumer_deleted.v1` | With a deletion, for 10 seconds later. Holds the account ID. | Reporting, `delete-consumer-pairs`: deletes the account's rows from `pairs` |

The 10 seconds let requests end that were counting when the account was deleted.

`IConsumerMail` is implemented by Identity and used by `EmailRequestedHandler`:

- `FindAsync(id)` gives the kind, address, and for a code the code and its end. It gives nothing if the row is gone or the code was used, replaced or is over, and the email is then skipped.
- For a `sign_in` code it also gives nothing if the gate refuses and the address has no account.
- `SentAsync(id)` deletes a notice after the mail server accepted it. Call it also when a repeated event finds an earlier accepted attempt.

Three new Thai templates: the code, the changed email, and the deleted account. The code stands in the text and not in the subject, because phones show subjects on locked screens. The mail says to ignore it if the reader did not ask. The worker sends everything, and the API needs no mail settings.

### 5.4 Consumer area of the API

`/api/v1/consumer` is a third area beside `/admin` and `/brand`.

- **Authentication:** a new scheme `Consumer` reads `__Host-origin-consumer` and gives its own claim types, never those of `SessionClaims`. Endpoints name it through a `RequireConsumer()` policy. The default policy of the portals can therefore never accept a consumer, nor the other way round.
- **Cross-site requests:** in this area `UseApiSecurity` accepts a request that changes something only if `Origin` equals `Storefront:Origin`. It asks for no CSRF token. Without the setting, all are refused. The portals keep token and origin.
- **Cookies:** `__Host-`, `Secure`, `HttpOnly`, `Path=/` and `SameSite=Lax`, because a `Strict` cookie is missing on the way back from a provider. The session cookie lasts 90 days from signing in, the other two 10 minutes.
- **No GET changes an account.** The one that returns from a provider can only start a session, and is tied to the browser by the state that the handler checks.
- **Caching:** every answer has `no-store`, like the portals.
- **Limit:** a policy of its own with 20 requests a minute for one network address, so that the storefront cannot use up the portals' limit.
- **Use:** reading the session updates `last_used_at` at most once an hour. `GET /consumer/session` does not count as use.

`IConsumerContext` in `src/BuildingBlocks/Security` gives the ID of the signed-in consumer, or null. It reads the cookie and database only when asked, so that public images cost no query.

| Method and path | Access | Result |
| --- | --- | --- |
| `GET /consumer/sign-in` | Anyone | `canOpenAccount`, `emailCodes` (whether codes are on), `providers` (those set up, in the order of §3), `code` (`sentTo`, `purpose`, `expiresAt`) or null, `pendingProvider` (`provider`, `email`, `emailHasAccount`) or null |
| `POST /consumer/sign-in/code` | Anyone, limited | Body: `email`, `withProvider`. 202. |
| `POST /consumer/sign-in/verify` | Anyone, limited | Body: `code`. 200 with `opened` and `canConnect`. |
| `GET /consumer/providers/{provider}/start` | Anyone, limited | 302 to the provider |
| `GET /consumer/providers/{provider}/callback` | Anyone | 302 to a storefront page (§5.5) |
| `POST /consumer/accounts` | Anyone, limited | Opens the account for the pending provider, with its confirmed email if it has one. Optional body: `withoutEmail`. If true, the email is not stored. 201, signed in. |
| `GET /consumer/session` | Consumer | `email` or null, `providers`, `emailCodes`, `isFresh`, `freshUntil` |
| `POST /consumer/sign-out`, `/sign-out-everywhere` | Consumer | 204 |
| `POST /consumer/email/code` | Consumer, fresh, limited | Body: `email`. 202. |
| `POST /consumer/email/verify` | Consumer, fresh, limited | Body: `code`. 204. |
| `POST /consumer/providers` | Consumer, fresh | Connects the pending provider. 204. |
| `DELETE /consumer/providers/{provider}` | Consumer, fresh | 204 |
| `DELETE /consumer/account` | Consumer, fresh | 204 |

| Code | Status | When |
| --- | --- | --- |
| `email_invalid` | 400, field `email` | Same rule as for invitations |
| `email_codes_off` | 403 | Codes are off, on the four routes that send or check a code |
| `code_invalid` | 400 | Every refused code |
| `code_limit` | 429 | The limit of the address |
| `sign_in_not_fresh` | 403 | |
| `email_taken` | 409 | Correct code, or pending provider, for an address of another account |
| `provider_attempt_ended` | 409 | No pending provider, or older than 10 minutes |
| `provider_taken` | 409 | Belongs to another account |
| `provider_already_connected` | 409 | The account has another one of this provider |
| `last_way_in` | 409 | |
| `provider_unknown` | 404 | Not one of the four, or not set up |
| `activity_unavailable` | 403 | §3, what stops |

- With codes off, the four routes refuse before they read or change anything about codes, and `GET /consumer/sign-in` gives `code` as null. `email/code` and `email/verify` still ask for a consumer first.
- `DELETE /consumer/providers/{provider}` counts an email as a way in only with codes on.
- Every change of an account first locks its row in `consumers`, then checks ways in and freshness.
- Commands with an email or code hide their text, as `InviteOwnerCommand` does.

### 5.5 Providers

- New packages at the ASP.NET Core version in use: `Microsoft.AspNetCore.Authentication.OpenIdConnect` for Google, LINE and Microsoft, and `Microsoft.AspNetCore.Authentication.Facebook`. Facebook's own OpenID Connect is still marked as in testing.
- Code flow with PKCE, state and nonce, answers by query, and no tokens saved. Scopes: `openid email` for Google and Microsoft, `openid` for LINE. From Facebook read only `id`.
- LINE signs web ID tokens with HS256 and the channel secret, so that secret is an extra signing key for LINE only.
- Microsoft uses the `common` endpoint for personal and work accounts. Its issuer contains the tenant, so check it against the `tid` claim. `xms_edov` must be turned on as an optional claim in the app registration.
- Use `sub`, or Facebook's `id`, as `subject`.
- The handlers build the return address from the request, which behind Next.js names the API. For these routes, set scheme and host from `Storefront:Origin` first.
- After the handler has checked the answer, do not sign in through it. Apply the table in §3 and redirect:

| Result | Redirect |
| --- | --- |
| Signed in | `/sign-in/done`, or `/sign-in/finish` if another provider is still pending |
| Not known | `/sign-in/finish` |
| Belongs to another account | `/account?problem=provider_taken` |
| Cancelled, failed | `/sign-in?problem=provider_cancelled` or `provider_failed` |

- A provider that is not known yet waits in the cookie `__Host-origin-provider`: provider, subject and confirmed email, encrypted with Data Protection and valid for 10 minutes. Nothing is stored in the database before the person decides.
- `withProvider` is true only from `/sign-in/finish`. Then a code that opens a new account also connects the pending provider. Without it, asking for a code deletes that cookie, so that an attempt that someone left on a shared device never joins another person's account.
- A code that signs in to an existing account never connects. `canConnect` then leads to `/sign-in/finish`, which asks.

| Setting of the API | Purpose |
| --- | --- |
| `ConsumerProviders:{Google, Line, Facebook, Microsoft}:ClientId` and `:ClientSecret` | Both or neither. A provider without them is not offered. |
| `ConsumerEmailCodes:Enabled` | `true` turns email codes on. Missing means off. Any other value than `true` or `false` stops the API at startup. The worker does not need it. |
| `ConsumerProviders:{name}:Authority` | The address of a simulated provider. Accepted only in Development. |

AppHost starts the simulated provider `ghcr.io/navikt/mock-oauth2-server:8.1.1`, with one issuer for each of the four and its login page on. There one types any user ID, and claims such as `email` and `email_verified`. Facebook's three addresses point to it too, with `id` mapped from the typed name. Check in C04 that this works. If it does not for Facebook, leave Facebook out locally and say so in the README, because the tests cover it.

### 5.6 Storefront: how requests travel

- Forms post to Next.js route handlers, which call the API and answer with a 303. Do not use server actions: their redirects stay inside the client router, which could show a private page again after signing out.
- A route handler passes on the visitor's `Origin`, `X-Forwarded-For`, `User-Agent` and the three consumer cookies, and returns the API's `Set-Cookie` headers. It passes on no other cookie, because on one host the portals' cookies arrive too.
- `@origin/api-client` gets an option to read the response headers, so that these calls also go through it.
- `getApi()` passes on the session cookie, so that views are counted as signed in.
- `next.config.ts` also rewrites `/api/v1/consumer/providers/:path*`, and no other path of the area.
- A refusal comes back as `?problem=` with a fixed code. An email is never put into an address.

**Return address:** `/sign-in` takes the path from `Referer` if it has the storefront's origin, puts it into a hidden field, and the route handler keeps it in the cookie `__Host-origin-return` for 30 minutes. Only a path that starts with one `/`, without a backslash, and not under `/sign-in` or `/api`, counts. Otherwise it is `/`. It must not go into the address, because it can hold what someone searched for.

### 5.7 Storefront: pages

Follow `DESIGN.md`. All copy is Thai. The header gets a link `เข้าสู่ระบบ`, or `บัญชีของฉัน` if the session cookie is present. The link decides nothing else, so it needs no call to the API.

```text
/sign-in            heading, message for ?problem
                    email  [ส่งรหัส]
                    หรือ  [Google] [LINE] [Facebook] [Microsoft]
                    link to /privacy, above the first button
                    signed in already: "ยืนยันว่าเป็นคุณ", with the ways of this account
/sign-in/code       where the code was sent, 6 digits, [ยืนยัน], [ส่งรหัสใหม่], [ใช้อีเมลอื่น]
/sign-in/finish     the provider, then one of:
                    confirmed email      [เปิดบัญชี]   "มีบัญชีอยู่แล้ว" → /sign-in
                    email has account    "อีเมลนี้มีบัญชีแล้ว" [ส่งรหัสไปที่อีเมลนี้]
                    no email             email [ส่งรหัส]   [เปิดบัญชีโดยไม่ใช้อีเมล] + warning
                    signed in            [เชื่อมกับบัญชีนี้] [ไม่เชื่อม]
/account            email [เพิ่ม/เปลี่ยน], warning without one
                    four providers [เชื่อม] or [เลิกเชื่อม]
                    [ออกจากระบบ] [ออกจากระบบทุกอุปกรณ์]   link to delete
/account/email      new email [ส่งรหัส], then /sign-in/code for the code
/account/delete     what is deleted, what stays, tick box, [ลบบัญชีถาวร]
/privacy            placeholder, marked as a draft: what is stored, why, how long, how to delete
```

With codes off, these differ:

```text
/sign-in            no email field and no "หรือ". Without any provider set up: signing in is not possible now.
                    signed in already: only the providers of this account
/sign-in/code       leads to /sign-in
/sign-in/finish     confirmed email      [เปิดบัญชี], without mention of a code
                    email has account    "อีเมลนี้มีบัญชีแล้ว" [เข้าสู่ระบบด้วยบัญชีเดิม] → /sign-in
                                         [เปิดบัญชีใหม่โดยไม่ใช้อีเมล] + warning
                    no email             [เปิดบัญชี] + warning
                    signed in            unchanged
/account            email shown without [เพิ่ม/เปลี่ยน]; warning with one provider
/account/email      leads to /account
/privacy            does not say that codes are sent
```

- The pages read `emailCodes` from the API. The storefront has no setting of its own.
- Opening without an email posts `withoutEmail` from a button of its own, never by itself after `email_taken`.
- While `consumer_accounts` is not allowed, `/sign-in/finish` offers only signing in with another way.
- `/account` and its parts lead guests to `/sign-in`. If the sign-in is not fresh, they say so and lead to `/sign-in`, which returns here.
- `/sign-in/done` is a route handler that deletes the return cookie and redirects to its address.
- The code field uses `inputmode="numeric"` and `autocomplete="one-time-code"`, and ignores spaces.
- While accounts are not allowed, `/sign-in` and `/sign-in/finish` say what §3 says.
- Signing out also sends `Clear-Site-Data: "cache"`.
- `/account/delete` says that the app can still be listed in the provider's own settings, and how to remove it there.
- Nobody needs JavaScript for any of this. `sign-in`, `account` and `privacy` are already reserved as shop addresses.
- Reading cookies in the root layout makes every page dynamic. Check that `next build` still succeeds and that the 404 and error pages work.

### 5.8 Deletion

In one transaction: lock the account, add the notice if there is an email, add the events of §5.3, delete every code for that email, and delete the account. Sessions, connections and codes of the account go with it. The counts of codes stay (§5.2). Then the three cookies are cleared. Deleting does not ask the gate.

Each later slice that stores something about a consumer handles `identity.consumer_deleted.v1` in its own module.

### 5.9 Counting signed-in consumers

`GetPublicProduct`, `VisitProductChannel`, `GetPublicShop` and `VisitShopChannel` pass the ID from `IConsumerContext` to `IMarketingCounts` instead of null. Nothing else of R1-FS11 changes: a view only counts as signed in, and a click also saves the pair. Everything still needs `visitor_events`.

## 6. Security and operations

- No audit records for consumers, because those can never be deleted. Metric `origin.consumer.accounts`, meter `Origin.Security`, label `step`: `code_requested`, `code_refused`, `code_limited`, `signed_in`, `provider_failed`, `opened`, `deleted`.
- Without `ForwardedHeaders:KnownProxies`, all visitors share the address of Next.js and so one limit. Outside local use it must name the storefront's servers.
- Guessing: 10 codes with 5 tries allow 50 guesses a day against one address, out of a million.
- A failed `consumer_deleted` shows in the list of failed work and must be replayed, or the pairs stay until the month closes.
- Rolling back drops the new tables. That is accepted for synthetic data.

Needed before real use, and not part of this slice:

- The real privacy notice, any minimum age, and approval of `consumer_accounts` (BRD-VAL-01, VAL-05, VAL-06, TVAL-04).
- Apps registered with the four providers, with their reviews. Facebook also asks for a page that explains data deletion.
- A procedure for repeating deletions after a database is restored, because a backup still holds the deleted accounts.

## 7. Implementation Chunk Plan

One chunk per `cp-implement-spec` run. C01 to C05 are done and committed on `feature/r1-fs15`. Nothing is merged before C07. Paths are in `src/Modules/Identity` unless another one is named.

| Chunk | Scope and paths | Read first | Needs | Criteria | Focused verification | Done when |
| --- | --- | --- | --- | --- | --- | --- |
| C01 | Consumer area, sessions, codes, `GET /sign-in` without providers, sign-out routes, outbox in Identity, mail through Notification with the code template, deletion of old codes, API types | §§3, 5.1 to 5.4, 6; `ApiSecurityExtensions.cs`, `AuthenticationSetup.cs`, `SessionAuthentication.cs`, `Session.cs`, `InvitationTokens.cs`, `InvitationMailSource.cs`, `EmailRequestedHandler.cs`, `ApiAccessTests.cs`, `OwnerInvitationTests.cs` | — | US-001-AC01 to AC04, AC06; US-002-AC01, AC03 to AC05; US-003-AC04, all through the API | U; I for Identity and Notification, with `Crash` and `Smoke`; architecture tests; `api:check`, `api:compat` | An emailed code opens an account and signs in, and the portals are unchanged |
| C02 | Provider packages, settings, start and callback, pending provider, opening, connecting and disconnecting, fake provider for tests, API types | §§3 Providers, 5.4, 5.5; C01 code; `FakeSmtpServer.cs` (pattern for a fake server) | C01 | US-072 all; US-003-AC01, AC06 for providers | U; I for Identity, with `Smoke`; `api:check`, `api:compat` | All four open, sign in, connect and disconnect, and a forged answer signs nobody in |
| C03 | Email change, deletion, two templates, `delete-consumer-pairs` in Reporting, `IConsumerContext` in the four public handlers of Catalogue and Content, API types | §§3, 5.3, 5.8, 5.9; `MonthDueHandler.cs`, `PairSaver.cs`, `GetPublicShop.cs`, `EngagementPairTests.cs` | C02 | US-003-AC02, AC03, AC06; US-073 all | U; I for Identity, Notification, Reporting, Catalogue and Content, with `Crash` and `Smoke`; `api:check`, `api:compat` | After a deletion nothing leads to the person, and totals are unchanged |
| C04 | Storefront: request path, header link, `/sign-in` and its parts, `/privacy`, sign-out; simulated provider in AppHost | §§5.5 to 5.7; `api.ts`, `next.config.ts`, `client.ts`, `layout.tsx`, `public-page.ts`, `api.test.ts`, `AppHost.cs`, `DESIGN.md` | C03 | US-001-AC05; US-002-AC02, AC04; screens of US-001, US-002, US-072 | V; lint, format, types, build; B; I with `Smoke`; M1 | Someone signs in by code and by provider without JavaScript and returns to their page |
| C05 | Storefront: `/account`, `/account/email`, `/account/delete`; documents; final check | §§5.7, 6; C04 code; `README.md`, `docs/core-rules.md`, `docs/TDD.md` §7.1 | C04 | US-003-AC05; screens of US-003, US-072, US-073; recheck all | V; lint, format, types, build; B; M2, M3; `node tools/verify.mjs` | Every criterion passes together |
| C06 | API with codes off: setting, `email_codes_off`, `emailCodes`, last way in, `withoutEmail`, provider order, API types. Existing code tests run with codes on. | §§3 While email codes are off, 5.4, 5.5; `ConsumerProviders.cs` (pattern for a setting), `ConsumerProvider.cs`, `DisconnectProvider.cs`, `OpenConsumerAccount.cs`, `GetConsumerSignIn.cs`, `GetConsumerSession.cs`, `ConsumerSignInTests.cs`, `ConsumerProviderTests.cs` | C05 | US-001-AC07; US-002-AC01; US-003-AC01; US-072-AC02 to AC04, with codes off, through the API | U; I for Identity, then all without `Smoke` and `Crash`; architecture tests; `api:check`, `api:compat` | With the default setting nothing about codes works, all four providers do, and with codes on every earlier test passes |
| C07 | Storefront with codes off, button order, `/privacy`; documents; final check | §5.7; C06 code; `SignInPage.tsx`, `FinishPage.tsx`, `CodePage.tsx`, `AccountPage.tsx`, `EmailPage.tsx`, `PrivacyPage.tsx`, `providers.ts`, `pages.test.tsx` of both areas | C06 | US-001-AC07, US-003-AC05; screens of US-002, US-072, US-073; recheck all | V; lint, format, types, build; B; M4; `node tools/verify.mjs` | Every criterion passes together, with codes on and off |

Integration checkpoints follow C03 (the whole API), C04 (API and storefront), C05 (everything with codes on) and C07 (everything).

Documents in C05:

- **Core rules:** three separate areas; the consumer area checks the origin without a CSRF token and uses `SameSite=Lax`; ask `IConsumerContext` for the consumer; consumer actions are never audited; every module that stores consumer data handles `identity.consumer_deleted.v1`; the stage table of §3; private storefront pages use route handlers and never server actions.
- **TDD §7.1:** consumers have accounts, tables and sessions of their own, separate from operators and brands. The cookie and origin rule for this area.
- **README:** signing in locally, the simulated provider, the new settings and pages.

Documents in C07:

- **Core rules:** codes are off by default, and an email is a way in only while they are on. Correct the sentence that lists sign-in by email code.
- **README:** the new setting, how to turn codes on locally, and signing in with the simulated provider as the default way.
- **TDD §7.1:** only if it names email codes as available.

## 8. Verification and decisions

Confirmed test seams:

| Seam | Catches | Misses |
| --- | --- | --- |
| U: domain types and validators of Identity, `tests/Modules.UnitTests/Identity` | When a code or session ends, tries, freshness, which email counts | Anything that needs the database |
| I: HTTP API with PostgreSQL, the real worker, the mail server of the fixture and a fake provider, `tests/WebApi.IntegrationTests` | Cookies, origin, limits, races, email, connecting, deletion, counting, what is stored and logged | Next.js, real providers |
| V: storefront pages and route handlers with a fake API, Vitest | Cookies and headers passed on, return address, what each state shows | A real browser |
| B: `src/Frontend/e2e/apps.spec.ts` | `/sign-in` opens without JavaScript and passes axe | The journey itself |

The fake provider answers on a local port with its own keys, and can sign for Google, LINE with HS256, Microsoft and Facebook.

| Criteria | Check |
| --- | --- |
| US-001-AC01, AC02, US-002-AC01 | I, with the code read from the mail server |
| US-001-AC03, US-002-AC03 | U for times and tries, I for browser, reuse and two checks at the same moment |
| US-001-AC04 | I, also at the same moment |
| US-001-AC05 | V |
| US-001-AC06 | I with the worker |
| US-001-AC07 | I for the four routes, a code sent before, and no mail; V for the pages |
| US-002-AC02 | V with good and bad addresses, M1 |
| US-002-AC04 | I with a copied cookie, M1 for going back |
| US-002-AC05 | I in `ApiAccessTests`; existing tests of public pages |
| US-003-AC01 to AC04, AC06 | I |
| US-003-AC05 | V |
| US-072-AC01 to AC04 | I, with two removals at the same moment, and with codes off for AC02 to AC04 |
| US-072-AC05 | I: cancelled, error, wrong state, wrong signature. M1. |
| US-073-AC01 to AC04 | I with the worker. Search every table, log and metric for the email, provider user ID and account ID. Only processed outbox rows may hold the account ID, for 7 days. |

| Manual check | Steps |
| --- | --- |
| M1 in C04 | With AppHost, `consumer_accounts` approved and Mailpit, at 390 px and desktop, by keyboard and without JavaScript: open an account from a product page by code and by each provider, return to that page, cancel at a provider, sign out and go back in Chrome, Firefox and Safari or WebKit. Repeat with the activity paused. |
| M2 in C05 | On `/account`: add and change the email, connect and disconnect, meet `last_way_in` and a sign-in that is not fresh, sign out everywhere with two browsers, delete. Read the emails. |
| M3 in C05 | With `visitor_events` approved: open a product and follow a link to buy, signed in and as a guest. Look at `reporting.daily_counts` and `reporting.pairs`, then delete the account and look again. |
| M4 in C07 | With AppHost and its default settings, at 390 px and desktop, by keyboard and without JavaScript: open an account from a product page with each simulated provider and return to it; meet an email that has an account and try both ways; meet `last_way_in` with an email; open `/sign-in/code` and `/account/email` directly; delete. Repeat opening with the activity paused. Then turn codes on and sign in once by code. |

Commands are in the README.

### Decisions

The Founder decided the rules in the five issues on 2027-01-02, before this spec. Also decided that day, for this spec:

1. The worker sends the code. If sending fails, the person sees only that it was sent and can ask again.
2. All four providers are shown everywhere, also in app browsers, where Google refuses to sign in.
3. While accounts are paused, signing in to an existing account, disconnecting and deleting still work.
4. Signed-in views and clicks are counted as such in this slice.
5. The consumer area checks the origin without a CSRF token and uses `SameSite=Lax`. This changes a core rule for this area only.
6. Limits: 5 codes an hour and 10 a day for one address. A sign-in is fresh for 15 minutes.
7. Consumer actions are counted and never audited.
8. Tests use the four seams above.

Approved with this spec:

9. Returning from a provider never opens or connects anything by itself. The person presses a button.
10. LINE and Facebook are not asked for an email, and one of each provider can be connected.
11. Codes and the addresses they went to are kept for 24 hours. A last message's address is deleted after sending, and after 24 hours at the latest.
12. Changing the email does not end other sessions. Signing out on all devices does.
13. The simulated provider is a pinned container that only AppHost starts.

The project developer approved revision 1 on 2027-01-02, with decisions 9 to 13, chunks C01 to C05 and the verification. This covers synthetic data only.

Revision 2, 2027-01-02: the review found that deleting an account reset the limit of every address it had asked codes for. The project developer asked for the fix. Codes are now counted apart from the codes, by a keyed hash (§§3, 5.1 to 5.3, 5.8).

Revision 3, 2027-01-02: the Founder turned email codes off for now and keeps four providers. Decided with it, and approved by the project developer with chunks C06 and C07:

14. Codes are turned off by a setting, off by default, for signing in and for changing the email. Code, tables and tests stay.
15. With codes off, an email is no way in, so the last provider stays connected.
16. Confirmed emails of Google and Microsoft are still stored. If one already has an account, the person signs in with a provider of that account or opens a new one without an email.
17. Sign in with Apple was considered and left out.

### Risks

- In LINE's and other app browsers, pressing Google ends at Google's error page, and the person must go back.
- Anyone can use up the 10 daily codes of an address. Connected providers still work, and an account with only an email waits until the next day.
- Whoever holds a fresh session can change the email and take the account. The old address is told, but support cannot undo it.
- With codes off, whoever loses their only provider loses the account. One person can also end up with two accounts, which cannot be joined.
- Accounts that have only an email cannot be opened while codes are off. Count them before turning codes off where codes were in use.
- With codes off and no provider set up, nobody can sign in. The same holds for an account whose only provider is no longer set up.
- Without audit records, nobody can later find out who used an account.
- The tests use a fake provider. Differences of the real ones show only once the apps are registered.
- A private window or an app browser that closes loses the code's cookie, and the person needs a new code.
- BRD 1.3 and TDD 1.3 are not formally signed off. Approval here accepts them as the baseline for this slice only. This slice authorizes no real activity.
