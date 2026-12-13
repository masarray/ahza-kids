"""P0 recovery: diagnose and exercise the already-built exact signed FIELD APK."""
import hashlib
import json
import re
import struct
import subprocess
import time
from pathlib import Path

root = Path("build/Android")
out = root / "runtime-smoke"
out.mkdir(parents=True, exist_ok=True)
pkg = "com.masarray.ahzakids"
expected_commit = "653cf0ba5b58c5eab76d4b61466dd24068d9f7df"
expected_digest = "a96d1717ceed5915b7a8fe1c7c6f8326274080c42a9c32f0a3cabf08a239c514"
steps = []
state = {"commit": expected_commit, "apk_sha256": expected_digest, "status": "FAIL", "steps": steps}

def adb(*args, timeout=60):
    return subprocess.check_output(["adb", *args], stderr=subprocess.STDOUT, timeout=timeout)

def cmd(*args, timeout=60):
    return adb(*args, timeout=timeout).decode(errors="replace").strip()

def launch_activity(component):
    return cmd("shell", "am", "start", "-W", "-S", "-n", component, timeout=90)

def self_test():
    # Execute the production wrapper and launch path, not an imitation.
    from unittest.mock import patch
    component = pkg + "/.UnityPlayerActivity"
    with patch.object(subprocess, "check_output", return_value=b"Status: ok\n") as run:
        assert launch_activity(component) == "Status: ok"
        run.assert_called_once_with(["adb", "shell", "am", "start", "-W", "-S", "-n", component], stderr=subprocess.STDOUT, timeout=90)
    with patch.object(subprocess, "check_output", return_value=b" x86_64,arm64-v8a\n") as run:
        assert cmd("shell", "getprop", "ro.product.cpu.abilist") == "x86_64,arm64-v8a"
        run.assert_called_once_with(["adb", "shell", "getprop", "ro.product.cpu.abilist"], stderr=subprocess.STDOUT, timeout=60)
    with patch.object(subprocess, "check_output", side_effect=subprocess.TimeoutExpired("adb", 90)):
        try:
            launch_activity(component)
        except subprocess.TimeoutExpired:
            pass
        else:
            raise AssertionError("Timeout must propagate")
    print("P0 command/launch preflight PASS", flush=True)

def logs():
    return cmd("logcat", "-b", "all", "-d", "-v", "threadtime")

def evidence(name, *args):
    try:
        (out / name).write_bytes(adb(*args))
    except Exception as exc:
        (out / name).write_text(str(exc))

def capture(name):
    png = adb("exec-out", "screencap", "-p")
    if png[:8] != b"\x89PNG\r\n\x1a\n":
        raise RuntimeError("Screenshot unavailable")
    (out / (name + ".png")).write_bytes(png)
    return struct.unpack(">II", png[16:24])

def wait_for(marker, previous="", timeout=90):
    deadline = time.monotonic() + timeout
    baseline = previous.count(marker)
    while time.monotonic() < deadline:
        data = logs()
        # Restrict Unity managed errors to Unity messages; do not mistake unrelated OS logs for game errors.
        bad = next((line for line in data.splitlines() if re.search(r"AHZA_FIELD_START_FAILED|Could not produce class with ID 331", line) or ("Unity" in line and re.search(r"NullReferenceException|MissingMethodException|InvalidOperationException|IndexOutOfRangeException", line))), None)
        if bad:
            raise RuntimeError("Android player error: " + bad)
        if data.count(marker) > baseline:
            steps.append(marker)
            print("PASS", marker, flush=True)
            return
        time.sleep(1)
    raise RuntimeError("Missing runtime marker: " + marker)

def tap(x, y):
    w, h = capture("before-" + str(len(steps)))
    if w <= h:
        raise RuntimeError("Player is not landscape")
    scale = min(w / 16, h / 9)
    cmd("shell", "input", "tap", str(round(w / 2 + x * scale)), str(round(h / 2 - y * scale)))

