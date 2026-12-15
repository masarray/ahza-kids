"""Qualify exact-source signed FIELD APK using verified Android launch and real touch."""
import hashlib
from contextlib import contextmanager
import os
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
expected_commit = os.environ.get("GITHUB_SHA", "")
expected_version = "0.16.4"
steps = []
state = {"commit": expected_commit, "apk_sha256": None, "status": "FAIL", "steps": steps}

def adb(*args, timeout=60):
    return subprocess.check_output(["adb", *args], stderr=subprocess.STDOUT, timeout=timeout)

def cmd(*args, timeout=60):
    return adb(*args, timeout=timeout).decode(errors="replace").strip()

def launch_activity(component):
    return cmd("shell", "am", "start", "-W", "-S", "-n", component, timeout=90)

def prepare_emulator():
    # This is a disposable CI AVD, not a change to the game or a user's device.
    cmd("shell", "settings", "put", "secure", "immersive_mode_confirmations", "confirmed")
    if cmd("shell", "settings", "get", "secure", "immersive_mode_confirmations") != "confirmed":
        raise RuntimeError("Emulator immersive confirmation could not be configured")

def isolate_emulator_messaging():
    # Only the disposable CI AVD: Google Messages ANR stole focus in run 49059657912.
    package = "com.google.android.apps.messaging"
    packages = cmd("shell", "pm", "list", "packages", "--user", "0").splitlines()
    if "package:" + package not in packages:
        return
    cmd("shell", "am", "force-stop", "--user", "0", package)
    cmd("shell", "pm", "disable-user", "--user", "0", package)
    disabled = cmd("shell", "pm", "list", "packages", "-d", "--user", "0").splitlines()
    if "package:" + package not in disabled:
        raise RuntimeError("CI Messages package isolation could not be verified")
    print("CI AVD: unrelated Messages package disabled", flush=True)

def immersive_visible(windows):
    # Check the actual WindowManager surface rather than matching unrelated log text.
    for section in re.split(r"(?m)^  Window #\d+ ", windows)[1:]:
        if "ImmersiveModeConfirmation" in section.splitlines()[0]:
            if "mHasSurface=true" in section and "isVisible=true" in section:
                return True
    return False

def dismiss_immersive():
    windows = cmd("shell", "dumpsys", "window", "windows")
    if not immersive_visible(windows):
        return False
    w, h = capture("system-immersive-confirmation")
    # Exact fallback for the observed API35 Pixel_5 landscape surface (run 49046884173).
    # Only click when WindowManager confirms the visible system prompt and geometry matches.
    if (w, h) != (2340, 1080):
        raise RuntimeError("Visible Android immersive prompt on unexpected display geometry")
    cmd("shell", "input", "tap", "1697", "522")
    time.sleep(1)
    return True

def launcher_anr_visible(windows):
    # Only the exact unrelated Pixel Launcher ANR, observed in V8 run 49093710851.
    # Never suppress an Ahza Kids ANR or an unknown system dialog.
    for section in re.split(r"(?m)^  Window #\d+ ", windows)[1:]:
        if "Application Not Responding: com.google.android.apps.nexuslauncher}" in section.splitlines()[0]:
            if "mHasSurface=true" in section and "isVisible=true" in section:
                return True
    return False

