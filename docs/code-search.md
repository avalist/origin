# Code search with SocratiCode

Use SocratiCode for repository discovery when the MCP tools and project index are available. Pass the absolute repository root as `projectPath`. If index readiness is unknown, check `codebase_status` before searching. When the tool is unavailable, indexing is still running, the index is stale or results miss the target, continue with scoped `rg` searches.

| What you need | How to look it up |
| --- | --- |
| Code or tests for a behavior | Use `codebase_search` with project terminology and `limit: 3`. Add `languageFilter` or `fileFilter` when you know the scope. Use the language label or exact file path shown in a search result. |
| A declaration by name | Use `codebase_symbols` with the symbol name and a small `limit`. Use `rg -n` for exact text or current edits. |
| Dependencies around a known file | Use `codebase_graph_query` for imports and dependents if the graph is ready. Check references in the current source before relying on graph results for review or editing. |

Keep the returned paths, symbols, line locations and relevant excerpts. Trim MCP output to those details when the tool runner supports it. Open only the relevant source and test ranges to verify behavior. Use `rg -n` across the relevant directories when you need all textual references, and `rg --files` when you need filenames. An empty semantic result gives no assurance that code or references are absent.

## Example

1. Find lease recovery code and tests with `codebase_search` using `query: "recover expired leases in the outbox background worker"`, `languageFilter: "csharp"` and `limit: 2`.
2. Find the crash test class with `codebase_symbols` using `query: "WorkerCrashTests"` and `limit: 3`.
3. Confirm the current declarations with `rg -n 'class WorkerCrashTests|class OutboxStore' src tests`. Read the relevant test and implementation ranges before reporting a finding.

Use [`spec_index.py`](specs/README.md#metadata-queries-and-human-gates) for registry metadata, slice membership and spec readiness.
