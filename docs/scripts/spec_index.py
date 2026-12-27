#!/usr/bin/env python3
"""Metadata-only spec registry queries. Requires PyYAML."""
import argparse
import json
import re
import sys
from pathlib import Path
import yaml

INACTIVE = ("retired", "superseded")
KINDS = ("story", "technical", "spike")
BROAD_RULE = 10  # rules shared by more issues than this are named, not expanded
WARNING_CAP = 20

class UniqueLoader(yaml.SafeLoader):
    pass

def unique_mapping(loader, node):
    loader.flatten_mapping(node)
    result = {}
    for key_node, value_node in node.value:
        key = loader.construct_object(key_node)
        if key in result:
            raise ValueError(f"Duplicate YAML key: {key}")
        result[key] = loader.construct_object(value_node)
    return result

UniqueLoader.add_constructor(yaml.resolver.BaseResolver.DEFAULT_MAPPING_TAG, unique_mapping)

def load(path):
    data = yaml.load(path.read_text(encoding="utf-8"), Loader=UniqueLoader)
    if not isinstance(data, dict) or data.get("schema_version") != 1 or not isinstance(data.get("issues"), dict):
        raise ValueError("Expected schema_version: 1 and issues mapping")
    return data["issues"]

def prerequisites(item):
    return values(item, "depends_on")

def check_dependency(key, dep, target, recorded, notes):
    status = target.get("status")
    if dep not in recorded:
        if (kind(target) == "story" and not planned_id(target) and status == "unrefined"
                and target.get("spec") is None and target.get("revision") is None):
            notes.append(f"{key}: unverified small-fix prerequisite {dep}")
            return True
        return False
    return (status in ("ready", "retired") and recorded[dep] == target.get("revision")
            and (status != "retired" or target.get("retired_story_revision") == target.get("story_revision")))

def find_cycles(issues, edges, label):
    errors, visiting, done = [], set(), set()
    def visit(key):
        if key in visiting:
            errors.append(f"{label} cycle at {key}")
            return
        if key in done:
            return
        visiting.add(key)
        for dep in edges(issues.get(key)):
            if dep in issues:
                visit(dep)
        visiting.remove(key)
        done.add(key)
    for key in issues:
        visit(key)
    return errors

def slice_path(item):
    path = item.get("spec") if isinstance(item, dict) else None
    return path if isinstance(path, str) and path.startswith("slice-") and path.endswith(".md") else None

def kind(item):
    return item.get("kind", "story") if isinstance(item, dict) else None


def planned_id(item):
    value = item.get("planned_slice") if isinstance(item, dict) else None
    return value if isinstance(value, str) and re.fullmatch(r"[A-Za-z0-9][A-Za-z0-9._-]*", value) else None


def work_metadata_errors(key, item, registry):
    errors = []
    if kind(item) not in KINDS:
        errors.append(f"{key}: invalid kind")
    if "planned_slice" in item:
        slice_id = planned_id(item)
        if not slice_id:
            errors.append(f"{key}: invalid planned_slice")
        elif slice_id in registry:
            errors.append(f"{key}: planned_slice {slice_id} collides with issue ID")
    return errors


