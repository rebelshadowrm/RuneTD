"""Audit RuneTD outputs. Only verified, disposable replay files can be removed."""
import argparse
import hashlib
import json
from pathlib import Path
import re
import stat
import subprocess
import zipfile

ROOT = Path(__file__).resolve().parents[1]
STAMP = r"\d{8}-\d{6}-\d{3}"
PASS = r"PASS  [a-f0-9]{32}"
CAPTURES = {name + ".png" for name in
            "battle1 battle2 builders craft placement rescue stats title training victory warning inventory comparison transfer spit slash fallen trace chain boss attunement rescueStory noSockets contracts route notices paths loadout builderSheet hoist tree reserveTree five swap payload rolls filter bench seal repair crafted journey spillway vault surge eclipse ledger ending specialist expeditions lastChance returnTrip exhausted tierOne tierTwo topTier shock runeHistory tempo cinder fateweave hagChoice "
            "door approach reply request handoff crystal glowstone hover advanced town runeStash emptyRoster roster twoHags atlas classPath market smith cutter hagPath refundPlan sixStarts highway pairHag pairOren pairWarden pairMara pairCantor pairFletch".split()}
PAYLOAD = CAPTURES | {"builders.json", "builders.json.bak", "player.log"}
ASSEMBLY = "RuneTD_Data/Managed/Assembly-CSharp.dll"
SUMMARY = {"run.json", "result.txt"}


def digest(path):
    with path.open("rb") as handle:
        return hashlib.file_digest(handle, "sha256").hexdigest()


def plain(path, directory=False):
    info = path.lstat()
    if getattr(info, "st_file_attributes", 0) & stat.FILE_ATTRIBUTE_REPARSE_POINT:
        return False
    if directory:
        return stat.S_ISDIR(info.st_mode)
    return stat.S_ISREG(info.st_mode) and info.st_nlink == 1


def require(condition, reason):
    if not condition:
        raise ValueError(reason)


def git(*args):
    return subprocess.check_output(["git", *args], cwd=ROOT, text=True).strip()


def register(run, log, width, height, player):
    """Called only by CheckPlayer after its child process has exited successfully."""
    require(run.parent == ROOT / "Out" / "Checks" and re.fullmatch(STAMP, run.name),
            "Unexpected replay path")
    require(all(plain(d, True) for d in (run.parent.parent, run.parent, run)), "Linked replay path")
    require(not (run / "player.log").exists() and not (run / "run.json").exists(), "Reused run")
    result = (run / "result.txt").read_text().strip()
    require(re.fullmatch(PASS, result), "Missing build identity")
    log.rename(run / "player.log")
    files = {p.name: digest(p) for p in run.iterdir() if p.name in PAYLOAD and plain(p)}
    record = {"schema": 1, "kind": "smoke", "id": run.name, "result": result,
              "player": player.name, "build_data": digest(player / "RuneTD_Data/globalgamemanagers"),
              "gameplay": digest(player / ASSEMBLY),
              "checkout": git("rev-parse", "HEAD"), "dirty": bool(git("status", "--porcelain")),
              "size": [width, height], "files": files}
    with (run / "run.json").open("x", encoding="utf8") as handle:
        json.dump(record, handle, indent=2)


def inspect(run, proof=False):
    require(re.fullmatch(STAMP, run.name) and plain(run, True), "unmanaged or linked")
    entries = list(run.iterdir())
    names = {p.name for p in entries}
    if proof:
        require({"KEEP", "player.log", "title.png"} <= names, "Incomplete pinned proof")
        names.remove("KEEP")
    else:
        require("KEEP" not in names, "pinned")
    require(SUMMARY <= names, "unregistered or failed")
    require(names <= SUMMARY | PAYLOAD and all(plain(p) for p in entries), "unknown or linked files")
    row = json.loads((run / "run.json").read_text(encoding="utf8"))
    require(isinstance(row, dict) and row.get("schema") == 1 and row.get("kind") == "smoke"
            and row.get("id") == run.name, "unknown record")
    result = (run / "result.txt").read_text().strip()
    require(re.fullmatch(PASS, result) and result == row.get("result"), "result mismatch")
    require(names != SUMMARY, "already compact")
    files = {p.name: digest(p) for p in entries if p.name in PAYLOAD}
    require(files == row.get("files"), "payload changed")
    return {**files, **{f: digest(run / f) for f in SUMMARY}}


