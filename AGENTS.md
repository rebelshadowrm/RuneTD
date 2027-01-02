# RuneTD working agreement

The repository root is the Unity project. Keep the playable scene and version in sync with ProjectSettings. Restore Git LFS before opening a fresh checkout. Place builds, logs, test saves, captures and temporary work under ignored Out. Keep private design, reference material, decisions and handoffs in ignored docs/internal. If available, begin with docs/internal/NOW.md. A fresh checkout can use the PR description and the procedures below independently.

## Player-facing UI

Show what an action does through layout, item art, state and feedback. Remove redundant headings, visible-space counts, permanent key legends and instructions that repeat obvious controls. Keep shortcuts in contextual tooltips or optional help. A small Alt hint in an item tooltip is fine. Preserve meaningful choices, failure reasons and necessary tutorial beats. Check the rendered screen before adding more text.

## One player outcome at a time

1. Establish the current branch, integrated revision, open work and known failures. Keep existing local edits separate. State the observable outcome and the smallest check that can disprove it.
2. Make a reviewable PR with one purpose, evidence, limits, rollback and the remaining milestone gap. Separate independent changes. If a PR needs an open predecessor, state the base and test the combined branch. Keep the latest playable available.
3. Review the diff for accidental project settings, private files, stale art, broken Unity references and source changes without metadata. Use [runetd-playtest](.agents/skills/runetd-playtest/SKILL.md) for affected checks. Verify changed interactions and one adjacent regression. Clean or isolate test profiles.
4. Track local, pushed, open, reviewed and integrated states separately. Merge only with authority and satisfied repository checks. Verify the actual integrated SHA, rerun the affected checks there, then mark the step complete. Never treat a branch push as a release. Advance independent work while dependencies are pending.
5. Compare the combined playable path against the milestone after every integration. If a dependency blocks it, split a focused PR for the missing behavior. Record the current action, PR status, working export, unresolved risks and next check privately.

## Release boundary

Issue an RC when the integrated changes add a coherent, demonstrable improvement. Record a unique ID, included PRs, exact commit and build, package digest, launch path, prior rollback, checks, skips and known issues. Test the extracted package. Preserve one short visual question and one gameplay question for human review. Rebuilding creates a new identity.

Use [runetd-rc-cleanup](.agents/skills/runetd-rc-cleanup/SKILL.md) to audit the whole cycle, even if no files are removed. Publish each verified Windows ZIP as a GitHub prerelease on an annotated tag at the integrated commit. Verify the remote tag and package digest before retiring older local players, archives, expired proofs and development exports. Preserve the current player and proof, GitHub rollback, active investigations and reusable or unfinished tools. Record reclaimed bytes and retained exceptions before beginning the next cycle. Do not publish internal planning, captured profiles or review references.
