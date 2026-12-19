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
            string[] ids={"city","rally","speed","pickup","police","ambulance","fire","garbage","monster","sports"};float[] wb={4.64f,4.49f,4.77f,4.71f,4.54f,4.36f,4.08f,4.16f,4.92f,4.86f};float[] radii={.67f,.76f,.64f,.66f,.64f,.62f,.64f,.64f,1.06f,.67f};
            var tint=new Color32(170,120,245,255);f.SetPaint(tint);
            for(int i=0;i<10;i++){
                Assert.That(f.Select(i),Is.True);Assert.That(f.SelectedId,Is.EqualTo(ids[i]));
                Assert.That(f.FrontWheel.localPosition.x-f.RearWheel.localPosition.x,Is.EqualTo(wb[i]).Within(.001f));
                Assert.That(f.FrontWheel.localPosition.y,Is.EqualTo(radii[i]).Within(.001f));
                Assert.That(f.RearWheel.localPosition.y,Is.EqualTo(radii[i]).Within(.001f));
                Assert.That(f.WheelRadius,Is.EqualTo(radii[i]).Within(.001f));
                // Compare the actual rest wheel center in body source pixels to the measured arch.
                if(ids[i]=="speed"||ids[i]=="pickup"||ids[i]=="sports"){
                    float expectedY=ids[i]=="speed"?286:ids[i]=="pickup"?289:290;
                    float expectedRear=ids[i]=="speed"?201:ids[i]=="pickup"?217:185;
                    float expectedFront=ids[i]=="speed"?678:ids[i]=="pickup"?688:671;
                    Assert.That(f.SourceAxleY,Is.EqualTo(expectedY));
                    foreach(var pair in new[]{(f.RearWheel,expectedRear),(f.FrontWheel,expectedFront)}){
                        var local=f.Body.transform.InverseTransformPoint(pair.Item1.position);
                        Assert.That(450+100*local.x,Is.EqualTo(pair.Item2).Within(.1f));
                        Assert.That(200-100*local.y,Is.EqualTo(expectedY).Within(.1f));
                    }
                }Assert.That(f.DriverAperture.Contains((Vector2)(f.Seat-f.BodyRestPosition)),Is.True);Assert.That(f.DriverWidth,Is.InRange(.45f,f.DriverAperture.height*1.55f),ids[i]+" cabin-constrained driver width");
                Assert.That(f.HornWorldPosition.x,Is.GreaterThan(f.Seat.x+.7f),ids[i]+" forward horn anchor");
                Assert.That(f.Seat.y,Is.GreaterThan(1.9f));Assert.That(go.transform.childCount,Is.EqualTo(9));Assert.That(f.WheelShineStationary,Is.True);Assert.That(f.CabinOpen,Is.True);
                Assert.That((Color32)f.Body.color,Is.EqualTo(i==0?tint:new Color32(255,255,255,255)));
                Assert.That(f.CgiMaterialsActive&&f.PremiumMaterialsActive&&f.PremiumGroundShadowActive,Is.True,ids[i]);
                Assert.That(f.PaintMask,Is.SameAs(Resources.Load<Sprite>("AhzaWorldV2/VehicleV5/"+ids[i]+(ids[i]=="fire"?"/compact-paint-mask":"/paint-mask"))));
                Assert.That(f.DefaultWheel.name,Is.EqualTo(i==8?"wheel-monster":"wheel-road"));
                Assert.That(f.CgiWheelActive,Is.True);Assert.That(f.DefaultWheel,Is.SameAs(Resources.Load<Sprite>("AhzaWorldV2/WheelV6/"+f.DefaultWheel.name)));
                Assert.That(f.FrontWheel.GetComponent<SpriteRenderer>().sprite,Is.SameAs(f.DefaultWheel));
                var coat=f.transform.Find("Shading").GetComponent<SpriteRenderer>().sprite;
                Assert.That(coat,Is.SameAs(Resources.Load<Sprite>("AhzaWorldV2/VehicleV5/"+ids[i]+(ids[i]=="fire"?"/compact-coat":"/coat"))));
                var glass=f.transform.Find("Glass").GetComponent<SpriteRenderer>().sprite;
                Assert.That(glass,Is.SameAs(Resources.Load<Sprite>("AhzaWorldV2/VehicleV5/"+ids[i]+"/glass")));
                var trim=f.transform.Find("Trim").GetComponent<SpriteRenderer>();
                Assert.That(trim.sprite,Is.SameAs(Resources.Load<Sprite>("AhzaWorldV2/VehicleV5/"+ids[i]+(f.HasServiceLight?"/compact-trim-red":"/trim"))));
                if(f.HasServiceLight){f.SetServicePhase(true);Assert.That(trim.sprite,Is.SameAs(Resources.Load<Sprite>("AhzaWorldV2/VehicleV5/"+ids[i]+"/compact-trim-blue")));f.SetServicePhase(false);}
                f.SetPaint(new Color32(20,180,255,255));Assert.That(f.Body.sprite,Is.SameAs(f.PaintMask));
                Assert.That(f.transform.Find("Shading").GetComponent<SpriteRenderer>().sprite,Is.SameAs(coat));
                if(i==0)f.SetPaint(tint);else f.ClearPaint();
                var contact=f.transform.Find("Ground contact shadows/Rear contact").GetComponent<SpriteRenderer>();
                float grounded=contact.color.a,groundY=contact.transform.localPosition.y;
                f.SetSuspension(1,1,1,0,0,0);
                Assert.That(contact.color.a,Is.LessThan(grounded*.2f));Assert.That(contact.transform.localPosition.y,Is.EqualTo(groundY).Within(.001f));
                f.SetSuspension(0,0,0,0);
            }
            Assert.That(f.Cycle(1),Is.True);Assert.That(f.SelectedId,Is.EqualTo("city"));Assert.That((Color32)f.Body.color,Is.EqualTo(tint));
            Assert.That(f.Body.sprite.name,Does.Contain("paint-mask"));f.ClearPaint();Assert.That(f.Body.sprite.name,Is.EqualTo("body"));
            Assert.That(f.Select(-1),Is.False);Assert.That(f.SelectedId,Is.EqualTo("city"));
            f.SetWheelAngle(75);Assert.That(f.FrontWheel.localRotation.eulerAngles.z,Is.EqualTo(75).Within(.01f));
        }finally{Object.DestroyImmediate(go);}
    }
}