def plan(checks, cutoff, selected):
    require(plain(checks.parent, True) and plain(checks, True), "Unsafe output root")
    candidates = {}
    kept = {}
    for run in sorted(checks.iterdir()):
        try:
            require(re.fullmatch(STAMP, run.name), "unmanaged")
            require(run.name < cutoff, "current or later")
            require(selected is None or run.name in selected, "outside reviewed list")
            files = inspect(run)
            candidates[run.name] = files
        except (ValueError, OSError) as error:
            kept[run.name] = str(error)
    return candidates, kept


def published():
    """Match the annotated source tags and uploaded Windows ZIPs on the project remote."""
    remote = git("ls-remote", "--tags", "origin")
    tags = {ref[10:-3]: sha for sha, ref in (line.split() for line in remote.splitlines())
            if ref.startswith("refs/tags/") and ref.endswith("^{}")}
    pages = subprocess.check_output(["gh", "api", "--paginate", "--slurp",
                                     "repos/rebelshadowrm/RuneTD/releases?per_page=100"])
    return {(r["tag_name"], tags.get(r["tag_name"]), a["digest"][7:])
            for page in json.loads(pages) for r in page if not r["draft"]
            for a in r["assets"] if a["name"] == "RuneTD.zip" and a["state"] == "uploaded"
            and (a.get("digest") or "").startswith("sha256:")}


def verify_release(root, rc, verify_commit, history=None):
    require(re.fullmatch(r"RC[0-9]{1,5}", rc), "Expected RC number")
    directory = root / "Out" / "Releases" / rc
    for folder in (directory.parent.parent, directory.parent, directory):
        require(plain(folder, True), "Unsafe release directory")
    manifest = directory / "release.json"
    require(plain(manifest), "Unsafe release record")
    record = json.loads(manifest.read_text(encoding="utf8"))
    require(record["id"] == rc and record["verified"] is True, "RC not verified")
    require(re.fullmatch(r"[a-f0-9]{40}", record["commit"]), "Expected full commit")
    builds = {}
    gameplay = {}
    for key in ("package", "rollback"):
        if key == "rollback" and "tag" in record[key]:
            prior = record[key]
            require(int(rc[2:]) > 1 and prior["tag"] == f"RC{int(rc[2:])-1}" and
                    re.fullmatch(r"[a-f0-9]{40}", prior["commit"]) and
                    prior["commit"] != record["commit"] and prior["sha256"] != record["package"]["sha256"],
                    "Expected previous candidate")
            if history is None:
                history = published()
            require((prior["tag"], prior["commit"], prior["sha256"]) in history, "Missing GitHub rollback")
            require((rc, record["commit"], record["package"]["sha256"]) in history, "RC not published")
            break
        path = root / "Out"
        parts = record[key]["path"].split("/")
        for name in parts:
            require(re.fullmatch(r"[A-Za-z0-9_-][A-Za-z0-9_.-]*", name), "Unsafe archive name")
            require(plain(path, True), "Linked archive parent")
            path = path / name
        require(plain(path) and path.suffix == ".zip" and digest(path) == record[key]["sha256"],
                "Archive missing or changed")
        with zipfile.ZipFile(path) as archive:
            require({"RuneTD.exe", "RuneTD_Data/globalgamemanagers"} <= set(archive.namelist())
                    and archive.testzip() is None, "Incomplete archive")
            require(archive.namelist().count(ASSEMBLY) == 1 and
                    archive.namelist().count("RuneTD_Data/globalgamemanagers") == 1, "Missing or duplicate build files")
            gameplay[key] = hashlib.sha256(archive.read(ASSEMBLY)).hexdigest()
            builds[key] = hashlib.sha256(archive.read("RuneTD_Data/globalgamemanagers")).hexdigest()
    if "rollback" in builds:
        require(builds["package"] != builds["rollback"] or gameplay["package"] != gameplay["rollback"],
                "No distinct rollback build")
    cutoff = record["evidence"]
    require(re.fullmatch(STAMP, cutoff), "Invalid evidence ID")
    checks = root / "Out" / "Checks"
    require(plain(checks, True) and plain(checks / cutoff, True), "Unsafe evidence root")
    result = checks / cutoff / "result.txt"
    require(plain(result) and re.fullmatch(PASS, result.read_text().strip())
            and result.read_text().strip() == "PASS  " + record["build"], "No matching PASS")
    require(plain(checks / cutoff / "KEEP"), "Pin release evidence first")
    verify_commit(record["commit"])
    selected = record["disposable"]
    require(isinstance(selected, list) and all(isinstance(name, str) and re.fullmatch(STAMP, name)
                                               for name in selected), "Expected reviewed run IDs")
    proof = inspect(checks / cutoff, proof=True)
    row = json.loads((checks / cutoff / "run.json").read_text(encoding="utf8"))
    require(row.get("build_data") == builds["package"], "Evidence is from a different build")
    # Only the original candidate predates recording the gameplay DLL in a replay.
    if rc != "RC1" or "gameplay" in row or builds["package"] == builds.get("rollback"):
        require(row.get("gameplay") == gameplay["package"], "Gameplay assembly does not match evidence")
    return cutoff, [digest(manifest), proof], set(selected)


