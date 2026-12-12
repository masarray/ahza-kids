"""Verify the exact-source FIELD APK structure, signature and launch manifest."""
import hashlib
import os
from pathlib import Path
import subprocess
import zipfile
import json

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
expected_version=os.environ.get("FIELD_EXPECTED_VERSION")
expected_code=os.environ.get("FIELD_EXPECTED_CODE")
if expected_version:
    assert f"versionName='{expected_version}'" in badging, "Incorrect FIELD versionName"
if expected_code:
    assert f"versionCode='{expected_code}'" in badging, "Incorrect FIELD versionCode"
(apk.parent/"FIELD-badging.txt").write_text(badging)
assert "sdkVersion:'25'" in badging, "Unexpected minSdk; expected API 25 (Unity 6.3 floor)"
assert "targetSdkVersion:'35'" in badging, "Unexpected target SDK"
assert "android.permission.RECORD_AUDIO" not in badging, "Unneeded microphone permission"
assert "android.permission.CAMERA" not in badging, "Unneeded camera permission"
report={"commit":os.environ["GITHUB_SHA"],"apk":apk.name,"bytes":apk.stat().st_size,"sha256":hashlib.sha256(apk.read_bytes()).hexdigest(),"package":"com.masarray.ahzakids","version_name":expected_version,"version_code":expected_code,"abi":"arm64-v8a","min_sdk":25,"target_sdk":35,"signed":True,"launch_manifest_verified":True}
(apk.parent/"FIELD-evidence.json").write_text(json.dumps(report,indent=2)+"\n")
print(json.dumps(report,indent=2))
