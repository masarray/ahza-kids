using AhzaKids;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.IO;
public sealed partial class BrightPlayAdmissionTests
{
    [Test] public void FleetAdventureContinuityAndLoop()
    {
        var a=AhzaKids.Editor.FleetAdventurePreview.CreateConfigured(SceneManager.GetActiveScene());
        try{
            Assert.That(a.Initialize(),Is.True);Assert.That(a.Mode,Is.EqualTo(FleetAdventure.Stage.Select));
            Assert.That(a.SelectVehicle(2),Is.True);var f=a.Fleet;var chosen=f.SelectedId;
            a.Next();a.Paint(5);a.CycleWheel();a.CycleSticker();a.CycleUpgrade();var color=(Color32)f.Body.color;
            a.Next();Assert.That(a.Mode,Is.EqualTo(FleetAdventure.Stage.Ride));a.SetRunning(true);
            float maxJump=0;for(int i=0;i<500;i++){a.Advance(.05f);maxJump=Mathf.Max(maxJump,a.JumpHeight);}
            Assert.That(a.Distance,Is.GreaterThan(100));Assert.That(a.Laps,Is.GreaterThanOrEqualTo(2));
            Assert.That(a.MudHits,Is.GreaterThan(0));Assert.That(a.Jumps,Is.GreaterThan(0));Assert.That(maxJump,Is.GreaterThan(.5f));
            Assert.That(a.RoadOffset,Is.InRange(0f,16f));Assert.That(a.RoadTileSpacing,Is.EqualTo(16).Within(.001f));
            Assert.That(a.Dirty&&a.MudIntegrity,Is.True);Assert.That(f.SelectedId,Is.EqualTo(chosen));
            Assert.That(a.WheelChoice,Is.EqualTo(1));Assert.That(a.StickerChoice,Is.EqualTo(1));Assert.That(a.UpgradeChoice,Is.EqualTo(1));Assert.That((Color32)f.Body.color,Is.EqualTo(color));
            a.SetRunning(false);for(int i=0;i<30;i++)a.Advance(.05f);Assert.That(a.Speed,Is.Zero);
            a.Next();Assert.That(a.Mode,Is.EqualTo(FleetAdventure.Stage.Wash));Assert.That(a.Dirty,Is.True);
            for(int y=0;y<400&&a.Dirty;y+=20)for(int x=0;x<900&&a.Dirty;x+=20){var p=a.WashPixel(x,y);a.Scrub(p,p);}
            Assert.That(a.Dirty,Is.False);Assert.That(a.MudIntegrity,Is.True);Assert.That((Color32)f.Body.color,Is.EqualTo(color));
            a.Next();Assert.That(a.Mode,Is.EqualTo(FleetAdventure.Stage.Ride));Assert.That(f.SelectedId,Is.EqualTo(chosen));Assert.That(a.Dirty,Is.False);
            a.Enter(FleetAdventure.Stage.Select);a.SelectVehicle(0);Assert.That(a.WheelChoice,Is.Zero);a.SelectVehicle(2);Assert.That(a.WheelChoice,Is.EqualTo(1));Assert.That((Color32)f.Body.color,Is.EqualTo(color));
        }finally{Object.DestroyImmediate(a.gameObject);}
    }
    [Test] public void FleetAdventureNativeRaster()
    {
        var a=AhzaKids.Editor.FleetAdventurePreview.CreateConfigured(SceneManager.GetActiveScene());
        var rt=new RenderTexture(1600,900,24);var tex=new Texture2D(1600,900,TextureFormat.RGBA32,false);
        var previous=RenderTexture.active;
        try{
            Assert.That(a.Initialize(),Is.True);a.SelectVehicle(1);a.Next();a.Next();
            var cam=a.GetComponentInChildren<Camera>();cam.targetTexture=rt;cam.rect=new Rect(0,0,1,1);cam.aspect=16f/9;
            Directory.CreateDirectory("Qualification/out");
            void Capture(string name){cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1600,900),0,0);tex.Apply();File.WriteAllBytes("Qualification/out/"+name+".png",tex.EncodeToPNG());}
            Capture("MeadowRide");a.SetRunning(true);for(int i=0;i<90;i++)a.Advance(.05f);Assert.That(a.Dirty,Is.True);Capture("MeadowScrolled");
            a.Next();Capture("FleetWashDirty");for(int y=0;y<400&&a.Dirty;y+=20)for(int x=0;x<900&&a.Dirty;x+=20){var p=a.WashPixel(x,y);a.Scrub(p,p);}
            Assert.That(a.Dirty,Is.False);for(int i=0;i<20;i++)a.Advance(.05f);Capture("FleetWashClean");
        }finally{RenderTexture.active=previous;Object.DestroyImmediate(a.gameObject);rt.Release();Object.DestroyImmediate(rt);Object.DestroyImmediate(tex);}
    }
}