def integrated(commit):
    remote = git("remote", "get-url", "origin").lower().removesuffix(".git")
    require(remote in {"https://github.com/rebelshadowrm/runetd", "git@github.com:rebelshadowrm/runetd"},
            "Unexpected remote")
    head = git("ls-remote", "--exit-code", "origin", "refs/heads/main").split()[0]
    git("merge-base", "--is-ancestor", commit, head)


def compact(checks, candidates):
    # No recursive removal. Reinspect each direct child and use only known basenames.
    for name, expected in candidates.items():
        require(re.fullmatch(STAMP, name) and plain(checks.parent, True) and plain(checks, True),
                "Unsafe replay path")
        run = checks / name
        require(inspect(run) == expected, "Replay changed since preview")
        for filename in sorted(expected.keys() & PAYLOAD):
            (run / filename).unlink()


def audit(root, rc=None, apply=None, verify_commit=integrated):
    checks = root / "Out" / "Checks"
    require(not apply or rc, "Apply requires a verified RC")
    if not rc and not checks.exists():
        print("No replay directory.")
        return
    cutoff, release, selected = verify_release(root, rc, verify_commit) if rc else ("99999999-999999-999", "", None)
    candidates, kept = plan(checks, cutoff, selected)
    size = sum((checks / name / f).stat().st_size for name, files in candidates.items() for f in files.keys() & PAYLOAD)
    token = hashlib.sha256(json.dumps([release, candidates], sort_keys=True).encode()).hexdigest()
    for name, reason in kept.items():
        print("KEEP", name, reason)
    for name, files in candidates.items():
        print("COMPACT" if rc else "REVIEW", name, ", ".join(sorted(files.keys() & PAYLOAD)))
    print(f"{len(candidates)} disposable replay(s), {size:,} bytes")
    if apply:
        require(token == apply, "Plan changed. Preview again.")
        compact(checks, candidates)
        print("Compacted. Summaries retained.")
    elif rc:
        print("Preview only. Plan digest", token)
    else:
        print("Inventory only. No verified release supplied.")
    return token


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--rc")
    parser.add_argument("--apply", metavar="PLAN_DIGEST")
    args = parser.parse_args()
    try:
        audit(ROOT, args.rc, args.apply)
    except (ValueError, TypeError, OSError, KeyError, subprocess.CalledProcessError, zipfile.BadZipFile) as error:
        raise SystemExit(f"Cleanup stopped: {error}") from error
