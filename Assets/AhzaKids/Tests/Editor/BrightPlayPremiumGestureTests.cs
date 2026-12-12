using AhzaKids;
using NUnit.Framework;
using UnityEngine;
public sealed partial class BrightPlayAdmissionTests
{
    [Test] public void PremiumHeldToolSnapAndCancel()
    {
        WithGarage((root,g)=>{
            g.SetMode(BrightPlayGarage.Department.Wheels);
            var tray=root.transform.Find("tool_brush").GetComponent<SpriteRenderer>();
            var rear=root.transform.Find("VehicleRoot/RearWheel/vehicle_wheel-rear").GetComponent<SpriteRenderer>();
            var start=tray.bounds.center;var target=rear.bounds.center;
            g.PointerDown(start);Assert.That(g.HeldToolVisible,Is.True);
            g.PointerMove(target+Vector3.right*.4f);
            Assert.That(g.HeldToolSnapped,Is.True);
            Assert.That(Vector3.Distance(g.HeldToolCenter,target),Is.LessThan(.01f));
            Assert.That(g.WheelIndex,Is.EqualTo(-1));
            g.CancelPointer();Assert.That(g.HeldToolVisible,Is.False);Assert.That(g.WheelIndex,Is.EqualTo(-1));
            g.PointerDown(start);g.PointerMove(target);g.PointerUp(target);
            Assert.That(g.WheelIndex,Is.EqualTo(0));Assert.That(g.HeldToolVisible,Is.False);
            g.PointerDown(start);g.PointerMove(new Vector3(-7,3,0));g.PointerUp(new Vector3(-7,3,0));
            Assert.That(g.WheelIndex,Is.EqualTo(0));Assert.That(g.HeldToolVisible,Is.False);
        });
    }
    [Test] public void PremiumPaintToolFollowsPointer()
    {
        WithGarage((root,g)=>{
            g.SelectColor(0);
            var tray=root.transform.Find("tool_roller").GetComponent<SpriteRenderer>();
            var target=g.PaintPixelWorld(400,100);
            g.PointerDown(tray.bounds.center);Assert.That(g.HeldToolVisible,Is.True);Assert.That(g.SelectedTool,Is.EqualTo(1));
            g.PointerMove(target);
            Assert.That(Vector3.Distance(g.HeldToolCenter,target+new Vector3(.29f,.47f,0)),Is.LessThan(.01f));
            Assert.That(g.PaintedPixels,Is.GreaterThan(100));Assert.That(g.PaintMaskIntegrity(),Is.True);
            g.ResetGarage();Assert.That(g.HeldToolVisible,Is.False);Assert.That(g.PaintedPixels,Is.Zero);
            g.PointerDown(target);g.PointerUp(new Vector3(float.NaN,0,0));Assert.That(g.HeldToolVisible,Is.False);
        });
    }
}
