"""Exercise the exact signed ARM64 APK via Android's input path; no test APK."""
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
steps = []

def adb(*args):
    return subprocess.check_output(["adb", *args], timeout=60)

def logs():
    return adb("logcat", "-d", "-s", "Unity:V", "AndroidRuntime:E").decode(errors="replace")

def wait_for(marker, previous="", timeout=90):
    deadline = time.monotonic() + timeout
    baseline = previous.count(marker)
    while time.monotonic() < deadline:
        data = logs()
        bad = re.search(r"AHZA_FIELD_START_FAILED|Could not produce class with ID 331|NullReferenceException|MissingMethodException|InvalidOperationException|IndexOutOfRangeException|FATAL EXCEPTION", data)
        if bad:
            raise RuntimeError("Android player error: " + bad.group())
        if data.count(marker) > baseline:
            steps.append(marker)
            return
        time.sleep(1)
    raise RuntimeError("Missing runtime marker: " + marker)

def capture(name):
    png = adb("exec-out", "screencap", "-p")
    assert png[:8] == b"\x89PNG\r\n\x1a\n", "Screenshot unavailable"
    (out / (name + ".png")).write_bytes(png)
    return struct.unpack(">II", png[16:24])

def tap(x, y):
    w, h = capture("before-" + str(len(steps)))
    assert w > h, "Player is not landscape"
    scale = min(w / 16, h / 9)
    px = round(w / 2 + x * scale)
    py = round(h / 2 - y * scale)
    adb("shell", "input", "tap", str(px), str(py))

def transition(x, y, marker, name):
    previous = logs()
    tap(x, y)
    wait_for(marker, previous, 35)
    time.sleep(1)
    capture(name)

try:
    abi = adb("shell", "getprop", "ro.product.cpu.abilist").decode().strip()
    assert "arm64-v8a" in abi, "Emulator image lacks ARM64 translation: " + abi
    adb("install", "-r", str(root / "AhzaKids-FIELD.apk"))
    adb("shell", "pm", "clear", pkg)
    adb("logcat", "-c")
    adb("shell", "monkey", "-p", pkg, "-c", "android.intent.category.LAUNCHER", "1")
    wait_for("AHZA_FIELD_READY 0.14.7", timeout=150)
    time.sleep(2)
    capture("01-select")
    transition(6.1, .3, "AHZA_FIELD_VEHICLE rally", "02-next-car")
    transition(7.05, 3.56, "AHZA_FIELD_STAGE Garage", "03-garage")
    transition(6.52, 3.56, "AHZA_FIELD_STAGE WorldSelect", "04-destination")
    transition(-5.325, .88, "AHZA_FIELD_STAGE Ride", "05-ride")
    transition(6.52, 3.56, "AHZA_FIELD_STAGE Garage", "06-return-garage")
    evidence = json.loads((root / "FIELD-evidence.json").read_text())
    (out / "result.json").write_text(json.dumps({"commit": evidence["commit"], "apk_sha256": evidence["sha256"], "status": "PASS", "steps": steps, "emulator_abi": abi}, indent=2))
    print("Exact-source Android touch smoke PASS", steps)
finally:
    (out / "logcat.txt").write_text(logs())