class Slices:
    """Index metadata once. Planned membership never substitutes for approved spec membership."""

    def __init__(self, issues):
        self.issues = issues
        self.by_path = {}
        self.by_plan = {}
        for key, item in issues.items():
            if not isinstance(key, str) or not isinstance(item, dict):
                continue
            path = slice_path(item)
            if path:
                self.by_path.setdefault(path, set()).add(key)
            slice_id = planned_id(item)
            if slice_id and item.get("status") not in INACTIVE:
                self.by_plan.setdefault(slice_id, set()).add(key)

    def published(self, key):
        return self.by_path.get(slice_path(self.issues.get(key)), {key})

    def planned(self, key):
        slice_id = planned_id(self.issues.get(key))
        group = self.by_plan.get(slice_id, set())
        return group if key in group else set()

    def current(self, key):
        return self.planned(key) or self.published(key)

    def neighbors(self, key):
        return self.published(key) | self.planned(key)

    def edges(self, key, grouping=None):
        group = (grouping or self.neighbors)(key)
        return (group - {key}) | set(prerequisites(self.issues.get(key)))

    def resolve_slice(self, slice_id):
        if slice_id in self.issues:
            raise ValueError("Slice ID collides with issue ID: " + slice_id)
        if slice_id not in self.by_plan:
            raise ValueError("Unknown active slice: " + slice_id)
        return min(self.by_plan[slice_id])

    def resolve(self, identifier):
        if identifier in self.issues and identifier in self.by_plan:
            raise ValueError("Slice ID collides with issue ID: " + identifier)
        if identifier in self.issues:
            return identifier
        if identifier in self.by_plan:
            return self.resolve_slice(identifier)
        raise ValueError("Unknown issue or slice: " + identifier)

    def external_direct(self, key):
        group = self.current(key)
        return sorted({d for k in group for d in prerequisites(self.issues.get(k))} - group)


def slice_errors(issues, registry, slices):
    errors = []
    for path, group in slices.by_path.items():
        if not group.intersection(issues):
            continue
        entries = [registry[k] for k in group]
        if len(group) < 2 or len({(str(v.get("revision")), str(v.get("status"))) for v in entries}) != 1:
            errors.append(f"{path}: inconsistent slice membership, status or revision")
        if any(v.get("status") not in ("ready", "stale", "draft") for v in entries):
            errors.append(f"{path}: unsupported slice status")
        plans = [slices.planned(k) for k in group]
        regrouping = any(plans) and any(plan != group for plan in plans)
        if regrouping:
            if any(v.get("status") == "ready" for v in entries):
                errors.append(f"{path}: planned membership differs from ready spec membership")
            elif not all(plans):
                errors.append(f"{path}: regrouping requires explicit planned membership for all prior members")
        # A fully replanned stale/draft group is historical; check its new grouping
        # against the current graph instead of forcing the old slice to remain cohesive.
        if not (regrouping and all(plans) and all(v.get("status") in ("stale", "draft") for v in entries)):
            outside = {d for k in group for d in prerequisites(registry[k])} - group
            reached = closure(outside, lambda k: slices.edges(k, slices.published) if k in registry else [])
            if reached & group:
                errors.append(f"{path}: cross-slice dependency cycle")
    for slice_id, group in slices.by_plan.items():
        if not group.intersection(issues):
            continue
        # Check grouping before a spec exists; dependencies remain issue-level.
        outside = {d for k in group for d in prerequisites(registry[k])} - group
        reached = closure(outside, lambda k: slices.edges(k, slices.current) if k in registry else [])
        if reached & group:
            errors.append(f"{slice_id}: cross-slice dependency cycle (planned)")
        ready = {k for k in group if registry[k].get("status") == "ready"}
        if ready and (ready != group or any(slices.published(k) != group for k in ready)):
            errors.append(f"{slice_id}: planned membership differs from ready spec membership")
    return errors


