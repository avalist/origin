# Release 1 planning handoff

The [R1 slice plan 2.1](../Coffee-Collective-R1-Integrated-Feature-Slice-Plan-Rev2.1.md) covers US-001–063, TF-01–24, TSP-01–19 and CSP-SEO. It uses Product 0.7, Architecture 0.6, BRD 1.3 and TDD 1.3. The Founder approved the business backlog, and the project developer approved Release 1 work-item publication and slice membership. BRD and TDD formal sign-off remains pending. Architecture 0.6 still cites older BRD and TDD revisions. Owners need to reconcile those references before approving affected specs.

The [spec registry](../specs/_index.yaml) records 107 published work items, 214 direct prerequisites and 22 confirmed slices. The graph was checked for missing references, cycles and paths that leave and re-enter a slice. The 18 standalone evidence items include CSP-SEO. Local and GitHub `main` matched at the planning baseline.

GitHub holds the 107 published work items. Live readback verified all 22 marked parents and 89 direct sub-issue relationships against the registry. The 18 other evidence issues remain standalone. [R1-FS01](https://github.com/avalist/origin/issues/109) is the first implementation slice, and [R1-FS21](https://github.com/avalist/origin/issues/128) is the final release readiness slice.

R1-FS05 covers verification, agreement acceptance, review and correction, verified profile facts, and external channel verification. Its direct external prerequisites are [owner activation #5](https://github.com/avalist/origin/issues/5), [tenant authorization #70](https://github.com/avalist/origin/issues/70), and [private evidence feasibility spike #103](https://github.com/avalist/origin/issues/103). Accept the spike evidence and resolve the verification, evidence retention, agreement and channel policies before spec approval. L2 authorization is required for real evidence collection.

TSP-01 ([#89](https://github.com/avalist/origin/issues/89)) is the first evidence item in R1-FS01. It has no item prerequisites and a one-to-two-person-day timebox. L0 is authorized for R1-FS01, including TSP-01 and TSP-05, for local work with synthetic data only. After accepted TSP-01 evidence, TSP-03, TSP-06, TSP-07 and TSP-15 can be considered independently where authorized.

R1-FS01 is the first proposed implementation slice. Its evidence chunks run first, and the project developer must accept each result before dependent chunks start. Its first integrated checkpoint is a reproducible local build and migration, with the generated contract exercised through the application shells.

## R1-FS01 replan, 2026-12-27

The project developer approved these changes. They replace the matching R1-FS01, TF-02, TF-04, TF-17, TSP-01 and TSP-05 grouping and prerequisites in slice plan 2.1.

- TF-17 moves to the new slice [R1-FS22](https://github.com/avalist/origin/issues/129), owned by the project developer. It still needs TF-01 and TSP-13 evidence. TF-02 now follows TF-01.
- TSP-01 and TSP-05 join R1-FS01 as nonblocking evidence items. The existing nexio codebase already uses most of this stack, so the remaining gaps should mainly affect versions and tool choice. A result that changes the design sends the spec back for revision.
- TF-04 now depends directly on TSP-05. The earlier path ran through TF-17.
- Later feature slices no longer wait for CI. Until R1-FS22 is delivered, the local verification command is the only quality gate. CI should be running before R1-FS02 starts. This is a recommendation, not a registry prerequisite.

Next: `cp-to-spec R1-FS01`.

## R1-FS02 replan, 2026-12-27

The project developer approved these changes. They replace the matching TSP-03, TSP-14 and TSP-16 grouping, scope and prerequisites in slice plan 2.1.

- TSP-03 (#91), TSP-14 (#102) and TSP-16 (#104) join R1-FS02 as nonblocking evidence items, limited to local proof with synthetic data. Their source revision is now 2. A result that changes the design sends the spec back for revision.
- TSP-16 now depends on TSP-01 (#89) instead of TSP-08 (#96), because no worker or CMS exists yet.
- Deferred proof moves to the items that build each part: AWS sign-in, origin and keys to TF-18 (#81), worker trace correlation to TF-09 (#72), CMS trace correlation to TF-11 (#74), and staff revocation and MFA to US-007 (#7). Their specs must include it.
- Owner transfer stays open under BRD-VAL-01 and must be decided before the affected R1-FS04 spec. Log cost, retention and real alerts stay open under TVAL-16.
- TSP-02 (#90) still depends on TSP-03. Its spec must check that the local proof is enough for the CMS bridge.
- The registry now has 92 slice members and 15 standalone evidence items.

Next: `cp-implement-spec R1-FS02`, starting with chunk E01 or E03.

## R1-FS03 replan, 2026-12-28

The project developer approved these changes and confirmed the founder's agreement. They replace the matching TF-09, TF-13, TSP-07, TSP-08 and TSP-10 grouping, scope and prerequisites in slice plan 2.1.

- TSP-07 (#95), TSP-08 (#96) and TSP-10 (#98) join R1-FS03 as nonblocking evidence items, limited to local proof with synthetic data. Their source revision is now 2. A result that changes the design sends the spec back for revision.
- Our own PostgreSQL dispatcher replaces Hangfire, which changes TDD-D12. TF-09 (#72) is now at source revision 2. Hangfire remains the fallback if TSP-07 fails.
- TF-13 (#76) now also depends on TF-22 (#85), because pausing an activity triggers the first notices.
- Real email providers, domains and bounces stay open under TVAL-11 and BRD-VAL-06. The full restore drill stays with TF-19 (#82) and TSP-17 (#105).
- TSP-04 (#92), TSP-09 (#97) and TSP-11 (#99) still depend on TSP-07 or TSP-08. Their specs must check that the local proof is enough, and TSP-11 must measure our dispatcher instead of Hangfire.
- The registry now has 95 slice members and 12 standalone evidence items.

Next: `cp-implement-spec R1-FS03`, starting with chunk E01 or C01.

## R1-FS05 replan, 2026-12-29

The project developer approved these changes and confirmed the founder's agreement. They replace the matching TF-08 and TSP-15 grouping and scope in slice plan 2.1.

- TSP-15 (#103) joins R1-FS05 as a nonblocking evidence item, limited to local proof with synthetic files. Its source revision is now 2. Its result must be accepted before storage code is built, and a result that changes the design sends the spec back for revision.
- TF-08 (#71) is now at source revision 2. It covers private evidence with type and size checks. Malware scanning needs a new work item, and uploads stay off outside Development until it is delivered.
- Storage of public media moves to the first slice that needs it, with delivery in TF-21. The specs of R1-FS06, R1-FS08 and R1-FS09 must check which of them comes first.
- AWS permissions, encryption and CDN isolation move to TF-18 (#81), and backup and restore of files to TSP-17 (#105).
- TSP-02 (#90) still depends on TSP-15. Its spec must check that the local proof is enough.
- Retention, legal hold and the final checklist, agreement and badge wording stay open under BRD-VAL-02, BRD-VAL-05, TVAL-15 and TVAL-23.
- The registry now has 96 slice members and 11 standalone evidence items.

Chunk E01 is done. The project developer accepted the TSP-15 result on 2026-12-29, and spec revision 2 includes it.

Next: `cp-implement-spec R1-FS05`, starting with chunk C01 or C02.

## Storefront content without a CMS, 2026-12-30

The project developer decided this with the Founder's agreement ([Architecture §3.1](../ARCHITECTURE.md)). It replaces Payload in slice plan 2.1. GitHub issues were left unchanged on request, so #74 still names Payload.

- TF-11 (#74) keeps the version contract and loses the Payload integration. R1-FS08 revision 3 holds the new criteria.
- TSP-02 (#90) stays as evidence about Payload. Its spec is retired and stays in [Git history](https://github.com/avalist/origin/blob/635d9f240d925c3f7f479dd8f41c18f72c2ea7bb/docs/specs/issue-90.md). Nothing depends on its result any more. Its links to #74, #92 and #99 stay until those items are next planned.
- R1-FS14 (#25, #26, #31) loses the planned editorial CMS. Before its spec, plan screens for articles and collections in the admin portal, or decide on a CMS for editorial content only. Its estimate must be reviewed. The operator sign-in bridge to Payload is not needed.
- TF-12 (#75) reads the acknowledged version from the `content` schema.
- TSP-04 (#92), TSP-11 (#99), TSP-17 (#105), CSP-SEO and TF-18 (#81) no longer cover a CMS service, database or key. Review their scope before their specs.

## R1-FS09 replan, 2026-12-31

The project developer approved these changes and confirmed the founder's agreement. They replace the matching TF-12, TF-21, US-034, TSP-04 and CSP-SEO scope and prerequisites in slice plan 2.1. GitHub issues were left unchanged, so their text still names the earlier prerequisites.

- Nothing that an operator can hide is cached. TF-12 (#75) therefore no longer waits for TSP-04 (#92), and TF-21 (#84) no longer waits for CSP-SEO (#88). Both are now at source revision 2.
- TSP-04 now blocks the first public pages, US-024 (#24) and US-029 (#29) in R1-FS12. CSP-SEO now blocks TF-24 (#87) in R1-FS14 and keeps the cost and load measurements of media.
- US-034 (#34) covers storefronts only and is now at source revision 2. R1-FS14 adds hiding articles to the same mechanism.
- The Seller module holds every warning and restriction, which changes TDD §4.1.

Next: `cp-implement-spec R1-FS09 C01`.

## R1-FS10 replan, 2026-12-31

The project developer approved these changes and confirmed the founder's agreement. They replace the matching US-020, US-054, US-055 and US-063 text in slice plan 2.1. The four GitHub issues hold the new text.

- A published product stays up until the brand takes it down. Confirming each product, bulk confirmation and the proposed 30 and 60 days are dropped.
- US-055 (#55) hides all products of a brand after 90 days without a sign-in, and US-054 (#54) brings them back with one confirmation. Both are now at source revision 2.
- US-020 (#20) is at source revision 3 and US-063 (#63) at 2, because both named the earlier freshness rule.
- Membership and prerequisites stay the same. Prices on storefront cards move to R1-FS12.

Next: `cp-implement-spec R1-FS10 C01`.

## R1-FS12 replan, 2026-12-31

The project developer approved these changes. They replace the matching US-024, US-029 and TSP-04 prerequisites in slice plan 2.1 and in the R1-FS09 replan. GitHub issues were left unchanged.

- The public shop and product pages cache nothing, which is the fallback of TSP-04 (#92). It therefore no longer blocks US-024 (#24) and US-029 (#29). Its evidence is still missing, and it must be resolved before any slice adds a cache.
- TSP-04 still blocks CSP-SEO (#88), and through it TF-24 (#87) in R1-FS14. Review that link before planning R1-FS14.
- US-023 (#23) also adds a permanent shop address. Changing it, product slugs and indexing stay with TF-24 (#87).
- Not planned yet: a brand taking its own storefront down, and a rate limit for public routes. Both need a decision before real shops go live.
- Membership stays the same.

Next: `cp-implement-spec R1-FS12 C01`.

## R1-FS15 replan, 2027-01-02

The project developer approved these changes. They replace the matching R1-FS15 scope, membership and prerequisites in slice plan 2.1. Issues #1 to #3 are at source revision 2, and #170 and #171 at 1.

- US-072 (#170), social sign-in, and US-073 (#171), account deletion, join R1-FS15. All five stories share the same accounts and sessions, and deletion must exist before real accounts open.
- US-003 (#3) now also depends on US-002 (#2) and US-072 (#170), because it ends sessions on all devices and uses connected providers.
- US-073 also depends on TF-16 (#79), because deletion must remove the account's rows from `reporting.pairs`.
- The estimate of 7 in slice plan 2.1 covered three smaller stories and no longer applies. The spec should split the work into several chunks.
- No spike is added. Local work uses a simulated provider. Registering the app with Google, LINE, Facebook and Microsoft must be done before real use.
- Before the specs of R1-FS16 and R1-FS17, `cp-to-stories` must revise US-039 (#39), US-044 (#44) and US-045 (#45) to say what account deletion does to their data. Review whether TSP-19 (#107) needs #171 when it is planned.
- The privacy notice and any minimum age stay open under BRD-VAL-05 and VAL-06. Until they are settled, work uses synthetic data only.

Changed later on 2027-01-02: the Founder turned email codes off for now, and LINE, Facebook, Google and Microsoft are the ways to sign in. Sign in with Apple is left out. Issues #1 to #3 are at source revision 3 and #170 at 2. Membership and prerequisites stay. The spec is at revision 3, with chunks C06 and C07.

Next: `cp-implement-spec R1-FS15 C06`.
