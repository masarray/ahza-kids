using AhzaKids;
using NUnit.Framework;
using UnityEngine;
public sealed partial class BrightPlayAdmissionTests
{
    [Test] public void FleetRegisteredSelectionAndPaintIsolation()
    {
        var go=new GameObject("Fleet proof");
        try{
            var f=go.AddComponent<FleetVehicleView>();Assert.That(f.Initialize(),Is.True);Assert.That(f.Count,Is.EqualTo(10));
            string[] ids={"city","rally","speed","pickup","police","ambulance","fire","garbage","monster","sports"};float[] wb={4.85f,4.80f,4.84f,4.97f,4.85f,4.85f,4.97f,4.97f,4.97f,4.84f};
            var tint=new Color32(170,120,245,255);f.SetPaint(tint);
            for(int i=0;i<10;i++){
                Assert.That(f.Select(i),Is.True);Assert.That(f.SelectedId,Is.EqualTo(ids[i]));
                Assert.That(f.FrontWheel.localPosition.x-f.RearWheel.localPosition.x,Is.EqualTo(wb[i]).Within(.001f));
                Assert.That(f.FrontWheel.localPosition.y,Is.EqualTo(i==8?1.12f:.75f).Within(.001f));
                Assert.That(f.RearWheel.localPosition.y,Is.EqualTo(i==8?1.12f:.75f).Within(.001f));
                Assert.That(f.Seat.y,Is.GreaterThan(1.9f));Assert.That(go.transform.childCount,Is.EqualTo(8));Assert.That(f.WheelShineStationary,Is.True);Assert.That(f.CabinOpen,Is.True);Assert.That(f.DriverWidth,Is.GreaterThan(.5f));
                Assert.That((Color32)f.Body.color,Is.EqualTo(i==0?tint:new Color32(255,255,255,255)));
            }
            Assert.That(f.Cycle(1),Is.True);Assert.That(f.SelectedId,Is.EqualTo("city"));Assert.That((Color32)f.Body.color,Is.EqualTo(tint));
            Assert.That(f.Body.sprite.name,Does.Contain("paint-mask"));f.ClearPaint();Assert.That(f.Body.sprite.name,Is.EqualTo("body"));
            Assert.That(f.Select(-1),Is.False);Assert.That(f.SelectedId,Is.EqualTo("city"));
            f.SetWheelAngle(75);Assert.That(f.FrontWheel.localRotation.eulerAngles.z,Is.EqualTo(75).Within(.01f));
        }finally{Object.DestroyImmediate(go);}
    }
}