def recover_launcher_anr():
    windows = cmd("shell", "dumpsys", "window", "windows")
    if not launcher_anr_visible(windows):
        return False
    capture("system-launcher-anr")
    print("CI AVD: confirmed unrelated Pixel Launcher ANR; force-stop launcher only", flush=True)
    cmd("shell", "am", "force-stop", "--user", "0", "com.google.android.apps.nexuslauncher")
    for _ in range(10):
        if not launcher_anr_visible(cmd("shell", "dumpsys", "window", "windows")):
            return True
        time.sleep(1)
    raise RuntimeError("Pixel Launcher ANR dialog persists after bounded recovery")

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
    with patch(__name__ + ".cmd", side_effect=["", "confirmed"]) as command:
        prepare_emulator()
        assert command.call_count == 2
        command.assert_any_call("shell", "settings", "put", "secure", "immersive_mode_confirmations", "confirmed")
    with patch(__name__ + ".cmd", side_effect=["", "null"]):
        try:
            prepare_emulator()
        except RuntimeError:
            pass
        else:
            raise AssertionError("Unconfirmed setting must fail")
    visible = "  Window #5 Window{abc u0 ImmersiveModeConfirmation}:\n    mHasSurface=true\n    isVisible=true\n  Window #6 Window{def u0 Other}:\n    isVisible=false"
    assert immersive_visible(visible)
    assert not immersive_visible(visible.replace("mHasSurface=true", "mHasSurface=false"))
    assert not immersive_visible("  Window #0 Window{abc u0 Game}:\n    mHasSurface=true\n    isVisible=true")
    with patch(__name__ + ".cmd", side_effect=[visible, ""]) as command, patch(__name__ + ".capture", return_value=(2340, 1080)), patch.object(time, "sleep"):
        assert dismiss_immersive()
        command.assert_any_call("shell", "input", "tap", "1697", "522")
    with patch(__name__ + ".cmd", return_value="  Window #0 Window{abc u0 Game}:") as command:
        assert not dismiss_immersive()
        assert command.call_count == 1
    messaging = "com.google.android.apps.messaging"
    with patch(__name__ + ".cmd", side_effect=["package:" + messaging, "", "", "package:" + messaging]) as command:
        isolate_emulator_messaging()
        command.assert_any_call("shell", "am", "force-stop", "--user", "0", messaging)
        command.assert_any_call("shell", "pm", "disable-user", "--user", "0", messaging)
    with patch(__name__ + ".cmd", return_value="package:android") as command:
        isolate_emulator_messaging()
        assert command.call_count == 1
    with patch(__name__ + ".cmd", side_effect=["package:" + messaging, "", "", "package:android"]):
        try:
            isolate_emulator_messaging()
        except RuntimeError:
            pass
        else:
            raise AssertionError("Unverified isolation must fail")
    transient = subprocess.CalledProcessError(255, ["adb", "logcat"])
    with patch(__name__ + ".cmd", side_effect=[transient, "AHZA_FIELD_READY"]) as command, patch.object(time, "sleep"):
        assert logs() == "AHZA_FIELD_READY"
        assert command.call_count == 2
    with patch(__name__ + ".cmd", side_effect=transient) as command, patch.object(time, "sleep"):
        try:
            logs()
        except subprocess.CalledProcessError:
            assert command.call_count == 3
        else:
            raise AssertionError("Persistent logcat failure must fail")
    anr = "  Window #6 Window{abc u0 Application Not Responding: com.google.android.apps.nexuslauncher}:\n    mHasSurface=true\n    isVisible=true"
    assert launcher_anr_visible(anr)
    assert not launcher_anr_visible(anr.replace("isVisible=true", "isVisible=false"))
    assert not launcher_anr_visible(anr.replace("com.google.android.apps.nexuslauncher", pkg))
    with patch(__name__ + ".cmd", side_effect=[anr, "", ""]) as command, patch(__name__ + ".capture", return_value=(2340, 1080)):
        assert recover_launcher_anr()
        command.assert_any_call("shell", "am", "force-stop", "--user", "0", "com.google.android.apps.nexuslauncher")
    with patch(__name__ + ".cmd", return_value="") as command:
        assert not recover_launcher_anr()
        assert command.call_count == 1
    with patch(__name__ + ".cmd", return_value=anr), patch(__name__ + ".capture"), patch.object(time, "sleep"):
        try:
            recover_launcher_anr()
        except RuntimeError:
            pass
        else:
            raise AssertionError("Persistent unrelated ANR must fail")
    assert latest_shop_balance("AHZA_FIELD_SHOP_BALANCE 12\nAHZA_FIELD_SHOP_BALANCE 14") == 14
    try:
        latest_shop_balance("no shop")
    except RuntimeError:
        pass
    else:
        raise AssertionError("Missing shop balance must fail")
    rows = canyon_motion_rows("AHZA_FIELD_CANYON_MOTION 4 100000 0 12000 300 -1000 7 9 0 0\nAHZA_FIELD_CANYON_MOTION 5 101000 1 -40000 -3100 510 -1 -1 1 1", 3)
    assert len(rows) == 2 and rows[0][6:8] == (7, 9) and rows[1][2] == 1
    assert len(canyon_motion_rows("AHZA_FIELD_CANYON_MOTION 4 100000 0 12000 300 -1000 7 9 0 0", 4)) == 0
    print("P0 command/launch/immersive/isolation/logcat/launcher ANR/shop/canyon preflight PASS", flush=True)

def logs():
    # Runtime markers are in main; crash buffer preserves fatal diagnostics.
    # Retry only the idempotent read, never a touch or application transition.
    for attempt in range(3):
        try:
            return cmd("logcat", "-b", "main", "-b", "crash", "-d", "-v", "threadtime", timeout=15)
        except (subprocess.CalledProcessError, subprocess.TimeoutExpired) as exc:
            if attempt == 2:
                raise
            print("Transient ADB log read:", exc, flush=True)
            time.sleep(1)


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
        bad = next((line for line in data.splitlines() if re.search(r"AHZA_FIELD_START_FAILED|Could not produce class with ID 331|Invalid sorting group ID", line) or ("Unity" in line and re.search(r"NullReferenceException|MissingMethodException|InvalidOperationException|IndexOutOfRangeException", line))), None)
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