def transition(x, y, marker, name):
    previous = logs()
    tap(x, y)
    wait_for(marker, previous, 45)
    time.sleep(1)
    capture(name)

if __name__ == "__main__":
    import sys
    if sys.argv[1:] == ["--self-test"]:
        self_test()
        sys.exit(0)
    if sys.argv[1:]:
        raise SystemExit("Unknown arguments")

try:
    apk = root / "AhzaKids-FIELD.apk"
    report = json.loads((root / "FIELD-evidence.json").read_text())
    digest = hashlib.sha256(apk.read_bytes()).hexdigest()
    if report["commit"] != expected_commit or report["sha256"] != digest or digest != expected_digest:
        raise RuntimeError("Exact-source APK identity mismatch")
    abi = cmd("shell", "getprop", "ro.product.cpu.abilist")
    state["emulator_abi"] = abi
    print("ABI:", abi, flush=True)
    if "arm64-v8a" not in abi:
        raise RuntimeError("Emulator image lacks ARM64 support")
    install = cmd("install", "-r", str(apk))
    print("Install:", install, flush=True)
    if "Success" not in install:
        raise RuntimeError("APK install failed")
    cmd("shell", "pm", "clear", pkg)
    cmd("shell", "input", "keyevent", "82")
    component = cmd("shell", "cmd", "package", "resolve-activity", "--brief", "-a", "android.intent.action.MAIN", "-c", "android.intent.category.LAUNCHER", pkg).splitlines()[-1]
    if not component.startswith(pkg + "/"):
        raise RuntimeError("Cannot resolve game launcher: " + component)
    state["launcher"] = component
    cmd("logcat", "-c")
    launch = launch_activity(component)
    (out / "launch.txt").write_text(launch)
    print(launch, flush=True)
    if "Error:" in launch or "Status: ok" not in launch:
        raise RuntimeError("Activity launch failed")
    time.sleep(3)
    capture("00-after-launch")
    evidence("activity-after-launch.txt", "shell", "dumpsys", "activity", "activities")
    evidence("process-after-launch.txt", "shell", "ps", "-A")
    wait_for("AHZA_FIELD_READY 0.14.7", timeout=150)
    time.sleep(2)
    capture("01-select")
    transition(6.1, .3, "AHZA_FIELD_VEHICLE rally", "02-next-car")
    transition(7.05, 3.56, "AHZA_FIELD_STAGE Garage", "03-garage")
    transition(6.52, 3.56, "AHZA_FIELD_STAGE WorldSelect", "04-destination")
    transition(-5.325, .88, "AHZA_FIELD_STAGE Ride", "05-ride")
    transition(6.52, 3.56, "AHZA_FIELD_STAGE Garage", "06-return-garage")
    state["status"] = "PASS"
except Exception as exc:
    state["error"] = str(exc)
    print("FAIL:", exc, flush=True)
    raise
finally:
    (out / "result.json").write_text(json.dumps(state, indent=2))
    evidence("logcat.txt", "logcat", "-b", "all", "-d", "-v", "threadtime")
    evidence("activity-final.txt", "shell", "dumpsys", "activity", "activities")
    evidence("window-final.txt", "shell", "dumpsys", "window", "windows")
    evidence("process-final.txt", "shell", "ps", "-A")
    evidence("package.txt", "shell", "dumpsys", "package", pkg)
    evidence("exit-info.txt", "shell", "dumpsys", "activity", "exit-info", pkg)
    try:
        capture("99-final")
    except Exception as exc:
        print("Final capture unavailable:", exc, flush=True)
    # Keep actionable player diagnostics in the job log as well as the artifact.
    log = (out / "logcat.txt").read_text(errors="replace")
    selected = [line for line in log.splitlines() if re.search(r"com\.masarray\.ahzakids|\bUnity\s*:|AndroidRuntime|Fatal signal|NativeBridge|houdini|ndk_translation|AHZA_FIELD", line, re.I)]
    print("\n".join(selected[-350:]), flush=True)
