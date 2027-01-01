"""Run RuneTD's deterministic visual replay on an isolated Windows desktop."""
import argparse
import re
import ctypes as ct
from ctypes import wintypes as win
from pathlib import Path
import subprocess
import uuid
import _winapi as windows
from ReleaseCleanup import plain, register


class StartupInfo(ct.Structure):
    _fields_ = [
        ("cb", win.DWORD), ("reserved", win.LPWSTR), ("desktop", win.LPWSTR),
        ("title", win.LPWSTR), ("settings", win.DWORD * 8), ("show", win.WORD),
        ("size", win.WORD), ("reservedPtr", win.LPVOID), ("stdio", win.HANDLE * 3),
    ]


class ProcessInfo(ct.Structure):
    _fields_ = [("process", win.HANDLE), ("thread", win.HANDLE),
                ("pid", win.DWORD), ("tid", win.DWORD)]


def replay(exe, log, width, height):
    # Unity suppresses IMGUI repaint in a hidden window. A separate desktop lets
    # the player render normally without activating a window on the user's desktop.
    user = ct.WinDLL("user32", use_last_error=True)
    kernel = ct.WinDLL("kernel32", use_last_error=True)
    user.CreateDesktopW.restype = win.HANDLE
    name = "RuneTD-" + uuid.uuid4().hex
    desktop = user.CreateDesktopW(name, None, None, 0, 0x1FF, None)
    if not desktop:
        raise ct.WinError(ct.get_last_error())
    try:
        si = StartupInfo(cb=ct.sizeof(StartupInfo), desktop=name)
        pi = ProcessInfo()
        args = [str(exe), "-runeCheck", "-screen-fullscreen", "0", "-screen-width",
                str(width), "-screen-height", str(height), "-logFile", str(log)]
        cmd = ct.create_unicode_buffer(subprocess.list2cmdline(args))
        if not kernel.CreateProcessW(str(exe), cmd, None, None, False, 0, None,
                                     str(exe.parent), ct.byref(si), ct.byref(pi)):
            raise ct.WinError(ct.get_last_error())
        windows.CloseHandle(pi.thread)
        try:
            if windows.WaitForSingleObject(pi.process, 60000) == windows.WAIT_TIMEOUT:
                windows.TerminateProcess(pi.process, 2)
                raise TimeoutError(f"Replay timed out. See {log}")
            return windows.GetExitCodeProcess(pi.process)
        finally:
            windows.CloseHandle(pi.process)
    finally:
        user.CloseDesktop(win.HANDLE(desktop))


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--width", type=int, default=1280)
    parser.add_argument("--height", type=int, default=720)
    parser.add_argument("--player-dir", default="Windows", help="Direct child of Out containing RuneTD.exe")
    options = parser.parse_args()
    out = Path(__file__).resolve().parents[1] / "Out"
    if not re.fullmatch(r"[a-zA-Z0-9_-]+", options.player_dir):
        parser.error("Use one directory name under Out")
    player = out / options.player_dir
    if not plain(out, True) or not plain(player, True) or not plain(player / "RuneTD.exe"):
        parser.error("Expected a local, unlinked player")
    (out / "Checks").mkdir(exist_ok=True)
    if not plain(out / "Checks", True):
        parser.error("Linked checks directory")
    logfile = out / "Checks" / ("player-" + uuid.uuid4().hex + ".log")
    code = replay(player / "RuneTD.exe", logfile, options.width, options.height)
    lines = logfile.read_text(encoding="utf-8").splitlines()
    run = next((Path(s[12:]) for s in lines if s.startswith("Rune check: ")), None)
    if code or not run or not (run / "result.txt").read_text().startswith("PASS"):
        raise SystemExit(f"Replay failed. See {logfile}\n" + "\n".join(lines[-25:]))
    if f"Ready: 2 controls, {options.width}x{options.height}" not in lines:
        raise SystemExit(f"Unexpected title controls or resolution. See {logfile}")
    register(run, logfile, options.width, options.height, player)
    print("PASS", run)
