---
issue: "97"
kind: spike
revision: 2
story_revision: 1
core_baseline: "PRODUCT-0.7/ARCHITECTURE-0.6/BRD-1.3/TDD-1.3/R1-PLAN-2.1"
status: ready
depends_on: ["96"]
dependency_revisions: {"96": 4}
---

# TSP-09 — Marketing numbers without personal history

## 1. Decision and scope

Can three small tables give correct marketing numbers quickly, without storing what any person viewed or clicked? Spend at most **half a person-day** on a throwaway trial with synthetic data. The project developer is the decision owner. Approval of this specification does not accept any result.

The result decides the contract of R1-FS11 (#79) and the totals of R1-FS19 (#86).

Excluded: production code, HTTP, the real outbox, screens, real data, unique or returning visitors, and guest pairs. Legal approval also stays open (BRD-VAL-05, TVAL-10). Until then `visitor_events` stays closed for real visitors, while R1-FS11 can be built with synthetic data.

## 2. Traceability and prerequisites

- [github:#97](https://github.com/avalist/origin/issues/97), source revision 1. [R1 plan 2.1](../Coffee-Collective-R1-Integrated-Feature-Slice-Plan-Rev2.1.md) §6, [BRD 1.3](../BRD.md) FEAT-16, BR-R1-05, BR-R1-17 and BR-R1-18, [TDD 1.3](../TDD.md) §§8.1 and 13.3, SR-PD05, VAL-62.
- [Core rules](../core-rules.md) PD-26 and SR-PD04.
- TSP-08 (#96, [R1-FS03](slice-r1-fs03.md) revision 4) is delivered on `main`. It proved that a repeated event changes the database once, so the trial does not test repeats again.
- Direct consumer: #79, blocked until the result is accepted.

## 3. Design to prove

| Table | Key | Holds |
| --- | --- | --- |
| Daily counts | Brand, day, product (or none), type, guest or signed in | A number |
| Pairs | Brand, month, account | Nothing else |
| Final months | Brand, month | The number of pairs |

- **Types:** view, outbound click, favorite added, follow added. A favorite counts for the brand of the product.
- **Counting:** each API instance adds up its counts in memory and saves them to the daily counts every 2 seconds, and once more when it shuts down. A failed save keeps its counts for the next one. No row exists for a single view or click, so there is nothing to clean up or aggregate later.
- **Pairs:** a click, favorite or follow of a signed-in consumer also inserts the pair at once, or does nothing if it exists. The pair and the count are not saved together. Views and guests never add a pair. Removing a favorite or follow keeps it.
- **Days and months** are those in Bangkok when the action happened.
- **Left out:** requests from known bots and prefetches. The headers are checked on arrival and never stored.
- **Final month:** 30 full days after a month ends, the number of pairs per brand is saved and the pairs are deleted. A later fact changes nothing.
- **Account deletion** removes the account's remaining pairs.
- **Report:** a brand sees its own numbers, with 1 to 4 pairs shown as fewer than 5. Operators see exact numbers.

## 4. Evidence and decision rules

| ID | Required observation |
| --- | --- |
| TSP-09-E01 | **Numbers.** Every case in §5 gives exactly the expected result, which is written down before the code. |
| TSP-09-E02 | **Privacy.** After all cases, account IDs exist only in pairs of months that are not final. No table holds the user agent that was sent. |
| TSP-09-E03 | **Speed.** With 20 callers recording clicks on the same product at once, p95 is at most 20 ms. With a year of counts for 100 brands of 50 products, a brand's monthly report has a p95 of at most 50 ms. |
| TSP-09-E04 | **Result.** Present E01 to E03 with limits and the recommended tables. Record the project developer's decision to accept, revise or reject. |

A missing observation means inconclusive. Never change an expected number or limit after seeing a result.

- **E01 or E02 fails:** fix and rerun all cases within the timebox, or reject.
- **E03 fails:** add up the counts in memory and save them every few seconds, which can lose a few seconds of counts in a crash. Pairs are still saved at once.
- **Timebox reached:** stop, report what is missing, and ask for a decision.

## 5. Trial

Work outside the checkout with a small .NET 11 project, Npgsql and a new PostgreSQL 17 container of the AppHost patch version. Never use the developer's database, and remove everything afterwards.

The project developer confirmed the seams on 2026-12-31: record a fact and read the monthly report, plus one look at what the tables hold. They miss HTTP and the real outbox, which R1-FS11 tests.

| Case | Expected |
| --- | --- |
| A favorites a product of brand 1, follows brand 1 and clicks out twice | 1 favorite, 1 follow, 2 clicks, 1 pair |
| A also clicks out to brand 2 | Brand 2 has 1 pair, the platform 2 |
| B only views, and a guest views and clicks out | Counted, no pair |
| A known bot and a prefetch | Nothing |
| 20 clicks by one account on one brand at once | 20 clicks, 1 pair |
| Clicks by one account at 16:59:59 and 17:00:00 UTC on the last day of a month | 1 pair in each of two months |
| A month becomes final twice, then a late fact arrives | Same number, no pairs left |
| An account is deleted with one open and one final month | Only the open month loses its pair |
| Brands with 0, 4 and 5 pairs | A brand reads 0, fewer than 5, and 5 |

| Chunk and budget | Scope | Read first | Direct prerequisite | Evidence | Completion |
| --- | --- | --- | --- | --- | --- |
| E01 · 0.4 pd | Trial tables, recording, report and all cases, then the speed runs | §§3–5; `src/Modules/Seller/Domain/BrandInactivity.cs` (days in Bangkok) | #96 | E01–E03 | All cases pass in one run, and speeds are reported with the machine used |
| E02 · 0.1 pd | Result and decision, in session or an existing PR | §§4, 6 | E01 | E04 | The decision is recorded and the trial is removed |

Validate with `python docs/scripts/spec_index.py validate --issue 97`. After acceptance, record the decision in §6 as revision 2, then refine R1-FS11 against it.

## 6. Decisions and open points

Decided by the project developer on 2026-12-31, before the trial:

1. #97 is proven on its own before R1-FS11.
2. Counts and pairs replace the stored events of TDD §8.1. A month cannot be recomputed under a new definition, and a bot found later stays counted. TF-23 (#86) loses that part of its scope.
3. Guests are counted without an identifier, so the visitor and 30-day return targets of TDD §8.2 cannot be measured.
4. For R1-FS11: the API counts views and clicks itself while serving them, through an internal contract and without a public endpoint. If counting fails, the page or redirect still works, and the failure shows up in a metric.

R1-FS11 updates TDD §§8.1 and 8.2 and PD-26 once the result is accepted.

### Trial result

On 2026-12-31 the project developer accepted the three tables with counts added up in memory (TSP-09-E04). Revision 2 changes §3 to match. The Founder's agreement below is still needed before #79 can rely on the result.

- **E01 and E02 pass** with counts in memory.
- **E03 passes** with counts in memory, in two complete runs. It failed when each click was written straight to the daily count, mostly because the callers waited for the same row.

| p95 in ms, run 1 / run 2 | Limit | Written per click | In memory |
| --- | --- | --- | --- |
| Clicks, signed in | 20 | 61.6 / 50.7 | 7.1 / 6.8 |
| Clicks, guest | 20 | 57.7 / 58.6 | under 0.01 |
| Monthly report, one reader | 50 | 28.5 / 27.1 | 27.5 / 26.7 |

Measured on an Intel i5-8400 with Docker Desktop, PostgreSQL 17.12 with default settings in a container of 4 CPUs and 4 GiB, and 9.2 million daily counts. With 20 readers at once the report took 213 to 335 ms.

In the trial, a fact that arrived after its month was final added neither a pair nor a count.

### Limits

- A crash loses the counts since the last save, about 2 seconds. It can leave a pair whose click was not counted.
- Reports lag by up to 2 seconds.
- Not tested: several instances saving at once, a save that succeeds but whose answer is lost and so may be counted twice, AWS hardware, HTTP and the real outbox. R1-FS11 covers the first two, HTTP and the outbox.
- Repeated clicks by a guest, bots posing as browsers, and a brand's visits to its own page all count. BRD FEAT-16 asks to leave out own visits, so this needs the Founder's agreement.
- A favorite or follow that arrives just after its account was deleted can leave a pair, until its month becomes final.
- Anything else that needs pairs, such as consumers who engage with several brands, must be saved before the pairs are deleted. R1-FS19 decides.

Still open:

- The Founder's agreement to decisions 2 and 3, and to counting a brand's visits to its own page. #79 stays blocked until then.
- Legal's approval, needed before real collection.
