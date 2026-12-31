---
issue: "79"
kind: technical
planned_slice: R1-FS11
revision: 1
story_revision: 1
core_baseline: "PRODUCT-0.7/ARCHITECTURE-0.6/BRD-1.3/TDD-1.3/R1-PLAN-2.1"
status: ready
depends_on: ["73", "85", "97"]
dependency_revisions: {"73": 4, "85": 4, "97": 2}
---

# R1-FS11 — Marketing numbers without personal history

## 1. Objective, scope and non-goals

Later slices can count views, clicks on purchase links, new favorites and new follows with one internal call. The system keeps totals, and for a limited time which signed-in consumer engaged with which brand in a month. It never keeps what a person viewed, clicked, favorited or followed.

Included, all in TF-16 (#79):

- A new module, `Reporting`, with the tables accepted in [TSP-09](issue-97.md).
- The internal contract that later slices call.
- The stage control `visitor_events`, and leaving out known bots and prefetches.
- Closing a month: its number of pairs per brand is saved and the pairs are deleted.

Not included:

- Public endpoints, screens, reports and the "fewer than 5" rule (R1-FS19).
- The calls themselves: views and clicks come with R1-FS12, favorites and follows with R1-FS16.
- Search counts, traffic sources, and unique or returning visitors.
- Deleting a consumer account. No slice plans it yet. §4.6 says what it must do here.

Everything is L0: Development and test hosts, synthetic data.

## 2. Traceability and prerequisites

- [github:#79](https://github.com/avalist/origin/issues/79), source revision 1. Its GitHub parent is #118, with #79 as the only member.
- [BRD 1.3](../BRD.md) FEAT-16, BRD-PD05/10, BR-R1-05/17/18; [TDD 1.3](../TDD.md) §8; SR-PD05; [core rules](../core-rules.md) PD-26 and SR-PD04.
- #73 and #85 at R1-FS03 revision 4, both closed and on `main`.
- #97 at revision 2, accepted by the project developer and agreed by the Founder (§7). It must be on `main` before C01 starts. At the time of writing it is in pull request #149.

The accepted spike changes how three words in #79 are met. "Event" is a call that adds to a total, not a stored record. "Dedupe" applies to pairs, by their key. "Missing coverage" is visible in metrics and in the history of the stage control, and R1-FS19 decides how a report shows it.

## 3. Rules

| Fact | Counted for | Who | Adds a pair |
| --- | --- | --- | --- |
| View | A brand's storefront, or one product | Guest or consumer | No |
| Outbound click | A brand, with the product if there is one | Guest or consumer | Consumer only |
| Favorite added | The product and its brand | Consumer | Yes |
| Follow added | A brand | Consumer | Yes |

- **Pair:** one consumer and one brand in one month, however many facts there are. Removing a favorite or follow keeps it.
- **Days and months** are those of Bangkok when the API counts the fact. The caller cannot set the time.
- **Guests** are counted separately from signed-in consumers and get no identifier.
- **Every counted fact adds one.** This includes a second click, a favorite added again after removal, and a brand's visits to its own page.
- **Left out:** requests from known bots, without a user agent, or marked as a prefetch.
- **Stage control:** nothing is counted unless `visitor_events` is allowed at that moment.
- **A failure never reaches the visitor.** The page, redirect, favorite or follow works as if nothing happened.
- **Closing:** 30 full days after a month ends, its number of pairs per brand is saved and its pairs are deleted. A closed month never changes. January closes at the start of 3 March, or 2 March in a leap year.

### Completion criteria

| ID | Must hold |
| --- | --- |
| TF-16-TC01 | Each fact adds one to exactly the right total: brand, Bangkok day, product or none, type, guest or signed in. |
| TF-16-TC02 | While `visitor_events` is not approved or is paused, nothing is stored and the caller's answer is unchanged. Counting starts again after reopening. |
| TF-16-TC03 | Known bots, a missing user agent and prefetches add nothing. A person in the LINE app is counted. |
| TF-16-TC04 | Consumer A favorites a product, follows its brand and clicks twice: 1 pair. A clicks for a second brand: 2 pairs in total. Views and guests: none. 20 clicks at once: 20 clicks and 1 pair. Clicks just before and after midnight in Bangkok at the end of a month: 1 pair in each month. |
| TF-16-TC05 | Two API instances that save the same totals at once lose nothing. A failed save keeps its counts for the next one. A save whose answer was lost is not counted twice. A normal shutdown saves what is left. |
| TF-16-TC06 | When a pair cannot be saved, the caller is answered normally within about a second, and a metric shows the failure. |
| TF-16-TC07 | The worker closes a month only when it is due. Brands with 1 and 3 pairs get those numbers, the pairs of that month are gone, and other months keep theirs. Running it again changes nothing. |
| TF-16-TC08 | After all of this, account IDs exist only in the pairs of open months. No table, log or metric holds an account ID or user agent beyond that, and the outbox holds only a month. |
| TF-16-TC09 | TDD §8, core rules and README describe what was built. |

## 4. Solution design

Names of new types can change during implementation. Tables, codes, the event and metric names cannot without a spec revision.

### 4.1 Contract

A new interface in `src/BuildingBlocks/Marketing`, implemented by `Reporting`:

```csharp
public interface IMarketingCounts
{
    Task ViewedAsync(Guid brandId, Guid? productId, Guid? consumerId);
    Task ClickedOutAsync(Guid brandId, Guid? productId, Guid? consumerId);
    Task FavoritedAsync(Guid brandId, Guid productId, Guid consumerId);
    Task FollowedAsync(Guid brandId, Guid consumerId);
}
```

- It never throws and returns nothing, so a caller cannot depend on the outcome.
- It takes no cancellation token on purpose: a visitor who closes the page after clicking still counts.
- It works only within a request, because it reads that request's headers through `IHttpContextAccessor`. Without a request it counts nothing.
- The caller decides whether the brand and product may be shown. `Reporting` does not check it again.

One call does this, in order:

1. Stop if the headers show a bot or prefetch (§4.4).
2. Ask `IActivityGate` for `Activity.VisitorEvents`, without a brand. Stop if it is refused.
3. Add one to the total in memory.
4. For a consumer's click, favorite or follow, save the pair (§4.3).

Steps 2 and 4 share a limit of 1 second. After that, or on any error, the call gives up, adds to the metric and logs the exception type only.

### 4.2 Totals

The API adds up in memory and saves every 2 seconds, and once more when it stops.

- The memory is a singleton. A hosted service in `Reporting` saves it. The worker registers the same module but serves no visitors, so it has nothing to save.
- One statement saves the whole batch: it adds to existing rows with `ON CONFLICT DO UPDATE`, in key order, so that instances cannot deadlock.
- A batch that fails stays as it is and is tried again before a newer one. New counts gather separately meanwhile.
- To survive a lost answer, the save runs in a transaction that first reads `pg_current_xact_id()`. Before trying a batch again, `pg_xact_status` says what became of it: committed means drop the batch, aborted means send it again, and in progress means wait for the next turn. If PostgreSQL no longer knows, drop the batch and count it as lost. This needs no table.

This is the only repeating work in the API. It belongs there because the counts exist only in that process.

### 4.3 Data

Schema `reporting`, owned by the new module. No foreign keys to other modules. The existing default permissions are enough. Rolling back drops the schema.

| Table | Columns | Keys |
| --- | --- | --- |
| `daily_counts` | `brand_id`, `day`, `product_id`, `type`, `signed_in`, `count` (bigint) | Primary key: all but `count` |
| `pairs` | `month`, `brand_id`, `account_id` | Primary key: all three |
| `months` | `month`, `closed_at` (null while open) | Primary key: `month` |
| `final_months` | `month`, `brand_id`, `pairs` (integer) | Primary key: `month`, `brand_id` |

- `product_id` is the all-zero ID when a fact concerns the brand and no product, because a primary key cannot hold null.
- `type` is `view`, `outbound_click`, `favorite_added` or `follow_added`.
- `month` is the first day of the month, as a `date`.
- `months` is new since the spike. It starts the closing once per month and tells a report whether to count `pairs` or read `final_months`.
- The module also has the usual outbox, receipt and audit mappings.

Saving a pair is one transaction: insert the pair, and stop if it exists. Otherwise insert the month, and if that is new too, append the closing event. No other table or event gets the account ID.

### 4.4 Bots and prefetches

The check takes header values and has no I/O. The headers are never stored or logged.

- **Bot:** no user agent, exactly `node`, or one that contains any of these, ignoring case: `bot`, `crawl`, `spider`, `slurp`, `facebookexternalhit`, `whatsapp/`, `preview`, `headless`, `lighthouse`, `curl/`, `wget/`, `python`, `java/`, `go-http-client`, `axios`, `undici`.
- **Prefetch:** `Sec-Purpose`, `Purpose`, `X-Purpose` or `X-Moz` contains `prefetch`, `prerender` or `preview`.

LINE's link preview contains `facebookexternalhit`, while its in-app browser does not, so people there count.

### 4.5 Closing a month

The internal event `reporting.month_due.v1` holds a new ID and the month. It is appended with `notBefore` at the start of the 31st day after the month, in Bangkok. The worker handles it, so no scheduler is needed.

One SQL statement does all of it, so that it happens completely or not at all: set `closed_at` where it is null, insert the number of pairs per brand, and delete the pairs of that month. If the month is already closed it does nothing. It commits before the receipt is saved, which is safe because repeating it has no effect.

Closing does not ask the stage control, because it only reduces personal data.

### 4.6 What later slices rely on

- **R1-FS12, views:** call once for each page opened, after every check for showing it has passed, and never for images or metadata. The storefront forwards the visitor's `User-Agent` and prefetch headers to the API. Without them the API sees `node` and counts nothing. Links to brand and product pages must not prefetch, or an opened page may never be counted.
- **R1-FS12, clicks:** the API itself serves the redirect and calls just before answering, only when the channel is allowed.
- **R1-FS16:** call after the favorite or follow is saved, and only if it is new.
- **R1-FS19:** an open month counts `pairs`, and a closed one reads `final_months`. Anything else that needs pairs, such as consumers who engage with several brands, must be saved in the closing statement. TF-23 (#86) still describes recomputing, so replan it first.
- **Deleting a consumer account:** the slice that builds it raises an event, and a handler here deletes that account's rows from `pairs`. Real consumer accounts must not open without a decision on this.

## 5. Security and operations

- `pairs` is the only place with an account ID. An ID stays at most about 61 days, or longer if the worker is stopped.
- Metric `origin.marketing.failures`, meter `Origin.Reporting`, label `step`: `gate`, `pair`, `save` (a failed attempt) and `lost` (the number of counts given up, also at shutdown). Refusals by the stage control are already in `origin.stages.denials`.
- After a database is restored, waiting events belong to the earlier recovery period. An operator must replay the closing events, or the pairs stay.

## 6. Implementation Chunk Plan

One chunk per `cp-implement-spec` run.

| Chunk | Scope and paths | Read first | Needs | Criteria | Focused verification | Done when |
| --- | --- | --- | --- | --- | --- | --- |
| C01 | New `src/Modules/Reporting` with `daily_counts`, the contract, stage control, bot check, totals in memory and saving. Add the module to `Origin.slnx`, the three hosts, the test fixture and `alsoTest` in `tools/verify.mjs`: `Reporting` itself, and as a consumer of `Operations` and `Outbox`. | §§3, 4.1–4.4; `NotificationModule.cs`, `EmailMetrics.cs`, `ActivityGate.cs`, `RunActivity.cs`, `ApiTestHost.cs`, `DatabaseFixture.cs`, `Stages.cs` | #97 on `main` | TC01, TC02, TC03, TC05 | Architecture tests; I for Reporting and Operations, with `Smoke` for the migration | Totals are right with two instances, and nothing is counted while the control is off |
| C02 | `pairs`, `months`, `final_months`, the event and its handler. Then the documents and the final check. | §§3, 4.3, 4.5, 5; `CheckInactivity/*.cs`, `EventProcessor.cs`, `OutboxTest.cs`, `InactivityTests.cs`; TDD §§8.1, 8.2 | C01 | TC04, TC06, TC07, TC08, TC09; recheck all | I for Reporting and Outbox, with `Smoke` and `Crash`; `node tools/verify.mjs` | Every criterion passes together |

Documents in C02:

- **TDD §8.1 and §8.2:** totals and pairs replace stored events, recomputing and watermarks. The visitor and 30-day return targets cannot be measured. This is version 1 of the definition. A later version applies from the start of a month and is recorded there.
- **BRD FEAT-16:** a brand's own visits and repeated additions are counted, by the decision in §7.
- **Core rules:** PD-26 without guest pairs; the four rules a caller needs (call after the checks, never store who did what, never let counting fail a request, pairs live only here); and the exception that the API saves its own counts.
- **README:** the module and its metric.

## 7. Verification, decisions and risks

Confirmed test seam, by the project developer on 2026-12-31. **There are no unit tests.**

| Seam | Catches | Misses |
| --- | --- | --- |
| I: `IMarketingCounts` called through routes that exist only in the test `ReferenceModule`, with PostgreSQL and the real worker, and the tables read by SQL. In `tests/WebApi.IntegrationTests/Reporting`. | Stage control, headers, totals, races, lost answers, closing, what is stored | Real pages, Next.js forwarding headers, speed on AWS |

How to reach the harder cases:

- **TC04, TC07:** a fake `TimeProvider` in the API, and due times moved by SQL.
- **TC05:** two hosts on one database, and an EF Core interceptor that throws after a commit. That may need `InternalsVisibleTo` for the integration tests.
- **TC06:** another connection locks `reporting.pairs`.

The class that reads metrics belongs in `Collections.Exclusive`, and the one that runs the worker in `Collections.Worker`.

Decided on 2026-12-31:

1. The Founder agreed to totals only, so that past months cannot be recalculated; to guests without an identifier, so that unique and returning visitors cannot be measured; to counting a brand's visits to its own page; and to counting a favorite or follow again when it is added again.
2. Favorites and follows use the same direct call as clicks, not the outbox. An outbox event would keep who favorited what for 7 days, and for good after a failure.
3. The project developer confirmed the seam above, and approved the rules, design and chunk plan. This includes the `months` table, leaving out account deletion, and the repeating save in the API.

Still open, and blocking real collection but not this slice: Legal's approval of the notice, purpose and retention (BRD-VAL-05, TVAL-10), and VAL-62. Until then `visitor_events` stays closed outside tests and local use.

Risks:

- A crash loses about 2 seconds of counts. It can also leave a favorite without its count or pair.
- The numbers can be inflated by repeated clicks or by bots that pose as browsers. Do not use them for ranking or payment.
- Each count asks the stage control, one more small query per page or click. The spike did not measure this.
- The list of bots will age, and phones with "bot" in their name are left out.
- BRD 1.3 and TDD 1.3 are not formally signed off. Approval here accepts them as the baseline for this slice only.
