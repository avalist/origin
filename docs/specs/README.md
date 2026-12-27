# Registry contract (schema v1)

Store metadata only, keyed by stable tracker work-item/issue ID (quoted string). Keep schema_version 1. Source and frontmatter field names stay backward compatible. Example:

```yaml
schema_version: 1
issues:
  "42":
    title: Approve timesheet
    story_ref: "github:#42"
    story_revision: 1
    spec: issue-42.md
    revision: 2
    status: ready
    depends_on: ["38"]
    related: ["41"]
    rules: [TS-01]
    contracts: [timesheet.status, timesheet.approve]
    areas: [timesheet, authorization]
    dependency_revisions: {"38": 1}
```

Status: unrefined, draft, ready, stale, superseded, retired. For unrefined work use null spec/revision; tracker owns delivery status. Paths are relative to docs/specs. Dependencies are directed prerequisites; related links are nonblocking; contracts are stable shared API/data/event/state identifiers, areas are optional legacy domain tags, not used for context routing. Do not store source bodies, acceptance/evidence criteria, delivery statuses or chunk plans here.

Optional metadata for new or actively replanned work (not required for existing specs):
- `kind`: `story` (default if absent), `technical`, or `spike`. The legacy `story_ref` and `story_revision` identify the approved source and revision for any kind. cp-to-stories owns business source changes; cp-plan-stories owns technical/spike sources with technical-owner approval. Use the configured tracker; local technical sources may be docs/tasks/issue-<id>.md, referenced by story_ref. Never invent tracker IDs.
- `planned_slice`: stable, case-sensitive Slice ID, letters/digits with optional dots, hyphens and underscores, starting with a letter or digit; it must not collide with an issue ID. All active members of a confirmed group share this value. A one-member planned slice is valid. Do not recycle a historical Slice ID for unrelated work. Retired/superseded entries may retain historical metadata but do not resolve as active slice members. An active Slice ID is an alias for the group, not a tracker issue or a new dependency node.

```yaml
schema_version: 1
issues:
  "101":
    title: Authentication foundation
    kind: technical
    planned_slice: FS-01
    story_ref: "github:#101"
    story_revision: 1
    status: unrefined
    spec: null
    revision: null
    depends_on: []
  "102":
    title: Invite roaster owner
    planned_slice: FS-01
    story_ref: "github:#102"
    story_revision: 1
    status: unrefined
    spec: null
    revision: null
    depends_on: ["101"]
```

Preserve omitted fields and approved files on upgrade; migrate at next approved specification/replanning only. Do not duplicate membership data in another registry.

## Optional GitHub feature-slice projection
For the configured GitHub Issues repository, only with owner opt-in/publication approval, cp-plan-stories projects confirmed active planned_slice membership to one native Parent Issue per Slice ID. Parent title convention [FS-01] Title; parent body has exactly one standalone marker `<!-- coverpro:feature-slice:FS-01 -->` (actual exact ID). Do not register the parent as a work item, dependency, spec, pin or wave; no additional fields or mapping registry. Existing registered work-item issues become direct sub-issues, not new copies. GitHub delivery remains per member. Optional configured Project Slice ID field is a mirror, not authority; no automatic Project/type/label creation. Local, external and opted-out GitHub projects retain the existing workflow. For old projects, refresh contract and enable only affected scope after owner confirmation; no bulk rewrites.

Resolve the marker uniquely within the configured repository, including closed parents; read all direct children and existing parent relationships with pagination. Verify each child is an actual registered active member in the same configured repo, not a PR or another slice parent. Plan and confirm exact additions/removals/moves before writes; no forced reparent, auto close or duplicate parent creation. Validate registry first, save confirmed changes using normal staleness rules, then apply only approved remote differences and verify fresh readback. Remote failures are not atomic with local changes: retain confirmed index, report partial drift, stop before unsafe retry, reconcile by re-reading server state and source revisions; never import membership silently from GitHub. cp-plan-stories owns sync. Projection-only changes do not alter spec revisions or readiness. No new tracker access means manual publication/reconciliation or explicit owner choice of registry-only mode, not fake successful sync.

cp-to-spec takes Slice ID/member ID as before, or explicit GitHub parent URL / github:#NUMBER (unambiguous #NUMBER). Registered member resolves as usual; parent must be uniquely marked, in configured repo, and have direct children equal to registry active planned_slice membership. For opted-in slices verify projection even when requested by Slice ID/member. Resolve the Slice ID and use the existing context/validate --slice commands; never pass unregistered parent number as a work item or create parent specs. Unknown, conflicting or unavailable opted-in projection blocks spec approval and routes to planning. Do not mutate GitHub from refinement. See cp-plan-stories bundled references/github-slice-sync.md for the complete operation and API fallback.