def latest_shop_balance(data):
    values = re.findall(r"AHZA_FIELD_SHOP_BALANCE (\d+)\b", data)
    if not values:
        raise RuntimeError("Missing actual shop balance")
    return int(values[-1])

def drive_to_place(place, stage):
    # Use a genuine held accelerator gesture, never a debug scene jump.
    w, h = capture("approach-" + place)
    scale = min(w / 16, h / 9)
    gx, gy = round(w / 2 + 6.56 * scale), round(h / 2 + 3.13 * scale)
    previous = logs()
    marker = "AHZA_FIELD_PLACE_NEARBY " + place
    baseline = previous.count(marker)
    deadline = time.monotonic() + 90
    for _ in range(40):
        if time.monotonic() >= deadline:
            break
        cmd("shell", "input", "swipe", str(gx), str(gy), str(gx), str(gy), "850")
        data = logs()
        if data.count(marker) > baseline:
            steps.append(marker)
            print("PASS", marker, flush=True)
            # Verify both real invitation choices; manual entry remains available
            # after declining the first wash. No synthetic state injection.
            if data.count("AHZA_FIELD_INVITE " + place) <= previous.count("AHZA_FIELD_INVITE " + place):
                raise RuntimeError("Missing automatic roadside invitation: " + place)
            capture("invite-" + place)
            if place == "wash":
                nx, ny = round(w / 2 - .14 * scale), round(h / 2 - .46 * scale)
                sx, sy = round(w / 2 - 4.75 * scale), round(h / 2 - 3.56 * scale)
                cmd("shell", "input", "tap", str(nx), str(ny))
                cmd("shell", "input", "tap", str(sx), str(sy))
                wait_for("AHZA_FIELD_INVITE_CHOICE " + place + " no", data, 8)
            else:
                sx, sy = round(w / 2 + 2 * scale), round(h / 2 - .46 * scale)
                cmd("shell", "input", "tap", str(sx), str(sy))
                wait_for("AHZA_FIELD_INVITE_CHOICE " + place + " yes", data, 8)
            wait_for("AHZA_FIELD_PLACE_ENTER " + place, data, 45)
            wait_for("AHZA_FIELD_STAGE " + stage, data, 45)
            if place != "boutique":
                wait_for("AHZA_FIELD_INTERIOR " + place, data, 15)
            wait_for("AHZA_FIELD_BEACON " + place, timeout=10)
            capture("arrive-" + place)
            if stage == "Shop":
                wait_for("AHZA_FIELD_SHOP_BALANCE ", data, 15)
                return latest_shop_balance(logs())
            return None
    raise RuntimeError("Roadside destination not reached through accelerator input: " + place)

def canyon_sample(after=-1):
    deadline = time.monotonic() + 10
    while time.monotonic() < deadline:
        rows = re.findall(r"AHZA_FIELD_CANYON_STATE (\d+) (-?\d+) (-?\d+) (\d+) (\d+) (\d+)\b", logs())
        if rows:
            sample = tuple(map(int, rows[-1]))
            if sample[0] > after:
                return sample
        time.sleep(.2)
    raise RuntimeError("Missing fresh mountain runtime telemetry")

def canyon_motion_rows(data, after):
    # sequence, route_mm, phase(0/1/2), pitch_mdeg, body_mm, fall_ms,
    # rear/front rendered tire error_mm (-1 not on ramp), rear/front airborne.
    rows = re.findall(r"AHZA_FIELD_CANYON_MOTION ((?:-?\d+ ){9}-?\d+)\b", data)
    return [row for row in (tuple(map(int, x.split())) for x in rows) if row[0] > after]

