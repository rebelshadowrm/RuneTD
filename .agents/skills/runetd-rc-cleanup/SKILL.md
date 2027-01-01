---
name: runetd-rc-cleanup
description: Audit RuneTD build, test and Unity asset clutter at a release boundary. Compact registered disposable Windows replay evidence after verifying integration, the package and rollback. Use for storage reviews or RC closeout.
---

# Close a RuneTD cycle

Work from the Unity Git root. For inventory only, run `python -B Tools/ReleaseCleanup.py` and measure the rest of Out with `Get-ChildItem Out -Recurse -File | Measure-Object Length -Sum`. Run `python -B Tools/TestReleaseCleanup.py -v` before changing or applying cleanup. Python 3.11+ is required.

## Decide what to keep

- Compare the previous RC and integrated commit, included PRs, generated outputs, failed runs and active investigations. Keep a working build, current and rollback archives, launch recipes, package hashes, provenance, saves, unresolved failures, milestone proof and useful unfinished tools. Mark any replay worth keeping by placing an empty file named KEEP inside it before preview.
- The script manages only original recorded files in successful timestamped smoke runs under Out/Checks. It keeps result.txt and run.json. Legacy runs, modified files, unknown payloads, links, failed tests and newer work stay put. Record a reason for any other retained large folder.
- Inspect Out for superseded archives, prior extracted packages, bulk captures and one-off test exports from the closed cycle. Compare their hashes and source records to retained copies. Remove only individually reviewed, reproducible, unpinned outputs covered by the cleanup request. Keep uncertain files for review. Never bulk-delete by extension or age. Keep Unity-managed caches out of this process.
- For old art and beta content, use the [asset review](references/assets.md). A build omission alone cannot establish disuse. Retire source assets in a dedicated PR with their metadata, reference checks and a rebuilt player. Never remove a source asset as part of output compaction.

## Verify and preview

Work with writers stopped. Confirm the exact extracted archive passed a fresh launch and the matching [packaged check](../runetd-playtest/SKILL.md). Pin the entire registered proof folder. The script checks archive integrity and Unity build data. It cannot prove which executable a human launched.

List only explicitly reviewed successful run IDs in disposable. Inspect each checkout, dirty flag, size, log and failure context. Omit active work, pending PRs, unrelated checkouts, diagnostic baselines and any dirty run whose provenance is unclear. An empty list is valid. The timestamp cutoff alone never authorizes a deletion.

Create Out/Releases/RC1/release.json for the actual RC number. Use paths relative to Out with forward slashes, real SHA-256 digests, the 40-character integrated commit, the Unity build GUID from result.txt and the UTC directory of the pinned successful packaged run. Keep the previous candidate or first playable as a distinct rollback. Example shape only:

~~~json
{
  "id": "RC1",
  "verified": true,
  "commit": "<integrated commit>",
  "build": "<32 lowercase hex digits>",
  "evidence": "20270101-120000-000",
  "disposable": [],
  "package": {"path": "Releases/RC1/RuneTD.zip", "sha256": "<digest>"},
  "rollback": {"path": "RuneTD-First-Playable-Windows.zip", "sha256": "<digest>"}
}
~~~

Fetch origin/main. Run `python -B Tools/ReleaseCleanup.py --rc RC1`. It checks the live main branch for the integrated commit. If anything is absent, changed or unverified, stop at inventory. Review every listed run against the PRs, pin exceptions and preview again. A digest is a change detector, never authority to delete.

## Apply only the reviewed plan

When RC cleanup is in scope, run `python -B Tools/ReleaseCleanup.py --rc RC1 --apply <printed-digest>`. A mismatch requires a new review. Inspect any interrupted run manually. Run the preview again, measure storage, verify both archives and launch paths, inspect Git status and record bytes reclaimed, retained exceptions and next action. No force mode.