def validate(issues, root, registry=None, check_files=True, notes=None, slices=None):
    registry = issues if registry is None else registry
    notes = [] if notes is None else notes
    slices = slices or Slices(registry)
    errors = slice_errors(issues, registry, slices)
    for key, item in issues.items():
        if not isinstance(key, str) or not isinstance(item, dict):
            errors.append(f"Invalid issue entry: {key}")
            continue
        errors.extend(work_metadata_errors(key, item, registry))
        for field in ("depends_on", "related", "rules", "contracts", "areas"):
            entries = item.get(field, [])
            if not isinstance(entries, list) or any(not isinstance(v, str) for v in entries):
                errors.append(f"{key}: invalid {field}")
                continue
            if field in ("depends_on", "related"):
                for v in entries:
                    if v not in registry:
                        errors.append(f"{key}: missing {field} {v}")
        if any(f in item for f in ("refinement", "agreed_contract", "dependency_contracts")):
            errors.append(f"{key}: reconcile experimental dependency metadata before use")
        status = item.get("status")
        if status not in ("unrefined", "draft", "ready", "stale", "superseded", "retired"):
            errors.append(f"{key}: invalid status")
        if status == "ready" and (kind(item) != "story" or planned_id(item)) and "depends_on" not in item:
            errors.append(f"{key}: ready work item must have checked prerequisites")
        if status in ("ready", "stale", "superseded"):
            spec = item.get("spec")
            rev = item.get("revision")
            if not isinstance(spec, str) or Path(spec).name != spec or (check_files and not (root / spec).is_file()):
                errors.append(f"{key}: missing or invalid spec path")
            if type(rev) is not int or rev < 1:
                errors.append(f"{key}: invalid revision")
            if check_files and status == "ready" and isinstance(spec, str) and Path(spec).name == spec and (root / spec).is_file():
                try:
                    parts = (root / spec).read_text(encoding="utf-8").splitlines()
                    if not parts or parts[0] != "---":
                        raise ValueError("missing frontmatter")
                    end = parts.index("---", 1)
                    meta = yaml.load("\n".join(parts[1:end]), Loader=UniqueLoader)
                    if not isinstance(meta, dict):
                        raise ValueError("invalid frontmatter")
                    if meta.get("planned_slice") != item.get("planned_slice"):
                        errors.append(f"{key}: spec metadata mismatch planned_slice")
                    if slice_path(item):
                        stories = meta.get("stories")
                        if not isinstance(stories, dict) or set(stories) != slices.published(key):
                            raise ValueError("slice frontmatter membership mismatch")
                        if not isinstance(stories[key], dict):
                            raise ValueError("invalid slice member metadata")
                        if kind(stories[key]) != kind(item):
                            errors.append(f"{key}: spec metadata mismatch kind")
                        for field in ("revision", "status"):
                            if meta.get(field) != item.get(field):
                                errors.append(f"{key}: spec metadata mismatch {field}")
                        for field in ("story_revision", "depends_on", "dependency_revisions"):
                            expected = item.get(field, {} if field == "dependency_revisions" else [] if field == "depends_on" else None)
                            if field not in stories[key] or stories[key][field] != expected:
                                errors.append(f"{key}: spec metadata mismatch {field}")
                    else:
                        if kind(meta) != kind(item):
                            errors.append(f"{key}: spec metadata mismatch kind")
                        if len([k for k, v in registry.items() if isinstance(v, dict) and v.get("spec") == spec]) != 1:
                            errors.append(f"{key}: standalone spec path shared by multiple issues")
                        for field in ("issue", "revision", "story_revision", "status", "depends_on", "dependency_revisions"):
                            expected = key if field == "issue" else item.get(field, {} if field == "dependency_revisions" else [] if field == "depends_on" else None)
                            if field not in meta or meta[field] != expected:
                                errors.append(f"{key}: spec metadata mismatch {field}")
                except (ValueError, OSError, yaml.YAMLError) as exc:
                    errors.append(f"{key}: invalid spec metadata: {exc}")
        if status == "retired":
            rev = item.get("revision")
            commit = item.get("spec_commit")
            path = item.get("retired_spec")
            if item.get("spec") is not None or type(rev) is not int or rev < 1:
                errors.append(f"{key}: invalid retired spec/revision")
            if not isinstance(commit, str) or len(commit) not in (40, 64) or any(c not in "0123456789abcdef" for c in commit):
                errors.append(f"{key}: invalid retired spec commit")
            if "retired_story_revision" not in item or item.get("retired_story_revision") is None:
                errors.append(f"{key}: missing retired story revision")
            if not isinstance(path, str) or Path(path).name != path or not path.endswith(".md"):
                errors.append(f"{key}: invalid retired spec path")
        recorded = item.get("dependency_revisions", {})
        if not isinstance(recorded, dict):
            errors.append(f"{key}: invalid dependency_revisions")
        elif status == "ready":
            for dep in values(item, "depends_on"):
                if isinstance(registry.get(dep), dict) and not check_dependency(key, dep, registry[dep], recorded, notes):
                    errors.append(f"{key}: stale or unready dependency {dep}")
    errors.extend(find_cycles(issues, prerequisites, "Dependency"))
    return errors

