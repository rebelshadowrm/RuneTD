---
name: runetd-playtest
description: Compile and check RuneTD rules, run the Windows Unity player on an isolated desktop, inspect game-only captures, and distinguish source checks from packaged build proof.
---

# Reproduce a RuneTD result

Run from the Git root on Windows with Python 3.11+, Git LFS, Unity CLI and the editor in ProjectSettings/ProjectVersion.txt. The rules script uses the default Hub installation. Verify Git LFS assets are materialized, check `git status -sb`, `git rev-parse HEAD` and `unity status`. Use the matching open project. Do not take over the mouse, send system keys or use the player's profile for automation.

**Rules.** For simulation or reward changes run:

~~~powershell
powershell -NoProfile -ExecutionPolicy Bypass -File Tools/CheckExpedition.ps1
~~~

This compiles the production simulation with Unity's Mono. The baseline includes 12 opening outcomes, retry isolation, role credit, both full routes, five slots, rune exclusivity and talents. The current fixtures are deterministic. When replacing a mechanic, add a test for the successor and explain the retired expectation.

**Player.** For UI and integration changes, recompile and build using the matching connected editor. Preserve a working archive before replacing the development export. Run each command separately and stop on error.

~~~powershell
unity recompile
unity cmd build run --target StandaloneWindows64 --output-path Out/Windows/RuneTD.exe --confirm true --wait --timeout 600 --result-only
python -B Tools/CheckPlayer.py
python -B Tools/CheckPlayer.py --width 1920 --height 1080
~~~

Check the build result for Succeeded and zero errors. A failed export may leave an older executable. The replay expects this project's instrumented player under Out/Windows. It opens a private Windows desktop because hidden windows skip repaint. It clicks the rendered controls with a deterministic clock, saves a disposable profile, and checks loss, retry, rescue, pause, socket changes, victory, statistics and builder switching. It does not test physical input or natural timing.

Inspect the printed Out/Checks run. Read result.txt and player.log. Check title, choice, coverage, combat, meter contrast, recap and focus alignment. run.json records the checkout at test time, dirty state, size and payload hashes. It cannot identify the source of a stale binary. Match the build GUID separately to the build record. Pin milestone proof or open investigations with a KEEP marker in that run. On failure retain the log and first mismatch and repeat the exact case after a focused fix.

**Candidate.** Record commit, dirty state, included PRs, build GUID, editor version, archive hash and rollback. Extract into a new folder under Out. Verify a clean ordinary launch separately. Use the isolated replay only on a build known to implement -runeCheck. For an instrumented extracted player, put RuneTD.exe directly in Out/PackageTest and run `python -B Tools/CheckPlayer.py --player-dir PackageTest`. Use a clean direct child of Out, keeping the development build intact.

Verify PASS plus the expected GUID, compare the extracted files to the archive, and pin the registered proof. The current baseline contains replay controls. A public release needs a separate test build or external driver and clean production verification. Never claim that a scripted pass establishes difficulty, personal preference or manual launch.