@contextmanager
def canyon_record(name):
    # Record the actual Android surface during real touch input, never an editor preview.
    # API35's encoder uses a bounded lower-resolution landscape recording.
    remote = "/sdcard/ahza-" + name + ".mp4"
    cmd("shell", "rm", "-f", remote)
    recorder = subprocess.Popen(["adb", "shell", "screenrecord", "--size", "1280x592", "--bit-rate", "4000000", "--time-limit", "60", remote], stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
    try:
        yield
    finally:
        if recorder.poll() is None:
            try:
                ids = cmd("shell", "pidof", "screenrecord").split()
                if len(ids) == 1 and ids[0].isdigit():
                    cmd("shell", "kill", "-2", ids[0])
            except subprocess.CalledProcessError:
                pass
        try:
            output, _ = recorder.communicate(timeout=15)
        except subprocess.TimeoutExpired:
            recorder.terminate()
            output, _ = recorder.communicate(timeout=5)
        (out / (name + "-recorder.txt")).write_bytes(output)
        video = out / (name + ".mp4")
        cmd("pull", remote, str(video))
        cmd("shell", "rm", "-f", remote)
        with video.open("rb") as stream:
            if stream.read(12)[4:8] != b"ftyp":
                raise RuntimeError("Missing playable Android motion recording: " + name)
        if video.stat().st_size < 10000:
            raise RuntimeError("Android motion recording is empty: " + name)

def qualify_canyon():
    # Use the existing world card and held touch controls exclusively.
    transition(0, 3.55, "AHZA_FIELD_STAGE WorldSelect", "09-mountain-map")
    transition(5.325, .88, "AHZA_FIELD_STAGE Ride", "09a-mountain-ride")
    w, h = capture("09b-mountain-start")
    scale = min(w / 16, h / 9)
    gx, gy = round(w / 2 + 6.56 * scale), round(h / 2 + 3.13 * scale)
    bx, by = round(w / 2 + 4.12 * scale), round(h / 2 + 3.13 * scale)
    def pedal(gas, duration):
        x, y = (gx, gy) if gas else (bx, by)
        cmd("shell", "input", "swipe", str(x), str(y), str(x), str(y), str(duration))
    sample = canyon_sample()
    initial_retry, initial_clear = sample[4:6]
    previous = logs()
    deadline = time.monotonic() + 150
    # Approach at normal speed, then use short gas/brake pulses to reach the lip slowly.
    # A fresh actual player sample is required between decisions. No state injection.
    while sample[1] < 74000 and time.monotonic() < deadline:
        pedal(True, 850)
        sample = canyon_sample(sample[0])
    while sample[1] < 92000 and time.monotonic() < deadline:
        seq, distance, speed, coins, retries, clears = sample
        if speed > 4000:
            pedal(False, 250)
        elif speed < 2000:
            pedal(True, 180)
        else:
            time.sleep(.3)
        sample = canyon_sample(seq)
    start_motion = sample[0]
    with canyon_record("09c-canyon-falling-motion"):
        while time.monotonic() < deadline:
            seq, distance, speed, coins, retries, clears = sample
            if clears != initial_clear:
                raise RuntimeError("Slow canyon attempt unexpectedly cleared before retry")
            if retries > initial_retry:
                break
            if speed > 4000:
                pedal(False, 250)
            elif speed < 2000:
                pedal(True, 180)
            else:
                time.sleep(.3)
            sample = canyon_sample(seq)
        else:
            raise RuntimeError("Canyon retry not reached using real pedals")
    motion = canyon_motion_rows(logs(), start_motion)
    falling = [row for row in motion if row[2] == 1]
    errors = [err for row in motion for err in row[6:8] if err >= 0]
    if len(falling) < 2 or max(row[5] for row in falling) < 450 or min(row[3] for row in falling) > -30000:
        raise RuntimeError("Actual Android falling motion was not observed")
    if not errors or max(errors) > 35:
        raise RuntimeError("Actual rendered Android tire registration outside 35 mm: " + str(errors))
    state["canyon_motion"] = {"fall_samples": falling, "ramp_samples": motion, "max_ramp_error_mm": max(errors)}
    print("PASS Android falling and measured ramp contact", flush=True)
    wait_for("AHZA_FIELD_CANYON_RETRY ", previous, 10)
    retry = re.findall(r"AHZA_FIELD_CANYON_RETRY (\d+) (\d+) (\d+) (\d+)\b", logs())
    if not retry:
        raise RuntimeError("Missing actual checkpoint and coin evidence")
    retry_count, checkpoint, before, after = map(int, retry[-1])
    if retry_count != initial_retry + 1 or abs(checkpoint - 88000) > 100 or before != after:
        raise RuntimeError("Incorrect retry checkpoint or lost coins")
    capture("09c-canyon-retry")
    previous = logs()
    deadline = time.monotonic() + 90
    while time.monotonic() < deadline:
        seq, distance, speed, coins, retries, clears = sample
        if retries != initial_retry + 1:
            raise RuntimeError("Full accelerator retry fell again")
        if clears > initial_clear:
            break
        pedal(True, 850)
        sample = canyon_sample(seq)
    else:
        raise RuntimeError("Canyon clear not reached using held GAS")
    wait_for("AHZA_FIELD_CANYON_LAUNCH", previous, 10)
    wait_for("AHZA_FIELD_CANYON_CLEAR ", previous, 10)
    clear = re.findall(r"AHZA_FIELD_CANYON_CLEAR (\d+) (\d+) (\d+)\b", logs())
    if not clear:
        raise RuntimeError("Missing actual canyon reward evidence")
    balance, bonus, landing = map(int, clear[-1])
    if bonus != 5 or landing < 107100 or balance < after + 5:
        raise RuntimeError("Incorrect landing or five-coin reward")
    capture("09d-canyon-cleared")
    state["canyon"] = {"retry_checkpoint_mm": checkpoint, "retry_coins_preserved": after, "reward": bonus, "landing_mm": landing, "balance": balance}

def qualify_canyon_climbing():
    # Start at the normal map checkpoint with the existing selected vehicle. Control
    # speed with real touch pulses, then hold GAS after the front wheel catches.
    w, h = capture("11a-canyon-climb-start")
    scale = min(w / 16, h / 9)
    gx, gy = round(w / 2 + 6.56 * scale), round(h / 2 + 3.13 * scale)
    bx, by = round(w / 2 + 4.12 * scale), round(h / 2 + 3.13 * scale)
    def pedal(gas, duration):
        x, y = (gx, gy) if gas else (bx, by)
        cmd("shell", "input", "swipe", str(x), str(y), str(x), str(y), str(duration))
    for attempt, target in enumerate((7900, 8500, 7300, 9100)):
        if attempt:
            transition(0, 3.55, "AHZA_FIELD_STAGE WorldSelect", "11-climb-map-" + str(attempt))
            transition(6.10, -3.65, "AHZA_FIELD_MAP_CANYON", "11-climb-checkpoint-" + str(attempt))
        sample = canyon_sample()
        baseline, initial_retry, initial_clear = sample[0], sample[4], sample[5]
        deadline = time.monotonic() + 35
        before = logs()
        with canyon_record("11-climb-attempt-" + str(attempt)):
            while time.monotonic() < deadline:
                seq, distance, speed, coins, retries, clears = sample
                if retries > initial_retry or clears > initial_clear:
                    break
                current = logs()
                if current.count("AHZA_FIELD_CANYON_CLIMB") > before.count("AHZA_FIELD_CANYON_CLIMB"):
                    pedal(True, 500)
                elif current.count("AHZA_FIELD_CANYON_LAUNCH") > before.count("AHZA_FIELD_CANYON_LAUNCH"):
                    time.sleep(.12)
                elif speed < target - 350:
                    pedal(True, 120)
                elif speed > target + 650:
                    pedal(False, 100)
                else:
                    time.sleep(.12)
                sample = canyon_sample(seq)
        rows = canyon_motion_rows(logs(), baseline)
        climbing = [row for row in rows if row[2] == 2 and row[8] == 1 and row[9] == 0]
        if climbing and sample[5] > initial_clear and sample[4] == initial_retry:
            state["canyon_motion"]["climb_samples"] = climbing
            state["canyon_motion"]["climb_attempt"] = attempt
            capture("11-canyon-climb-cleared")
            print("PASS Android climbing with front contact and both axles landed", flush=True)
            return
    raise RuntimeError("No actual Android right-lip climb completed in four bounded touch attempts")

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
    if not expected_commit or report["commit"] != expected_commit or report["sha256"] != digest:
        raise RuntimeError("Exact-source APK identity mismatch")
    state["apk_sha256"] = digest
    abi = cmd("shell", "getprop", "ro.product.cpu.abilist")
    state["emulator_abi"] = abi
    print("ABI:", abi, flush=True)
    if "arm64-v8a" not in abi:
        raise RuntimeError("Emulator image lacks ARM64 support")
    isolate_emulator_messaging()
    install = cmd("install", "-r", str(apk))
    print("Install:", install, flush=True)
    if "Success" not in install:
        raise RuntimeError("APK install failed")
    cmd("shell", "pm", "clear", pkg)
    cmd("shell", "input", "keyevent", "82")
    prepare_emulator()
    recover_launcher_anr()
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
    # The OS may briefly show a fullscreen confirmation even after the setting update.
    # Wait for Unity with the actual overlay dismissed, never count the prompt as a game tap.
    for _ in range(3):
        if not dismiss_immersive():
            time.sleep(2)
        else:
            time.sleep(2)
    if immersive_visible(cmd("shell", "dumpsys", "window", "windows")):
        raise RuntimeError("Android immersive confirmation still intercepts game focus")
    # Handle a launcher ANR that appeared during the first activity transition.
    # Do not count this as readiness; require actual game marker and all touch steps.
    if recover_launcher_anr():
        state["launcher_anr_recovered"] = True
        # Bring the existing activity to foreground, without clearing game state.
        cmd("shell", "am", "start", "-W", "-n", component, timeout=90)
    capture("00-after-system-preparation")
    wait_for("AHZA_FIELD_READY " + expected_version, timeout=150)
    time.sleep(2)
    capture("01-select-city")
    # Registration moved after the physical feedback. Use the actual camera-relative
    # driver center, then inject a normal Android touch (not a gameplay/debug command).
    wait_for("AHZA_FIELD_DRIVER_TARGET ", timeout=15)
    targets = re.findall(r"AHZA_FIELD_DRIVER_TARGET (-?\d+) (-?\d+)\b", logs())
    if not targets:
        raise RuntimeError("Missing registered driver touch target")
    tx, ty = (int(v) / 1000 for v in targets[-1])
    if not (-1.0 < tx < 1.0 and .8 < ty < 2.5):
        raise RuntimeError("City driver target outside the visible cabin")
    transition(tx, ty, "AHZA_FIELD_DRIVER_TOUCH", "01a-driver-reaction")
    for vehicle in ("rally", "speed", "pickup", "police", "ambulance", "fire", "garbage", "monster", "sports", "city", "rally"):
        transition(6.1, .3, "AHZA_FIELD_VEHICLE " + vehicle, "fleet-" + vehicle + "-" + str(len(steps)))
    transition(7.05, 3.56, "AHZA_FIELD_STAGE Garage", "03-garage")
    transition(4.95, -1.98, "AHZA_FIELD_STAGE Wardrobe", "03a-wardrobe")
    transition(-4.05, 3.82, "AHZA_FIELD_CHARACTER 1", "03b-musang")
    transition(-5.65, 3.82, "AHZA_FIELD_CHARACTER 0", "03c-kitten")
    transition(-3.8, -.35, "AHZA_FIELD_CHARACTER_TOUCH", "03c-kitten-reaction")
    transition(6.52, 3.56, "AHZA_FIELD_STAGE Garage", "03d-garage")
    transition(6.52, 3.56, "AHZA_FIELD_STAGE WorldSelect", "04-destination")
    transition(-1.775, .88, "AHZA_FIELD_STAGE Ride", "05-city-ride")
    drive_to_place("wash", "Wash")
    # Capture the actual whole machine cycle and real repeat touch, using the existing bounded recorder.
    with canyon_record("05a-auto-wash-motion"):
        previous = logs()
        tap(5.52, -3.46)
        wait_for("AHZA_FIELD_AUTOWASH_START ", previous, 15)
        wait_for("AHZA_FIELD_AUTOWASH_PHASE 1", previous, 15)
        time.sleep(1.6)
        capture("05a-auto-soap")
        wait_for("AHZA_FIELD_AUTOWASH_PHASE 3", previous, 20)
        time.sleep(1.4)
        capture("05a-auto-rinse")
        wait_for("AHZA_FIELD_AUTOWASH_PHASE 5", previous, 20)
        wait_for("AHZA_FIELD_AUTOWASH_CHIME 1 26460 22050", previous, 15)
        time.sleep(.45)
        capture("05a-auto-shine")
        wait_for("AHZA_FIELD_AUTOWASH_DONE 0 0 ", previous, 15)
        current = logs()
        start = re.findall(r"AHZA_FIELD_AUTOWASH_START (\d+)\b", current)
        done = re.findall(r"AHZA_FIELD_AUTOWASH_DONE (\d+) (\d+) (\d+) (\d+) (\d+)\b", current)
        if not start or not done or done[-1][0:2] != ("0","0") or done[-1][3] != start[-1] or done[-1][4] != "0":
            raise RuntimeError("Automatic wash must cover both masks without residue or charging coins")
        capture("05a-auto-finished")
        first_done = done[-1]
        previous = logs()
        tap(2.32, -3.46)
        wait_for("AHZA_FIELD_AUTOWASH_START ", previous, 15)
        wait_for("AHZA_FIELD_AUTOWASH_CHIME 1 26460 22050", previous, 30)
        wait_for("AHZA_FIELD_AUTOWASH_DONE 0 0 ", previous, 20)
        repeated = re.findall(r"AHZA_FIELD_AUTOWASH_DONE (\d+) (\d+) (\d+) (\d+) (\d+)\b", logs())[-1]
        if repeated[0:2] != ("0","0") or int(repeated[2]) != int(first_done[2]) + 1 or repeated[3:] != first_done[3:]:
            raise RuntimeError("Free actual-touch repeat must complete once with no residue or coin change")
        capture("05a-auto-repeat-finished")
    transition(5.52, -3.46, "AHZA_FIELD_STAGE Ride", "05a-resume-from-wash")
    balance = drive_to_place("boutique", "Shop")
    if balance < 4:
        raise RuntimeError("Insufficient starter coins at first boutique")
    bought = "AHZA_FIELD_LOOK 0 1 " + str(balance - 4)
    transition(3.45, -1.32, bought, "05c-purchase-floral-look")
    transition(3.45, -1.32, bought, "05d-reselect-without-charge")
    transition(6.52, 3.56, "AHZA_FIELD_STAGE Ride", "05e-resume-with-look")
    previous = logs()
    w, h = capture("05f-before-reverse")
    scale = min(w / 16, h / 9)
    bx, by = round(w / 2 + 4.12 * scale), round(h / 2 + 3.13 * scale)
    cmd("shell", "input", "swipe", str(bx), str(by), str(bx), str(by), "1600")
    wait_for("AHZA_FIELD_REVERSE", previous, 20)
    capture("05g-reversed")
    drive_to_place("workshop", "Garage")
    transition(-1.32, -2.89, "AHZA_FIELD_WORKSHOP_PAINT 3", "05h-workshop-paint")
    tap(-1.65, -1.98)
    transition(-3.48, -3.37, "AHZA_FIELD_WORKSHOP_WHEEL 2", "05i-workshop-wheel")
    transition(6.52, 3.56, "AHZA_FIELD_STAGE Ride", "05j-resume-from-workshop")
    drive_to_place("dealer", "Select")
    transition(6.1, .3, "AHZA_FIELD_VEHICLE speed", "05k-dealer-select-car")
    transition(6.52, 3.56, "AHZA_FIELD_STAGE Ride", "05l-resume-from-dealer")
    # Return to the rally used for the boutique and verify the acquired outfit is retained.
    transition(-7.05, 3.56, "AHZA_FIELD_STAGE Select", "06-return-select")
    transition(-6.1, .3, "AHZA_FIELD_VEHICLE rally", "06-return-rally")
    transition(7.05, 3.56, "AHZA_FIELD_STAGE Garage", "06a-return-garage")
    previous = logs()
    transition(4.95, -1.98, "AHZA_FIELD_STAGE Wardrobe", "06b-owned-look")
    wait_for("AHZA_FIELD_WARDROBE_BALANCE ", previous, 15)
    wardrobe_balances = re.findall(r"AHZA_FIELD_WARDROBE_BALANCE (\d+)\b", logs())
    current_balance = int(wardrobe_balances[-1])
    if current_balance < balance - 4:
        raise RuntimeError("Unexpected loss of earned coins during roadside visits")
    transition(3.45, -1.32, "AHZA_FIELD_LOOK 0 1 " + str(current_balance), "06c-equip-owned-look-in-garage")
    transition(6.52, 3.56, "AHZA_FIELD_STAGE Garage", "06d-exit-wardrobe")
    for vehicle in ("speed", "pickup", "police", "ambulance", "fire"):
        transition(6.1, .3, "AHZA_FIELD_VEHICLE " + vehicle, "07-role-" + vehicle)
    transition(6.52, 3.56, "AHZA_FIELD_STAGE WorldSelect", "07a-garden-destination")
    transition(-5.325, .88, "AHZA_FIELD_STAGE Ride", "07b-garden-ride")
    previous = logs()
    tap(2.605, -.60)
    wait_for("AHZA_FIELD_TREE_WATER_START", previous, 20)
    wait_for("AHZA_FIELD_TREE_WATERED 1", previous, 20)
    capture("07c-garden-watered")
    # The fire rescue must be reached using the actual pedals, not an editor/debug jump.
    # Short forward/brake pulses avoid passing the small roadside encounter at full speed.
    previous = logs()
    w, h = capture("08-fire-approach")
    scale = min(w / 16, h / 9)
    gx, gy = round(w / 2 + 6.56 * scale), round(h / 2 + 3.13 * scale)
    bx, by = round(w / 2 + 4.12 * scale), round(h / 2 + 3.13 * scale)
    marker = "AHZA_FIELD_FIRE_READY"
    baseline = previous.count(marker)
    for _ in range(8):
        cmd("shell", "input", "swipe", str(gx), str(gy), str(gx), str(gy), "600")
        cmd("shell", "input", "swipe", str(bx), str(by), str(bx), str(by), "700")
        data = logs()
        if data.count(marker) > baseline:
            steps.append(marker)
            print("PASS", marker, flush=True)
            break
    else:
        raise RuntimeError("Roadside fire not reached and stopped using actual pedal input")
    capture("08a-fire-before")
    previous = logs()
    tap(0, 2.38)  # Existing visible 'Sentuh api' action, no debug command.
    wait_for("AHZA_FIELD_FIRE_WATER_START", previous, 20)
    wait_for("AHZA_FIELD_FIRE_EXTINGUISHED", previous, 20)
    capture("08b-fire-extinguished")
    qualify_canyon()
    # Verify the new visible one-tap shortcuts after retaining the entire normal driving route.
    for i, (place, stage) in enumerate([("wash","Wash"),("boutique","Shop"),("workshop","Garage"),("dealer","Select")]):
        transition(0, 3.55, "AHZA_FIELD_STAGE WorldSelect", "10-map-" + place)
        previous = logs()
        tap((i-2)*3.05, -3.65)
        wait_for("AHZA_FIELD_MAP_ACTIVITY " + place, previous, 20)
        wait_for("AHZA_FIELD_STAGE " + stage, previous, 20)
        if place != "boutique":
            wait_for("AHZA_FIELD_INTERIOR " + place, previous, 20)
        capture("10-direct-" + place)
        if place == "boutique":
            # After all earlier balance/canyon assertions, inspect the real glasses outfit.
            style_balance = latest_shop_balance(logs())
            if style_balance < 6:
                raise RuntimeError("Insufficient earned coins for actual glasses outfit evidence")
            layouts = re.findall(r"AHZA_FIELD_SHOP_LAYOUT (\d+) (\d+)\b", logs())
            if not layouts or layouts[-1][0] != "0" or layouts[-1][1] not in ("3", "4"):
                raise RuntimeError("Missing actual kitten shop layout evidence")
            style_x = .62 + 2 * 1.89 if layouts[-1][1] == "4" else .80 + 2 * 2.65
            transition(style_x, -1.32, "AHZA_FIELD_LOOK 0 2 " + str(style_balance - 6), "10-style-purchase")
        transition(6.52, 3.56, "AHZA_FIELD_STAGE Ride", "10-resume-" + place)
        if place == "boutique":
            capture("10-android-actual-glasses-ride")
    transition(0, 3.55, "AHZA_FIELD_STAGE WorldSelect", "11-map-canyon")
    transition(6.10, -3.65, "AHZA_FIELD_MAP_CANYON", "11-direct-canyon")
    if abs(canyon_sample()[1]-88000)>100:
        raise RuntimeError("Direct canyon must start at the actual retry checkpoint")
    qualify_canyon_climbing()
    transition(0, 3.55, "AHZA_FIELD_STAGE WorldSelect", "12-fashion-map")
    transition(-3.05, -3.65, "AHZA_FIELD_STAGE Shop", "12-fashion-shop")
    balance = latest_shop_balance(logs())
    if balance < 11:
        raise RuntimeError("Insufficient earned coins for expanded outfit collection")
    transition(-5.65, 3.82, "AHZA_FIELD_CHARACTER 0", "12-fashion-kitten")
    transition(3.42, -2.43, "AHZA_FIELD_LOOK_PAGE 1", "12-fashion-new-page")
    transition(0.62, -1.32, "AHZA_FIELD_LOOK 0 4 " + str(balance-4), "12-fashion-mint")
    transition(0.62, -1.32, "AHZA_FIELD_LOOK 0 4 " + str(balance-4), "12-fashion-free-reequip")
    transition(-4.05, 3.82, "AHZA_FIELD_CHARACTER 1", "12-fashion-musang")
    transition(2.51, -1.32, "AHZA_FIELD_LOOK 1 5 " + str(balance-9), "12-fashion-aqua")
    transition(3.42, -2.43, "AHZA_FIELD_LOOK_PAGE 2", "12-fashion-page3")
    transition(6.29, -1.32, "AHZA_FIELD_LOOK 1 11 " + str(balance-11), "12-fashion-last-outfit")
    transition(6.29, -1.32, "AHZA_FIELD_LOOK 1 11 " + str(balance-11), "12-fashion-last-free-reequip")
    transition(6.52, 3.56, "AHZA_FIELD_STAGE Ride", "12-fashion-ride")
    # Verify actual disk persistence across a fresh Android process without clearing app data.
    # Home triggers the production pause/focus flush; then -S terminates and relaunches.
    cmd("shell", "input", "keyevent", "3")
    time.sleep(3)
    previous = logs()
    restart = launch_activity(component)
    (out / "fashion-restart.txt").write_text(restart)
    if "Error:" in restart or "Status: ok" not in restart:
        raise RuntimeError("Fashion persistence relaunch failed")
    wait_for("AHZA_FIELD_READY " + expected_version, previous, 150)
    time.sleep(2)
    capture("13-fashion-relaunch")
    transition(7.05, 3.56, "AHZA_FIELD_STAGE Garage", "13-fashion-garage")
    transition(4.95, -1.98, "AHZA_FIELD_STAGE Wardrobe", "13-fashion-wardrobe")
    restored_balances = re.findall(r"AHZA_FIELD_WARDROBE_BALANCE (\d+)\b", logs())
    if not restored_balances or int(restored_balances[-1]) != balance-11:
        raise RuntimeError("Fashion balance was not restored after process restart")
    transition(-5.65, 3.82, "AHZA_FIELD_CHARACTER 0", "13-fashion-kitten")
    transition(3.42, -2.43, "AHZA_FIELD_LOOK_PAGE 1", "13-fashion-new-page")
    transition(0.62, -1.32, "AHZA_FIELD_LOOK 0 4 " + str(balance-11), "13-fashion-owned-mint")
    transition(-4.05, 3.82, "AHZA_FIELD_CHARACTER 1", "13-fashion-musang")
    transition(2.51, -1.32, "AHZA_FIELD_LOOK 1 5 " + str(balance-11), "13-fashion-owned-aqua")
    transition(3.42, -2.43, "AHZA_FIELD_LOOK_PAGE 2", "13-fashion-page3")
    transition(6.29, -1.32, "AHZA_FIELD_LOOK 1 11 " + str(balance-11), "13-fashion-owned-last")
    state["fashion"] = {"starting_balance": balance, "ending_balance": balance-11, "kitten": 4, "musang": [5,11], "restart_persistence": "PASS"}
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