def closure(seeds, edges):
    seen, pending = set(seeds), list(seeds)
    while pending:
        for key in edges(pending.pop()):
            if key not in seen:
                seen.add(key)
                pending.append(key)
    return seen

def values(item, field):
    raw = item.get(field, []) if isinstance(item, dict) else []
    return [v for v in raw if isinstance(v, str)] if isinstance(raw, list) else []

def reverse(issues, key):
    return [k for k, v in issues.items() if isinstance(k, str) and key in prerequisites(v)]

def shared(issues, key, fields):
    return {k for k, v in issues.items() if isinstance(k, str) and k != key and any(set(values(v, f)) & set(values(issues[key], f)) for f in fields)}

def shared_candidates(issues, group, exclude, limit):
    """Rank active issues sharing a contract or a narrow rule; name broad rules only."""
    active = {k: v for k, v in issues.items()
              if isinstance(k, str) and isinstance(v, dict) and v.get("status") not in INACTIVE}
    rules = {rule for key in group for rule in values(issues[key], "rules")}
    contracts = {contract for key in group for contract in values(issues[key], "contracts")}
    broad = {r for r in rules if sum(r in values(v, "rules") for v in active.values()) > BROAD_RULE}
    scored = []
    for k, v in active.items():
        if k in group or k in exclude:
            continue
        score = (len(contracts & set(values(v, "contracts"))), len((rules - broad) & set(values(v, "rules"))))
        if any(score):
            scored.append((score, k))
    scored.sort(key=lambda pair: (-pair[0][0], -pair[0][1], pair[1]))
    return [k for _, k in scored[:limit]], len(scored), sorted(broad)

def candidate_summary(item):
    item = item if isinstance(item, dict) else {}
    fields = ("title", "status", "revision", "spec", "spec_commit", "retired_spec")
    return {**{field: item.get(field) for field in fields},
            **{field: item[field] for field in ("kind", "planned_slice") if field in item}}


def list_issues(issues, args, slice_members=None):
    rows = []
    for key, item in issues.items():
        if not isinstance(key, str) or not isinstance(item, dict):
            continue
        status = item.get("status")
        if (status not in args.status) if args.status else (status in INACTIVE):
            continue
        if args.area and not set(args.area) & set(values(item, "areas")):
            continue
        if (args.kind and kind(item) not in args.kind) or (slice_members is not None and key not in slice_members):
            continue
        rows.append({"id": key, "title": item.get("title"), "status": status,
                     "story_revision": item.get("story_revision"), "depends_on": prerequisites(item) if "depends_on" in item else None,
                     "kind": kind(item), **({"planned_slice": item["planned_slice"]} if "planned_slice" in item else {})})
    end = args.offset + args.limit
    return {"total": len(rows), "items": rows[args.offset:end], "next_offset": end if end < len(rows) else None}

