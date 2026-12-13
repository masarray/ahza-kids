---
name: android-field-recovery
description: Diagnose Android FIELD startup, CI failures and physical feedback without redundant Unity rebuilds. Use when an APK is unplayable, runtime smoke fails, or Android delivery qualification is red.
---

# Android FIELD recovery

1. Refresh live main, integration HEAD, AGENTS.md, exact workflow jobs and failing logs. Classify the earliest actual failure: test harness, emulator/ABI, package/launch, Unity initialization, navigation, or physical acceptance. Do not infer application defects from a harness crash.
2. Preserve artwork, sound masters, working gameplay and prior regression gates. Change only the causal layer. If application bytes need no change, reuse the exact signed APK and verify its commit and SHA-256; do not rebuild Unity.
3. Before launching expensive CI, exercise changed Python wrappers and keyword arguments through a mocked subprocess using the production function; py_compile alone does not detect runtime argument errors. Keep preflight in the workflow before downloading/booting an emulator.
4. Require explicit activity resolution and launch, real Android touch transitions, readiness markers, screenshots and full failure logcat/process/activity/exit diagnostics. Never replace actual runtime evidence with EditMode results or mark skipped checks as PASS.
5. Publish distributable candidate only after actual runtime success; retain failure evidence separately. Keep draft and main unchanged until physical acceptance. Refresh exact HEAD and workflow state before reporting; distinguish queued, running, failed, passed, and user-tested.

Regression incident: run 49046321812 failed before launching the app because cmd() did not forward timeout=90; require production launch-wrapper preflight.

When actual Android startup times out, download and inspect the captured screenshots and WindowManager dump, not just filtered logs. Run 49046884173 proved a visible ImmersiveModeConfirmation system overlay intercepted focus. Prepare disposable emulator settings before launch, verify them, handle only confirmed system overlays, and keep all real application readiness/touch gates. Never treat system dismissal as gameplay success.

Premium V2 incident 49059657912: inspect exact failure artifact 16653239076; Google Messages ANR intercepted input, not proven game fault. Isolate only that unrelated package on disposable AVD before launch and verify disabled state. Retry read-only ADB logcat transient failures at most twice; never blindly repeat taps or waive markers. Retain verified build bytes separately from runtime-qualified delivery so a later harness correction can reuse exact APK.
