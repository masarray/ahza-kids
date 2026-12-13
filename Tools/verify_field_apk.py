"""Verify the exact-source FIELD APK structure, signature and launch manifest."""
import hashlib
import os
from pathlib import Path
import subprocess
import zipfile
import json
from check_packaged_launcher import verify_launcher

apk=Path("build/Android/AhzaKids-FIELD.apk")
assert apk.is_file() and apk.stat().st_size>1000000, "Missing/implausibly small APK"
with zipfile.ZipFile(apk) as z:
    names=set(z.namelist())
    assert z.testzip() is None, "Corrupt APK ZIP"
    for name in ("AndroidManifest.xml","classes.dex","lib/arm64-v8a/libunity.so","lib/arm64-v8a/libil2cpp.so"):
        assert name in names, f"Missing {name}"
    assert any(x.startswith("assets/bin/Data/") for x in names), "Missing Unity player data"
sdk=Path(os.environ.get("ANDROID_HOME") or os.environ["ANDROID_SDK_ROOT"])
tools=sorted((sdk/"build-tools").iterdir(),key=lambda x:tuple(int(v) if v.isdigit() else 0 for v in x.name.split(".")),reverse=True)
bt=next(x for x in tools if (x/"apksigner").exists() and (x/"aapt").exists())
subprocess.run([str(bt/"apksigner"),"verify","--verbose",str(apk)],check=True)
badging=subprocess.check_output([str(bt/"aapt"),"dump","badging",str(apk)],text=True)
assert "package: name='com.masarray.ahzakids'" in badging, "Incorrect package"
assert "launchable-activity:" in badging, "No launcher activity"
import re
icons=re.findall(r"^application-icon-\d+:'([^']+)'",badging,re.M)
assert icons and any(p in names for p in icons), "Missing packaged launcher icon resources"
with zipfile.ZipFile(apk) as z:
    launcher_report=verify_launcher(z,icons)
(apk.parent/"FIELD-launcher-evidence.json").write_text(json.dumps(launcher_report,indent=2)+"\n")
assert "versionName=\'0.16.0\'" in badging, "Incorrect FIELD version"
assert "versionCode=\'41\'" in badging, "Incorrect FIELD code"
(apk.parent/"FIELD-badging.txt").write_text(badging)
assert "sdkVersion:'25'" in badging, "Unexpected minSdk; expected API 25 (Unity 6.3 floor)"
assert "targetSdkVersion:'35'" in badging, "Unexpected target SDK"
assert "android.permission.RECORD_AUDIO" not in badging, "Unneeded microphone permission"
assert "android.permission.CAMERA" not in badging, "Unneeded camera permission"
report={"commit":os.environ["GITHUB_SHA"],"apk":apk.name,"bytes":apk.stat().st_size,"sha256":hashlib.sha256(apk.read_bytes()).hexdigest(),"package":"com.masarray.ahzakids","abi":"arm64-v8a","min_sdk":25,"target_sdk":35,"signed":True,"launch_manifest_verified":True,"launcher_layers_verified":True}
(apk.parent/"FIELD-evidence.json").write_text(json.dumps(report,indent=2)+"\n")
print(json.dumps(report,indent=2))
