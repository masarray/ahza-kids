"""Run exact-source native admission on an already activated Unity workstation."""
import argparse
import os
from pathlib import Path
import platform
import shutil
import subprocess
import sys
from check_native_results import verify

ROOT = Path(__file__).resolve().parents[1]
VERSION = (ROOT / "ProjectSettings/ProjectVersion.txt").read_text().split()[1]
OUT = ROOT / "Qualification/out"

def main():
    p = argparse.ArgumentParser()
    p.add_argument("--unity", type=Path)
    args = p.parse_args()
    defaults = {
        "Windows": Path(os.environ.get("ProgramFiles", r"C:\Program Files")) / "Unity/Hub/Editor" / VERSION / "Editor/Unity.exe",
        "Darwin": Path("/Applications/Unity/Hub/Editor") / VERSION / "Unity.app/Contents/MacOS/Unity",
        "Linux": Path.home() / "Unity/Hub/Editor" / VERSION / "Editor/Unity",
    }
    unity = args.unity or defaults[platform.system()]
    if not unity.is_file():
        raise SystemExit("Install and activate Unity " + VERSION + " in Hub, or supply --unity.")
    import PIL  # fail before expensive Unity invocation if Pillow missing
    # Clean only generated qualification outputs; never modify artwork or source prefab.
    for name in ("UnityRest.png", "NativeGenerated.prefab", "MotionPose.png", "MotionGenerated.prefab", "GameplayPose.png", "InteractiveGenerated.prefab", "WashDirty.png", "WashClean.png", "FinishViolet.png", "MeadowRide.png", "MeadowScrolled.png", "FleetWashDirty.png", "FleetWashClean.png", "M9Destinations.png", "M9City.png", "M9Coast.png", "M9Recycling.png", "M91SelectID.png", "M91GarageID.png", "M91MotionPose.png", "M91CoastMotion.png", "M91WashID.png", "M92CleanRide.png", "M92DirtyRide.png", "M92DirtyWash.png", "M92CleanWash.png", "M93Soap.png", "M93Rinse.png", "M93Clean.png", "M94Day.png", "M94Ramp.png", "M94Night.png", "M94Monster.png", "M94Sports.png", "M94Shine.png", "NativeTests.xml", "UnityEditor.log", "report.json"):
        (OUT / name).unlink(missing_ok=True)
    OUT.mkdir(parents=True, exist_ok=True)
    cmd = [str(unity.resolve()), "-batchmode", "-projectPath", str(ROOT),
           "-runTests", "-testPlatform", "EditMode", "-testFilter", "BrightPlayAdmissionTests",
           "-testResults", str(OUT / "NativeTests.xml"), "-logFile", str(OUT / "UnityEditor.log")]
    if platform.system() == "Linux" and not os.environ.get("DISPLAY"):
        xvfb = shutil.which("xvfb-run")
        if not xvfb:
            raise SystemExit("A graphics display or xvfb-run is required.")
        cmd = [xvfb, "-a"] + cmd + ["-force-glcore"]
    subprocess.run(cmd, cwd=ROOT, check=True, timeout=2100)
    verify(OUT)
    if not (OUT / "NativeGenerated.prefab").is_file():
        raise SystemExit("Unity-generated prefab missing")
    subprocess.run([sys.executable, str(ROOT / "Tools/qualify_assets.py"),
                    "--native", str(OUT / "UnityRest.png")], cwd=ROOT, check=True)
    subprocess.run([sys.executable, str(ROOT / "Tools/check_motion_raster.py")], cwd=ROOT, check=True)
    subprocess.run([sys.executable, str(ROOT / "Tools/check_gameplay_raster.py")], cwd=ROOT, check=True)
    subprocess.run([sys.executable, str(ROOT / "Tools/check_wash_raster.py")], cwd=ROOT, check=True)
    subprocess.run([sys.executable, str(ROOT / "Tools/check_finish_raster.py")], cwd=ROOT, check=True)
    subprocess.run([sys.executable, str(ROOT / "Tools/check_fleet_assets.py")], cwd=ROOT, check=True)
    subprocess.run([sys.executable, str(ROOT / "Tools/check_world_assets.py"), "--native"], cwd=ROOT, check=True)
    subprocess.run([sys.executable, str(ROOT / "Tools/check_m9_assets.py"), "--native"], cwd=ROOT, check=True)
    print("Native M4.1–M9 admission PASS")
if __name__ == "__main__":
    main()
