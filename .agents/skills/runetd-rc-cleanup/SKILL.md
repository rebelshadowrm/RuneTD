---
name: runetd-rc-cleanup
description: Audit RuneTD build, test and Unity asset clutter at a release boundary. Publish verified candidates and retire superseded players, archives, test evidence and exports after checking GitHub rollback. Use for storage reviews or RC closeout.
---

# Close a RuneTD cycle

Work from the Unity Git root. For inventory only, run `python -B Tools/ReleaseCleanup.py` and measure the rest of Out with `Get-ChildItem Out -Recurse -File | Measure-Object Length -Sum`. Run `python -B Tools/TestReleaseCleanup.py -v` before changing or applying cleanup. Python 3.11+ is required.

## Publish every verified candidate

Use the integrated commit, a fresh RC number and a new ZIP. Test the extraction, normal launch and both replay sizes. Check the ZIP contents for non-shipping files, private data and debug directories. Pin the successful packaged runs with empty KEEP files. Create an annotated tag named RC followed by the number at the exact integrated SHA. Record the build GUID and ZIP SHA-256 in the tag message. Push only that tag. Never move it or overwrite an existing release.

Use the authenticated GitHub CLI to publish the tested RuneTD.zip as a public prerelease on that tag with `gh release create RC17 Out/Releases/RC17/RuneTD.zip --verify-tag --prerelease --title "Rune TD RC17" --notes-file Out/RC17-public.md` (replace the example ID). Include the player outcome, Windows extraction instructions, save compatibility, source commit, build GUID and digest. Keep private evidence and plans out of the release. Resolve failed uploads before cleanup.

## Decide what to keep

- GitHub holds rollback history. Keep only the current local player, package and proofs, small release records, saves, reusable tools and unresolved investigations. Inspect the whole Out tree every cycle, including old exports, launch logs, captures and temporary build products. Never clean Unity caches, working assets, plans or source tests as release output.
- An empty KEEP pin expires when the build is superseded and its review is closed. Inspect run IDs, builds and owners individually. Omit ongoing work and unresolved failures. An additional HOLD file protects an investigation. Never infer disposability from age alone.
- For old art and beta content, use the [asset review](references/assets.md). A build omission alone cannot establish disuse. Retire source assets in a dedicated PR with their metadata, reference checks and a rebuilt player. Never remove a source asset as part of output compaction.

## Verify and preview

Work with writers stopped. Confirm the exact extracted archive passed a fresh launch and the matching [packaged check](../runetd-playtest/SKILL.md). Pin the entire registered proof folder. The script checks archive integrity and Unity build data. It cannot prove which executable a human launched.

List only explicitly reviewed successful run IDs in disposable. Inspect each checkout, dirty flag, size, log and failure context. Omit active work, pending PRs, unrelated checkouts, diagnostic baselines and any dirty run whose provenance is unclear. An empty list is valid. The timestamp cutoff alone never authorizes a deletion.

Create Out/Releases/RC2/release.json for the actual RC number. Use paths relative to Out with forward slashes, real SHA-256 digests, the 40-character integrated commit, the Unity build GUID from result.txt and the UTC directory of the pinned successful packaged run. For RC2 onward record the previous GitHub tag, exact commit and ZIP digest as rollback. The legacy local rollback format is for historical records. Example shape only:

~~~json
{
  "id": "RC2",
  "verified": true,
  "commit": "<integrated commit>",
  "build": "<32 lowercase hex digits>",
  "evidence": "20270101-120000-000",
  "disposable": [],
  "package": {"path": "Releases/RC2/RuneTD.zip", "sha256": "<digest>"},
  "rollback": {"tag": "RC1", "commit": "<prior commit>", "sha256": "<digest>"}
}
~~~

Fetch origin/main. Run `python -B Tools/ReleaseCleanup.py --rc RC2` with the actual RC number to verify the integrated revision, GitHub rollback and registered proof. Use its digest with --apply only for within-cycle compaction. A digest detects changes and grants no authority.

## Retire superseded output on every RC

Run `python -B Tools/RetireOutputs.py --rc RC2 --exports OldDevelopmentExport --runs 20270101-120000-000` with the actual candidate, reviewed direct export names and expired replay IDs. Omit empty lists. This previews all older local RC packages and their matching extractions. It requires public release digests, matching annotated source tags, unchanged archives and byte-identical players. It removes expired registered replays only by explicit ID, including empty pins, and blocks current-build runs, changed payloads and links. Include redundant development exports after confirming their build provenance. Keep the current packaged player.

Check that no player or writer is using the targets. Review the list and repeat the identical command with `--apply <printed-digest>`. Investigate changes or interruptions before retrying. Review unregistered legacy captures, standalone logs and partial products separately against the inventory. Remove only confirmed closed outputs under Out. Never bulk-delete by extension or age. Preview again without retired IDs, verify the retained player, package and remote rollback, inspect Git status, and record actual reclaimed bytes and named exceptions privately.
