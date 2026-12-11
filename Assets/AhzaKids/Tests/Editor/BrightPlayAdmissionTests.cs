using NUnit.Framework;
using AhzaKids.Editor;
using UnityEngine;
public sealed partial class BrightPlayAdmissionTests
{
    [Test] public void CommittedPrefabImportsAndRegisters() => BrightPlayAdmission.ValidateCommitted();
    [Test] public void NativePrefabRoundTrip() => BrightPlayAdmission.ValidateNativeGeneration();
    [Test] public void NativeRasterCapture()
    {
        if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null)
            Assert.Fail("No graphics device: native visual parity cannot pass.");
        BrightPlayAdmission.CaptureNative();
    }
}
