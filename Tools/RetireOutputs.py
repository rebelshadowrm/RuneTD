"""Retire reviewed Rune TD output after verifying the current player and GitHub releases."""
import argparse
import hashlib
import json
import re
import zipfile

import ReleaseCleanup as rc

BURST = "RuneTD_BurstDebugInformation_DoNotShip/Data/Plugins/x86_64/lib_burst_generated.txt"


def inventory(folder):
    """Never follow a link or infer consent from the folder's name alone."""
    rc.require(rc.plain(folder, True), f"Unsafe directory {folder}")
    files = {}
    for path in folder.iterdir():
        if rc.plain(path, True):
            files.update(inventory(path))
        else:
            rc.require(rc.plain(path), f"Unsafe file {path}")
            files[path] = rc.digest(path)
    return files


def player_files(folder, package):
    files = inventory(folder)
    with zipfile.ZipFile(package) as archive:
        expected = {name: hashlib.sha256(archive.read(name)).hexdigest() for name in archive.namelist()}
        actual = {p.relative_to(folder).as_posix(): h for p, h in files.items()}
        rc.require(len(expected) == len(archive.namelist()) and actual == expected,
                   f"Player differs from archive: {folder}")
    return files


def manifest(out, tag):
    folder = out / "Releases" / tag
    path = folder / "release.json"
    rc.require(rc.plain(folder, True) and rc.plain(path), "Invalid release path")
    record = json.loads(path.read_bytes())
    rc.require(record["id"] == tag and record["verified"] is True and
               record["package"]["path"] == f"Releases/{tag}/RuneTD.zip", "Unexpected release record")
    return record


def superseded(out, tag, history):
    folder = out / (tag + "Player")
    package = out / "Releases" / tag / "RuneTD.zip"
    record = manifest(out, tag)
    sha = record["package"]["sha256"]
    rc.require((tag, record["commit"], sha) in history, f"Missing GitHub build {tag}")
    rc.require(rc.plain(package) and rc.digest(package) == sha, f"Changed ZIP {tag}")
    files = player_files(folder, package) if folder.exists() else {}
    files[package] = sha
    return files


def review(out, tag, history, exports, runs, integrated=rc.integrated):
    cutoff, proof, _ = rc.verify_release(out.parent, tag, integrated, history)
    current = manifest(out, tag)
    rc.require((tag, current["commit"], current["package"]["sha256"]) in history, "Unpublished candidate")
    player = out / (tag + "Player")
    shipping = player_files(player, out / current["package"]["path"])
    allowed = {p.relative_to(player).as_posix() for p in shipping} | {BURST}
    groups = {}
    for directory in (out / "Releases").iterdir():
        old = directory.name
        if re.fullmatch(r"RC[1-9]\d*", old) and int(old[2:]) < int(tag[2:]):
            rc.require(rc.plain(directory, True), "Unsafe historical folder")
            if (directory / "RuneTD.zip").exists():
                groups[old] = superseded(out, old, history)
    for name in exports:
        rc.require(re.fullmatch("[A-Za-z][A-Za-z0-9_-]*", name) and
                   not re.fullmatch(r"RC\d+Player|Checks|Releases", name, re.I), "Unsafe export name")
        folder = out / name
        files = inventory(folder)
        paths = {p.relative_to(folder).as_posix() for p in files}
        rc.require(paths <= allowed and (paths == {BURST} or {"RuneTD.exe", rc.ASSEMBLY} <= paths),
                   f"Unrecognized development export {name}")
        groups["Export " + name] = files
    for name in runs:
        rc.require(re.fullmatch(rc.STAMP, name) and name < cutoff, "Protected or invalid replay")
        folder = out / "Checks" / name
        files = rc.inspect(folder, proof=(folder / "KEEP").exists())
        rc.require((folder / "result.txt").read_text().split()[1] != current["build"], "Current build replay")
        groups["Replay " + name] = {folder / f: h for f, h in files.items()}
        if (folder / "KEEP").exists():
            rc.require((folder / "KEEP").stat().st_size == 0, "Annotated pin")
            groups["Replay " + name][folder / "KEEP"] = rc.digest(folder / "KEEP")
    return proof, groups


def apply_plan(out, proof, groups, apply=None):
    files = {}
    for label, batch in groups.items():
        print(label, len(batch), "files", sum(p.stat().st_size for p in batch), "bytes")
        files.update(batch)
    records = {p.relative_to(out).as_posix(): sha for p, sha in files.items()}
    token = hashlib.sha256(json.dumps([proof, records], sort_keys=True).encode()).hexdigest()
    print(len(files), "files,", sum(p.stat().st_size for p in files), "bytes")
    if apply is None:
        print("Preview only. Plan digest", token)
        return token
    rc.require(apply == token, "Plan changed. Preview again.")
    # Delete only hashed files. Keep release records, and remove only empty directories.
    dirs = set()
    for path, sha in files.items():
        rc.require(out in path.parents and rc.plain(out, True), "Unsafe output root")
        for parent in path.parents:
            if parent == out:
                break
            rc.require(rc.plain(parent, True), "Linked parent")
            if parent.parent != out or parent.name not in {"Checks", "Releases"}:
                dirs.add(parent)
        rc.require(rc.plain(path) and rc.digest(path) == sha, f"Changed file {path}")
        path.unlink()
    for path in sorted(dirs, key=lambda p: -len(p.parts)):
        if rc.plain(path, True) and not any(path.iterdir()):
            path.rmdir()


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--rc", required=True)
    parser.add_argument("--exports", nargs="*", default=[])
    parser.add_argument("--runs", nargs="*", default=[])
    parser.add_argument("--apply", metavar="PLAN_DIGEST")
    args = parser.parse_args()
    output = rc.ROOT / "Out"
    plan = review(output, args.rc, rc.published(), args.exports, args.runs)
    apply_plan(output, *plan, args.apply)
