"""Exercise the cleanup gate only inside synthetic trees under project-local Out."""
from contextlib import redirect_stdout
import io
import hashlib
import json
import os
import re
from pathlib import Path
import subprocess
import tempfile
import unittest
import zipfile

import ReleaseCleanup as cleanup
import RetireOutputs as retire


class CleanupTest(unittest.TestCase):
    def setUp(self):
        parent = cleanup.ROOT / "Out"
        parent.mkdir(exist_ok=True)
        self.assertTrue(cleanup.plain(parent, True))
        scratch = tempfile.TemporaryDirectory(dir=parent)
        self.addCleanup(scratch.cleanup)
        self.root = Path(scratch.name)
        self.out = self.root / "Out"
        self.checks = self.out / "Checks"
        self.old = self.run_dir("001")
        self.pinned = self.run_dir("002")
        self.proof = self.run_dir("003")
        self.new = self.run_dir("004")
        for path in [self.pinned, self.proof]:
            (path / "KEEP").touch()
        self.release = self.out / "Releases" / "RC1"
        self.release.mkdir(parents=True)
        data = {"id": "RC1", "verified": True, "commit": "a"*40, "build": "b"*32,
                "disposable": [self.old.name, self.pinned.name, self.new.name],
                "evidence": self.proof.name}
        for key in ("package", "rollback"):
            archive = self.out / (key + ".zip")
            with zipfile.ZipFile(archive, "w") as z:
                z.writestr("RuneTD.exe", key)
                z.writestr(cleanup.ASSEMBLY, key + "-code")
                z.writestr("RuneTD_Data/globalgamemanagers", key)
            data[key] = {"path": archive.name, "sha256": cleanup.digest(archive)}
        (self.release / "release.json").write_text(json.dumps(data))

    def run_dir(self, suffix):
        path = self.checks / ("20270101-103000-" + suffix)
        path.mkdir(parents=True)
        result = "PASS  " + "b"*32
        (path / "result.txt").write_text(result)
        (path / "title.png").write_bytes(b"disposable")
        (path / "player.log").write_text("ready")
        record = {"kind":"smoke", "schema":1, "result":result, "id":path.name,
                  "gameplay":hashlib.sha256(b"package-code").hexdigest(),
                  "build_data":hashlib.sha256(b"package").hexdigest(),
                  "files":{n:cleanup.digest(path / n) for n in ("title.png","player.log")}}
        (path / "run.json").write_text(json.dumps(record))
        return path

    def preview(self, token=None, verify=None):
        with redirect_stdout(io.StringIO()):
            return cleanup.audit(self.root, "RC1", token, verify or (lambda sha: self.assertEqual(sha,"a"*40)))

    def published_pair(self):
        history = set()
        for number, key in enumerate(("rollback", "package"), 1):
            tag = f"RC{number}"
            directory = self.out / "Releases" / tag
            directory.mkdir(exist_ok=True)
            path = directory / "RuneTD.zip"
            (self.out / (key + ".zip")).rename(path)
            with zipfile.ZipFile(path) as archive:
                archive.extractall(self.out / (tag + "Player"))
            commit = str(number) * 40
            package = {"path": path.relative_to(self.out).as_posix(), "sha256": cleanup.digest(path)}
            record = {"id": tag, "verified": True, "commit": commit, "build": "b"*32,
                      "package": package, "evidence": self.proof.name, "disposable": []}
            if number == 2:
                record["rollback"] = previous
            previous = {"tag": tag, "commit": commit, "sha256": package["sha256"]}
            (directory / "release.json").write_text(json.dumps(record))
            history.add((tag, commit, package["sha256"]))
        return history

    def retirement(self, history, exports=(), runs=()):
        return retire.review(self.out, "RC2", history, exports, runs, lambda sha: None)

    def test_github_retirement_is_repeatable(self):
        history = self.published_pair()
        with redirect_stdout(io.StringIO()):
            plan = self.retirement(history)
            token = retire.apply_plan(self.out, *plan)
            self.assertTrue((self.out / "RC1Player").exists())
            retire.apply_plan(self.out, *self.retirement(history), token)
        self.assertFalse((self.out / "RC1Player").exists())
        self.assertFalse((self.release / "RuneTD.zip").exists())
        self.assertTrue((self.release / "release.json").exists())
        self.assertTrue((self.out / "RC2Player" / "RuneTD.exe").exists())
        self.assertTrue(self.pinned.exists())
        self.assertEqual(self.retirement(history)[1], {})

    def test_github_release_requires_source_and_digest(self):
        history = self.published_pair()
        for tag, commit, sha in history:
            for change in [(tag, "c"*40, sha), (tag, commit, "d"*64)]:
                with self.assertRaises(ValueError):
                    self.retirement(history - {(tag, commit, sha)} | {change})

    def test_no_unrecognized_exports_or_current_players(self):
        history = self.published_pair()
        extra = self.out / "RC1Player" / "notes.md"
        extra.touch()
        with self.assertRaises(ValueError):
            self.retirement(history)
        extra.unlink()
        for export in ("../other", "RC2Player", "rc2player", "Checks"):
            with self.assertRaises(ValueError):
                self.retirement(history, [export])
        for run in (self.proof, self.new, self.pinned):
            with self.assertRaises(ValueError):
                self.retirement(history, runs=[run.name])

    def test_explicit_expired_pin_and_changed_export(self):
        history = self.published_pair()
        result = "PASS  " + "c"*32
        (self.pinned / "result.txt").write_text(result)
        log = self.pinned / "run.json"
        log.write_text(json.dumps({**json.loads(log.read_text()), "result": result}))
        folder = self.out / "Dev"
        with zipfile.ZipFile(self.release / "RuneTD.zip") as archive:
            archive.extractall(folder)
        with redirect_stdout(io.StringIO()):
            plan = self.retirement(history, ["Dev"], [self.pinned.name])
            token = retire.apply_plan(self.out, *plan)
            (folder / "RuneTD.exe").write_bytes(b"newer")
            with self.assertRaises(ValueError):
                retire.apply_plan(self.out, *self.retirement(history, ["Dev"], [self.pinned.name]), token)
        self.assertTrue(self.pinned.exists())
        self.assertTrue((folder / "RuneTD.exe").exists())

    def test_only_registered_payload_removed(self):
        token = self.preview()
        self.assertTrue((self.old / "title.png").exists())
        self.preview(token)
        self.assertEqual({p.name for p in self.old.iterdir()}, cleanup.SUMMARY)
        for path in (self.new, self.pinned, self.proof):
            self.assertTrue((path / "title.png").exists())
        self.preview(self.preview())

    def test_named_replay_frames_are_registered(self):
        source = cleanup.ROOT / "Assets/RuneTD/LanternRun.Replay.cs"
        names = re.findall(r'Capture\("([^"]+)"\)', source.read_text(encoding="utf8"))
        self.assertTrue(names)
        self.assertEqual({name + ".png" for name in names} - cleanup.CAPTURES, set())

    def test_story_and_town_frames_are_registered_and_protected(self):
        manifest = self.proof / "run.json"
        row = json.loads(manifest.read_text())
        for name in "door approach reply request handoff crystal glowstone market smith cutter hagPath refundPlan".split():
            picture = self.proof / (name + ".png")
            picture.write_bytes(name.encode())
            row["files"][picture.name] = cleanup.digest(picture)
        manifest.write_text(json.dumps(row))
        self.preview()
        picture.write_bytes(b"changed")
        with self.assertRaises(ValueError):
            self.preview()

    def test_incremental_player(self):
        archive = self.out / "rollback.zip"
        with zipfile.ZipFile(archive, "w") as z:
            z.writestr("RuneTD.exe", "rollback")
            z.writestr("RuneTD_Data/globalgamemanagers", "package")
            z.writestr(cleanup.ASSEMBLY, "earlier-code")
        manifest = self.release / "release.json"
        data = json.loads(manifest.read_text())
        data["rollback"]["sha256"] = cleanup.digest(archive)
        manifest.write_text(json.dumps(data))
        token = self.preview()
        record = self.proof / "run.json"
        row = json.loads(record.read_text())
        for mismatch in (None, hashlib.sha256(b"earlier-code").hexdigest()):
            row["gameplay"] = mismatch
            record.write_text(json.dumps(row))
            with self.assertRaisesRegex(ValueError, "Gameplay assembly"):
                self.preview(token)
            self.assertTrue((self.old / "title.png").exists())

    def test_no_remote_proof(self):
        token = self.preview()
        def unmerged(sha):
            raise subprocess.CalledProcessError(1, "merge-base")
        with self.assertRaises(subprocess.CalledProcessError):
            self.preview(token, unmerged)
        self.assertTrue((self.old / "title.png").exists())

    def test_earlier_unlisted_work_stays(self):
        other = self.run_dir("000")
        self.preview(self.preview())
        self.assertTrue((other / "title.png").exists())

    def test_proof_loss_invalidates_approval(self):
        token = self.preview()
        (self.proof / "title.png").unlink()
        with self.assertRaises(ValueError):
            self.preview(token)
        self.assertTrue((self.old / "title.png").exists())

    def test_metadata_in_digest(self):
        token = self.preview()
        for folder in (self.old, self.proof):
            manifest = folder / "run.json"
            original = manifest.read_text()
            manifest.write_text(original + "\n")
            with self.assertRaises(ValueError):
                self.preview(token)
            manifest.write_text(original)

    def test_missing_rollback(self):
        token = self.preview()
        (self.out / "rollback.zip").unlink()
        with self.assertRaises(OSError):
            self.preview(token)
        self.assertTrue((self.old / "title.png").exists())

    def test_repackaged_current_build(self):
        archive = self.out / "rollback.zip"
        archive.write_bytes((self.out / "package.zip").read_bytes())
        with zipfile.ZipFile(archive, "a") as z:
            z.comment = b"looks different"
        manifest = self.release / "release.json"
        data = json.loads(manifest.read_text())
        data["rollback"]["sha256"] = cleanup.digest(archive)
        manifest.write_text(json.dumps(data))
        with self.assertRaisesRegex(ValueError, "distinct rollback"):
            self.preview()

    def test_changed_zip_or_evidence(self):
        token = self.preview()
        (self.proof / "result.txt").write_text("FAIL")
        with self.assertRaises(ValueError):
            self.preview(token)
        (self.proof / "result.txt").write_text("PASS  " + "b"*32)
        (self.out / "package.zip").write_bytes(b"changed")
        with self.assertRaises(ValueError):
            self.preview(token)

    def test_late_edits_and_unrecognized_files(self):
        token = self.preview()
        for file, value in (("KEEP",""), ("idea.json","private"), ("result.txt","FAIL"),
                            ("run.json","{"), ("title.png","edited")):
            with self.subTest(file=file):
                path = self.old / file
                before = path.read_bytes() if path.exists() else None
                path.write_text(value)
                with self.assertRaises(ValueError):
                    self.preview(token)
                self.assertTrue((self.old / "title.png").exists())
                if before is None:
                    path.unlink()
                else:
                    path.write_bytes(before)

    def test_linked_payload(self):
        token = self.preview()
        os.link(self.old / "title.png", self.root / "source.png")
        with self.assertRaises(ValueError):
            self.preview(token)
        self.assertTrue((self.old / "title.png").exists())

    def test_linked_directory(self):
        target = self.root / "other"
        self.old.rename(target)
        if os.name == "nt":
            subprocess.run(["cmd.exe", "/d", "/c", "mklink", "/J", str(self.old), str(target)],
                           check=True, stdout=subprocess.DEVNULL)
        else:
            self.old.symlink_to(target, target_is_directory=True)
        with self.assertRaises(ValueError):
            cleanup.inspect(self.old)
        self.assertTrue((target / "title.png").exists())

    def test_escape(self):
        manifest = self.release / "release.json"
        data = json.loads(manifest.read_text())
        data["package"]["path"] = "../outside.zip"
        manifest.write_text(json.dumps(data))
        with self.assertRaises(ValueError):
            self.preview()


if __name__ == "__main__":
    unittest.main()
