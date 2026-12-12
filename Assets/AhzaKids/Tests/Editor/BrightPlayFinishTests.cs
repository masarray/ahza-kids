using AhzaKids;
using NUnit.Framework;
using UnityEngine;

public sealed partial class BrightPlayAdmissionTests
{
    [Test] public void PremiumWholeCoatNoResidualColor()
    {
        WithGarage((root,g)=>{
            var body=root.transform.Find("VehicleRoot/vehicle_body").GetComponent<SpriteRenderer>();
            var original=body.sprite;var tint=body.color;
            string[] names={"red","orange","yellow","lime","azure","violet"};
            var expected=new[]{new Color32(248,56,56,255),new Color32(248,136,40,255),new Color32(248,200,40,255),new Color32(168,248,72,255),new Color32(8,184,248,255),new Color32(168,120,248,255)};
            foreach(int i in new[]{0,5,1,4,2,3,5}){
                var sw=root.transform.Find("paint_"+names[i]).GetComponent<SpriteRenderer>();
                g.PointerDown(sw.bounds.center);g.PointerUp(sw.bounds.center);
                Assert.That(g.PaintTarget,Is.EqualTo(expected[i]));
                Assert.That(g.PaintedPixels,Is.EqualTo(g.PaintCapacity));Assert.That(g.PaintCapacity,Is.GreaterThan(100000));
                Assert.That(g.PaintMaskIntegrity(),Is.True);Assert.That(body.sprite.name,Does.Contain("paint-mask"));
                for(int k=0;k<40;k++)g.AdvanceFeedback(1f/60);
                Assert.That(g.PaintSettled,Is.True);Assert.That((Color32)body.color,Is.EqualTo(expected[i]));
            }
            g.SetMode(BrightPlayGarage.Department.Upgrades);
            Assert.That(root.transform.Find("environment_paint-rack").GetComponent<SpriteRenderer>().enabled,Is.False);
            Assert.That(root.transform.Find("paint_check").GetComponent<SpriteRenderer>().enabled,Is.False);
            var a=root.transform.Find("tool_brush").GetComponent<SpriteRenderer>();var b=root.transform.Find("tool_roller").GetComponent<SpriteRenderer>();
            Assert.That(a.bounds.center.x+b.bounds.center.x,Is.EqualTo(0).Within(.03f));
            g.ToggleUpgrade(1);
            var spoiler=root.transform.Find("VehicleRoot/Socket_roof-spoiler/Runtime_Spoiler");
            Assert.That(spoiler.localPosition,Is.EqualTo(new Vector3(.80f,.25f,0)));
            g.ResetGarage();Assert.That(body.sprite,Is.EqualTo(original));Assert.That(body.color,Is.EqualTo(tint));Assert.That(g.PaintedPixels,Is.Zero);
            Assert.That(root.transform.Find("environment_paint-rack").GetComponent<SpriteRenderer>().enabled,Is.True);
        });
        AhzaKids.Editor.BrightPlayAdmission.CaptureFinish();
    }
}
