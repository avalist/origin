# Release 1 planning handoff

The [R1 slice plan 2.1](../Coffee-Collective-R1-Integrated-Feature-Slice-Plan-Rev2.1.md) covers US-001–063, TF-01–24, TSP-01–19 and CSP-SEO. It uses Product 0.7, Architecture 0.6, BRD 1.3 and TDD 1.3. The Founder approved the business backlog, and the project developer approved Release 1 work-item publication and slice membership. BRD and TDD formal sign-off remains pending. Architecture 0.6 still cites older BRD and TDD revisions. Owners need to reconcile those references before approving affected specs.

The [spec registry](../specs/_index.yaml) records 107 published work items, 213 direct prerequisites and 21 confirmed slices. The graph was checked for missing references, cycles and paths that leave and re-enter a slice. The 20 standalone evidence items include CSP-SEO. Local and GitHub `main` matched at the planning baseline.

GitHub holds the 107 published work items. Live readback verified all 21 marked parents and 87 direct sub-issue relationships against the registry. The 20 evidence issues remain standalone. [R1-FS01](https://github.com/avalist/origin/issues/109) is the first implementation slice, and [R1-FS21](https://github.com/avalist/origin/issues/128) is the final release readiness slice.

R1-FS05 covers verification, agreement acceptance, review and correction, verified profile facts, and external channel verification. Its direct external prerequisites are [owner activation #5](https://github.com/avalist/origin/issues/5), [tenant authorization #70](https://github.com/avalist/origin/issues/70), and [private evidence feasibility spike #103](https://github.com/avalist/origin/issues/103). Accept the spike evidence and resolve the verification, evidence retention, agreement and channel policies before spec approval. L2 authorization is required for real evidence collection.

TSP-01 ([#89](https://github.com/avalist/origin/issues/89)) is the first standalone compatibility spike. It has no item prerequisites and a one-to-two-person-day timebox. Confirm the L0 synthetic execution scope before starting it. After accepted TSP-01 evidence, TSP-03, TSP-05, TSP-06, TSP-07 and TSP-15 can be considered independently where authorized.

R1-FS01 is the first proposed implementation slice. Its spec approval requires accepted TSP-01 and TSP-13 evidence, with TSP-05 upstream of TSP-13, plus the applicable L0, stack, license and CI decisions. Its first integrated checkpoint is a reproducible local build and migration, with the generated contract exercised through the application shells.

Confirm L0 synthetic scope before starting the first standalone `cp-to-spec` candidate, issue `89`.