def waves(issues, areas, kinds=(), slice_members=None):
    """Advisory order from direct prerequisites; verify actual delivery separately."""
    active = {k: v for k, v in issues.items()
              if isinstance(k, str) and isinstance(v, dict) and v.get("status") not in INACTIVE}
    pending = {}
    unplanned = {k for k, v in active.items() if "depends_on" not in v}
    invalid = {k for k, v in active.items() if ("depends_on" in v and (not isinstance(v["depends_on"], list) or any(not isinstance(d, str) for d in v["depends_on"]))) or any(f in v for f in ("refinement", "agreed_contract", "dependency_contracts"))}
    invalid |= {k for k, v in active.items() if work_metadata_errors(k, v, issues)}
    for key, item in active.items():
        if key in unplanned or key in invalid:
            continue
        deps = set(prerequisites(item))
        pending[key] = {d for d in deps if not (isinstance(issues.get(d), dict) and issues[d].get("status") == "retired" and issues[d].get("retired_story_revision") == issues[d].get("story_revision") and issues[d].get("retired_story_revision") is not None)}
    level = {}
    ready = [k for k, deps in pending.items() if not deps]
    number = 1
    while ready:
        level.update(dict.fromkeys(ready, number))
        ready = [k for k, deps in pending.items() if k not in level and deps <= level.keys()]
        number += 1
    shown = [k for k in active
             if (not areas or set(areas) & set(values(active[k], "areas")))
             and (not kinds or kind(active[k]) in kinds)
             and (slice_members is None or k in slice_members)]
    result = {}
    for key in shown:
        if key in level:
            result.setdefault(str(level[key]), []).append(key)
    return {"waves": result,
            "unresolved": [k for k in shown if k not in level],
            "unplanned": [k for k in shown if k in unplanned],
            "invalid": [k for k in shown if k in invalid]}

def emit(result):
    print(json.dumps(result, ensure_ascii=False, separators=(",", ":")))

def capped(result, warnings):
    result["warnings"] = warnings[:WARNING_CAP]
    if len(warnings) > WARNING_CAP:
        result["warning_count"] = len(warnings)
    return result

