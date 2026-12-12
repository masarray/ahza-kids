using AhzaKids;
using NUnit.Framework;
using UnityEngine;
public sealed partial class BrightPlayAdmissionTests
{
    [Test] public void PremiumWashPreservesCustomization()
    {
        WithGarage((root,g)=>{
            g.SelectColor(0);g.SelectTool(1);
            for(int x=200;x<650;x+=15)g.PaintStroke(g.PaintPixelWorld(x,100),g.PaintPixelWorld(x+8,100));
            int painted=g.PaintedPixels;Assert.That(painted,Is.GreaterThan(100));
            g.ReplaceWheels(2);g.SetSticker(1);g.ToggleUpgrade(0);
            g.SetMode(BrightPlayGarage.Department.Wash);
            int dirty=g.DirtPixels;Assert.That(dirty,Is.GreaterThan(1000));Assert.That(g.DirtMaskIntegrity(),Is.True);
            g.SetMode(BrightPlayGarage.Department.Paint);g.SetMode(BrightPlayGarage.Department.Wash);Assert.That(g.DirtPixels,Is.EqualTo(dirty));
            var tray=root.transform.Find("tool_brush").GetComponent<SpriteRenderer>();
            g.PointerDown(tray.bounds.center);Assert.That(g.HeldToolVisible,Is.True);
            var target=g.PaintPixelWorld(400,100);g.PointerMove(target);g.PointerUp(target);
            Assert.That(g.HeldToolVisible,Is.False);
            for(int y=0;y<211;y+=20)for(int x=0;x<866;x+=20)g.WashStroke(g.PaintPixelWorld(x,y),g.PaintPixelWorld(x,y));
            Assert.That(g.DirtPixels,Is.Zero);Assert.That(g.WashComplete,Is.True);Assert.That(g.PaintedPixels,Is.EqualTo(painted));
            Assert.That(g.WheelIndex,Is.EqualTo(2));Assert.That(g.StickerIndex,Is.EqualTo(1));Assert.That(g.RocketAttached,Is.True);
            Assert.That(g.PaintMaskIntegrity()&&g.DirtMaskIntegrity(),Is.True);Assert.That(g.ActiveParticles,Is.LessThanOrEqualTo(12));
            g.ResetGarage();Assert.That(g.Mode,Is.EqualTo(BrightPlayGarage.Department.Paint));Assert.That(g.WashComplete,Is.False);
        });
    }
    [Test] public void PremiumWashRaster() => AhzaKids.Editor.BrightPlayAdmission.CaptureWash();
}