## Revisions and readiness

- Start a spec at revision 1. When changing an approved spec's behavior, implementation plan or shared contract, increment its revision and write the same value to the spec frontmatter and registry. Keep the revision for wording-only edits.
- When publishing a revised story with an existing ready spec, update the story revision and set the entry to stale in the same registry edit. Keep the old spec and its recorded story revision as the historical snapshot until reapproval. If only the story revision was updated, context with the refine profile reports the mismatch as a warning so refinement can proceed. Resolve the mismatch before implementation.
- Pin formal prerequisites by spec revision in `dependency_revisions`. For a developer-approved small fix using a standalone story (no planned_slice) as its working specification, keep its stable ID in `depends_on` with an unrefined registry entry and null spec/revision. Omit that ID from `dependency_revisions`. Do not use the exception for technical tasks, spikes or planned-slice members. Registry validation checks references and cycles but cannot verify small-fix approval or delivery. Before implementation, confirm the approval from the issue or tracker and the required behavior on the target branch.

## Lookup
1. Parse registry locally (use existing YAML parser or a deterministic helper); emit only current entry, direct prerequisites, reverse dependents, related IDs and (refine only) candidates sharing rule/contract IDs. Never dump entire registry to model by default.
2. Read current story/spec and core rules. For refinement inspect candidate summaries first; open only relevant sections of candidate specs or stories where a concrete conflict or dependency requires evidence. For implementation/review use current spec and dependency metadata first; open dependency sections only when needed for implementation or verification. Traverse transitive prerequisites as metadata, not document bodies.
3. If missing metadata, stale revision, unknown dependency or possible unindexed conflict, do targeted tracker/code search by identifier or ask BA; do not assume absence of conflict. No recursive bulk document loading. Report why each expansion is needed.
4. Validate unique IDs, referenced IDs, no prerequisite cycles, spec paths, status/revision consistency. Check prerequisite delivery/availability against tracker or code, not spec readiness alone. Update only affected entries; preserve concurrent changes.
5. On changed story/spec/rule/contract, identify reverse dependents and shared-contract/rule candidates. Report affected candidates and mark invalidated specs stale after human confirmation, including affected prerequisite chains. Re-refine before implementation. Compare recorded dependency revisions; never silently refresh them. Impact is advisory; warnings mean coverage may be incomplete. Related links alone do not imply staleness.

## Retire completed specifications (optional)
After confirmed merge into the configured target branch, with human approval, verify the final spec is recoverable at a full Git commit on retained target history (git show COMMIT:docs/specs/FILE). Preserve current shared business rules/contracts in approved living sources and tests; do not infer approval from code. Keep the registry entry, story revision, spec revision, dependency links, rules and contracts. Set status: retired, spec: null, spec_commit: full commit SHA, retired_spec: original basename, retired_story_revision: current story_revision. Remove only the approved file in the same change as the registry update. Do not rewrite Git history. If history is unavailable or retention policy requires the file, keep it. Never retire stale or unmerged work. Retirement is optional and does not itself invalidate dependent revisions.
A retired prerequisite with matching pinned revision is valid metadata, not proof of delivery; verify required behavior on target branch. Do not load retired spec bodies by default; retrieve historical content only for a concrete question. A retired issue cannot be implemented directly as a ready spec. For a changed retired story preserve retired status and historical pointer until refinement, report impact and mark affected active specs stale after human decision. A new approved spec increments the retained revision, sets ready and restores spec path; remove retired pointer fields from the active entry. Never silently repin dependencies. Compare actual story content and target behavior, including retired or small-fix prerequisites. If the retired story has changed since retirement, treat prerequisite assumptions as unresolved until reconciled. Record retired_story_revision at retirement and compare to current story_revision; a mismatch is a warning requiring resolution before dependent implementation.

## Slice-first delivery planning
`cp-plan-stories` records minimum direct prerequisites in `depends_on` before specification. Compute waves from these links; do not persist a second graph or wave/status fields. Preserve approved spec pins. When a plan changes prerequisites of a ready spec, mark it stale with owner confirmation in the same edit; retain the approved snapshot until reapproval. Unresolved ordering is reported in the plan, not treated as independent work. Waves do not prove delivery; verify tracker and target branch. Experimental refinement/contract-only pins require explicit reconciliation before removal.