def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--index", type=Path, default=Path("docs/specs/_index.yaml"))
    parser.add_argument("command", choices=["validate", "context", "impact", "list", "waves", "ready"])
    parser.add_argument("issue", nargs="?")
    parser.add_argument("--rule", action="append", default=[])
    parser.add_argument("--contract", action="append", default=[])
    parser.add_argument("--profile", choices=["refine", "implement"], default="implement")
    parser.add_argument("--issue", dest="scope")
    parser.add_argument("--slice", help="active planned slice ID (or list/waves filter)")
    parser.add_argument("--kind", action="append", choices=KINDS, default=[], help="list/waves work item type filter")
    parser.add_argument("--all", action="store_true")
    parser.add_argument("--status", action="append", default=[])
    parser.add_argument("--area", action="append", default=[])
    parser.add_argument("--limit", type=int, help="list page size (50) or context shared candidates (20)")
    parser.add_argument("--offset", type=int, default=0)
    args = parser.parse_args()
    try:
        if args.offset < 0 or (args.limit is not None and args.limit < 1):
            raise ValueError("--limit must be positive and --offset non-negative")
        issues = load(args.index)
        slices = Slices(issues)
        if args.slice is not None and (args.issue is not None or args.scope is not None or args.all):
            raise ValueError("Choose --slice or issue ID/--issue/--all, not both")
        if args.issue is not None and args.scope is not None:
            raise ValueError("Choose a positional ID or --issue, not both")
        if args.kind and args.command not in ("list", "waves"):
            raise ValueError("--kind is a list/waves filter")
        slice_key = slices.resolve_slice(args.slice) if args.slice is not None else None
        slice_filter = slices.planned(slice_key) if slice_key is not None else None
        if args.command == "list":
            args.limit = args.limit or 50
            emit(list_issues(issues, args, slice_filter))
            return 0
        if args.command == "waves":
            emit(waves(issues, args.area, args.kind, slice_filter))
            return 0
        key = slice_key if slice_key is not None else slices.resolve(args.issue) if args.issue is not None else None
        if args.command in ("context", "ready") and key is None:
            raise ValueError(args.command + " requires issue or slice ID")
        scope = args.scope or (key if args.command in ("context", "ready", "validate") else None)
        if args.all and scope is not None:
            raise ValueError("Choose --all or --issue/--slice, not both")
        notes = []
        if scope is not None:
            if scope not in issues:
                raise ValueError("Unknown issue: " + scope)
            relevant = closure([scope], lambda k: [d for d in slices.edges(k) if d in issues])
            errors = validate({k: issues[k] for k in sorted(relevant, key=str)}, args.index.parent, issues,
                              check_files=args.command != "impact", notes=notes, slices=slices)
        else:
            errors = validate(issues, args.index.parent, check_files=args.command != "impact", notes=notes, slices=slices)
        if args.command == "validate":
            emit(capped({"valid": not errors, "errors": errors}, notes))
            return int(bool(errors))
        if args.command == "context":
            fatal = [
                error for error in errors
                if ": stale or unready dependency " not in error
                and not (
                    args.profile == "refine"
                    and error.endswith(": spec metadata mismatch story_revision")
                )
            ]
            if fatal:
                raise ValueError("; ".join(fatal))
        slice_id = planned_id(issues.get(key)) if key is not None and slices.planned(key) else None
        slice_info = {"slice_id": slice_id} if slice_id else {}
        if args.command == "ready":
            group = slices.current(key)
            blockers = list(errors)
            for member in sorted(group):
                item = issues.get(member)
                status = item.get("status") if isinstance(item, dict) else None
                if status != "ready":
                    blockers.append(f"{member}: status is {status}, not ready")
            deliver = slices.external_direct(key)
            titles = {d: issues[d].get("title") if isinstance(issues.get(d), dict) else None for d in deliver}
            spikes = [d for d in deliver if kind(issues.get(d)) == "spike"]
            result = {"issue": key, **slice_info, "spec_ready": not blockers, "blockers": blockers,
                      "verify_delivery": titles}
            if slice_id:
                result["slice_members"] = sorted(group)
            if spikes:
                result["verify_spike_evidence"] = spikes
            emit(capped(result, notes))
            return int(bool(blockers))
        if args.command == "context":
            group = slices.current(key)
            deps = closure(group, lambda k: [d for d in slices.edges(k, slices.current) if d in issues]) - group
            historical = closure(group, lambda k: slices.neighbors(k)) - group
            candidates = deps | historical
            extra = {}
            dependents = []
            if args.profile == "refine":
                dependents = sorted({d for k in group | historical for d in reverse(issues, k)} - group)
                candidates |= set(dependents) | {d for k in group for d in values(issues[k], "related")}
                candidates = (candidates & issues.keys()) - group
                ranked, total, broad = shared_candidates(issues, group, candidates, args.limit or 20)
                candidates |= set(ranked)
                extra = {"shared_total": total, "broad_rules": broad}
            candidates -= group
            result = {"issue": key, **slice_info, "current": issues[key],
                      "slice_members": {k: issues[k] for k in sorted(group)} if len(group) > 1 or slice_id else {},
                      "prerequisites": sorted(deps), "direct_prerequisites": prerequisites(issues[key]),
                      "reverse_dependents": dependents, **extra,
                      "candidate_count": len(candidates),
                      "candidates": {k: candidate_summary(issues[k]) for k in sorted(candidates)}}
            if slice_id or len(group) > 1:
                result["external_prerequisites"] = slices.external_direct(key)
            if historical:
                result["regroup_members"] = sorted(historical)
        else:
            if key is None and not (args.rule or args.contract):
                raise ValueError("impact requires issue/slice ID, --rule or --contract")
            seeds = {k for k, v in issues.items() if isinstance(k, str) and (set(args.rule) & set(values(v, "rules")) or set(args.contract) & set(values(v, "contracts")))}
            if key is not None:
                group = closure([key], slices.neighbors)
                seeds |= group | {c for k in group for c in shared(issues, k, ("rules", "contracts"))}
            affected = closure(seeds, lambda k: set(reverse(issues, k)) | slices.neighbors(k))
            result = {**slice_info, "changed_or_shared": sorted(seeds),
                      "potentially_affected": sorted(affected - ({key} if key is not None and not args.slice and args.issue == key else set()))}
        emit(capped(result, errors + notes))
        return 0
    except (ValueError, OSError, yaml.YAMLError, RecursionError) as exc:
        print(json.dumps({"error": str(exc)}), file=sys.stderr)
        return 2

if __name__ == "__main__":
    sys.exit(main())