For newly published unplanned work items omit `depends_on`; explicit `[]` means checked and independent. Existing lists are preserved on upgrade; legacy empty lists without evidence must be checked before recommendation. For revised stories preserve known links and review affected IDs against the current story revision. Confirm and store planned_slice on all selected work items, including technical-only and mixed slices; membership is independent of spec readiness. The optional feature summary in `docs/plans/` records reasons, covered revisions, slice IDs and unresolved decisions, not a second graph or membership authority. Validate the planned grouping before publication, including cycles that cross another group. Reconcile membership changes of already approved specs with the technical owner, mark affected ready members stale together and retain their prior spec/pins until approved replacement; never silently regroup. A planned but unpublished slice does not prove readiness. An absent list is not a validation failure for an unrefined story, but it and its consumers are excluded from computed waves. Waves remain advisory.


## Unified standalone / shared feature-slice specification

Keep one registry entry per work item. A single item, including a one-member planned slice, uses `issue-<id>.md`. Multiple cohesive items use the same `slice-<slug>.md` path, positive revision and status for every member. Shared frontmatter keeps the legacy `stories` mapping (keyed by quoted tracker work-item IDs), `revision`, `status`, and `core_baseline`; each member holds `story_revision`, `depends_on`, `dependency_revisions` and optional `kind` (default story). Standalone frontmatter keeps `issue` and equivalent member fields. When present in active ready registry entries, `planned_slice` must match the primary spec's top-level frontmatter, and all active members of that planned slice must refer to one approved spec with exactly that membership (a standalone spec for one member). Effective kind must also match. Existing standalone/shared specs without new metadata remain valid. Do not require file rewrites merely to add optional routing metadata.

Internal direct dependencies pin the shared revision; external ones retain approved pins. For new typed or planned ready work, `depends_on` must be explicitly checked. Publish all members together; choose a revision greater than every member's previous revision. Retain independent tracker delivery and per-item business acceptance or technical/evidence criteria. The primary spec owns the ordered implementation chunk plan; optional annexes are referenced by it, not separate registry-addressed specs. Split independently approved/released work instead of adding another primary spec.

For a changed member source or approved plan dependency, mark every member sharing the existing spec stale together; preserve its previous file until reapproval. Planned membership may change with technical-owner confirmation while stale; assign every prior member an explicit planned Slice ID (a one-member slice if separating it), expose old and new membership in refinement/impact and reconcile every affected old/new member before approving a replacement. Once fully replanned, check the current graph against the new grouping, preserving old membership as a historical snapshot. Do not leave split/shared files partially referenced. On regrouping approved work, confirm downstream invalidations, reconcile revisions and remove obsolete files only when no registry entry references them. Do not silently repin. Impact includes planned/approved membership and reverse dependents. Reject a group with a dependency path leaving and re-entering it (including paths across other groups). Keep shared specs active after delivery in this version (optional retirement applies only to standalone specs); no partial retirement.

## Metadata queries and human gates

- `context ID --profile refine` or `context --slice ID --profile refine` resolves an item or active planned Slice ID; use any member for legacy shared specs. For a planned group it reports all current planned members and external direct prerequisites; regroup_members identifies other members connected by prior or new grouping and candidates may be relevant for approved regrouping. A member request never creates a second spec.
- `validate --slice ID` / `validate --issue ID` scopes to relevant planned and approved members and prerequisite metadata; `validate --all` checks all. Reject ambiguous/unknown IDs, invalid kinds, inconsistent membership/pins/revisions, and cycles. Ready spec file metadata is checked; impact reports advisory metadata even without spec files.
- `ready ID` / `ready --slice ID` checks all selected members and their metadata. External direct prerequisites appear in `verify_delivery`; external spikes additionally appear in `verify_spike_evidence`. Confirm actual delivery, evidence and owner decision with the tracker/target branch; metadata cannot prove those or formal approval. Internal dependencies become ordered chunks. A blocking design spike requires actual evidence and a human decision before approving the consumer; a nonblocking internal spike needs a decision before dependent chunks.
- `impact ID` / `impact --slice ID` expands planned and approved membership and reverse dependencies; reported candidates are not automatic invalidations. `list --kind technical --slice FS-01` and `waves --slice FS-01` are optional filters; waves use the whole issue dependency graph before filtering, never a second persisted graph. Waves remain item-level advisory: check group validation, unresolved members and actual delivery before recommending an entire slice.

Keep reads bounded: query metadata, inspect only relevant source/spec sections, preserve actual owner decisions. No automated review/evidence approval or delivery status in this registry.
