using System;
using System.IO;
using AhzaKids;
using AhzaKids.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public sealed partial class BrightPlayAdmissionTests
{
    static void WithGarage(Action<GameObject,BrightPlayGarage> test)
    {
        var scene=EditorSceneManager.NewPreviewScene();
        try{var root=BrightPlayGaragePreview.CreateConfigured(scene);var g=root.GetComponent<BrightPlayGarage>();Assert.That(g.Initialize(),Is.True);test(root,g);}
        finally{EditorSceneManager.ClosePreviewScene(scene);}
    }
    [Test] public void GameplayMaskedBrushAndReset()
    {
        WithGarage((root,g)=>{
            g.SelectColor(0);g.SelectTool(0);bool painted=false;
            for(int y=35;y<180&&!painted;y+=10)for(int x=90;x<780&&!painted;x+=20)painted=g.PaintStroke(g.PaintPixelWorld(x,y),g.PaintPixelWorld(x,y));
            Assert.That(painted,Is.True);Assert.That(g.PaintedPixels,Is.GreaterThan(100));
            int count=g.PaintedPixels;Assert.That(g.PaintStroke(g.PaintPixelWorld(0,0),g.PaintPixelWorld(0,0)),Is.False);
            Assert.That(g.PaintedPixels,Is.EqualTo(count));Assert.That(g.PaintMaskIntegrity(),Is.True);
            foreach(int tool in new[]{1,2}){g.SelectTool(tool);g.SelectColor(tool);for(int x=120;x<740;x+=15)g.PaintStroke(g.PaintPixelWorld(x,100),g.PaintPixelWorld(x+8,100));}
            for(int i=0;i<40;i++)g.AdvanceFeedback(1f/60);g.FlushPaint();Assert.That(g.PaintedPixels,Is.EqualTo(g.PaintCapacity));Assert.That(g.PaintSettled,Is.True);Assert.That(g.PaintMaskIntegrity(),Is.True);
            g.ResetGarage();Assert.That(g.PaintedPixels,Is.Zero);Assert.That(g.SelectedColor,Is.EqualTo(4));Assert.That(g.PaintMaskIntegrity(),Is.True);
            // Exercise the same public pointer path used by touch/mouse, not only the paint API.
            Vector3 a=g.PaintPixelWorld(350,105),b=g.PaintPixelWorld(500,105);
            g.PointerDown(a);g.PointerMove(b);g.PointerUp(b);
            Assert.That(g.PaintedPixels,Is.GreaterThan(100));Assert.That(g.PaintMaskIntegrity(),Is.True);
        });
    }
    [Test] public void GameplayPointerDepartmentsAndAccessories()
    {
        WithGarage((root,g)=>{
            Vector3 next=root.transform.Find("ui_next").position;
            g.PointerDown(next);g.PointerUp(next);Assert.That(g.Mode,Is.EqualTo(BrightPlayGarage.Department.Wheels));
            var tray=root.transform.Find("tool_roller").GetComponent<SpriteRenderer>();
            Vector3 p=tray.bounds.center;g.PointerDown(p);g.PointerUp(p);Assert.That(g.SelectedOption,Is.EqualTo(1));
            Vector3 wheel=root.transform.Find("VehicleRoot/RearWheel").position;g.PointerDown(wheel);g.PointerUp(wheel);Assert.That(g.WheelIndex,Is.EqualTo(1));
            var rear=root.transform.Find("VehicleRoot/RearWheel/vehicle_wheel-rear").GetComponent<SpriteRenderer>();
            Assert.That(rear.sprite.name,Does.Contain("offroad"));
            Assert.That(rear.bounds.size.x,Is.EqualTo(1.82f).Within(.02f));
            g.PointerDown(next);g.PointerUp(next);Assert.That(g.Mode,Is.EqualTo(BrightPlayGarage.Department.Stickers));
            p=tray.bounds.center;g.PointerDown(p);g.PointerUp(wheel);Assert.That(g.StickerIndex,Is.EqualTo(1));
            g.PointerDown(next);g.PointerUp(next);Assert.That(g.Mode,Is.EqualTo(BrightPlayGarage.Department.Upgrades));
            var first=root.transform.Find("tool_brush").GetComponent<SpriteRenderer>();p=first.bounds.center;
            g.PointerDown(p);g.PointerUp(wheel);p=tray.bounds.center;g.PointerDown(p);g.PointerUp(wheel);
            Assert.That(g.RocketAttached&&g.SpoilerAttached,Is.True);
            g.ToggleUpgrade(0);Assert.That(g.RocketAttached,Is.False);
            g.PointerDown(root.transform.Find("ui_home").position);Assert.That(g.Mode,Is.EqualTo(BrightPlayGarage.Department.Paint));
            Assert.That(g.WheelIndex,Is.EqualTo(-1));Assert.That(g.StickerIndex,Is.EqualTo(-1));Assert.That(g.SpoilerAttached,Is.False);
        });
    }
    [Test] public void GameplayFeedbackIsBounded()
    {
        WithGarage((root,g)=>{
            Assert.That(g.AudioClipCount,Is.EqualTo(4));
            for(int i=0;i<40;i++)g.ReplaceWheels(i%4);
            Assert.That(g.FeedbackCount,Is.EqualTo(40));Assert.That(g.ActiveParticles,Is.InRange(1,12));
            for(int i=0;i<60;i++)g.AdvanceFeedback(1f/60);
            Assert.That(g.ActiveParticles,Is.Zero);g.ResetGarage();Assert.That(g.ActiveParticles,Is.Zero);
        });
    }
    [Test] public void GameplayPrefabRoundTripAndRaster()
    {
#if !ENABLE_LEGACY_INPUT_MANAGER
        Assert.Fail("Legacy touch/mouse input not enabled in project");
#endif
        const string temp="Assets/AhzaKids/M4_3/__InteractiveAdmission.prefab";
        Assert.That(File.Exists(temp),Is.False);var scene=EditorSceneManager.NewPreviewScene();
        try{
            var root=BrightPlayGaragePreview.CreateConfigured(scene);Assert.That(PrefabUtility.SaveAsPrefabAsset(root,temp),Is.Not.Null);
            var loaded=PrefabUtility.LoadPrefabContents(temp);
            try{var g=loaded.GetComponent<BrightPlayGarage>();Assert.That(g.Initialize(),Is.True);g.ReplaceWheels(3);Assert.That(g.WheelIndex,Is.EqualTo(3));}
            finally{PrefabUtility.UnloadPrefabContents(loaded);}
            Directory.CreateDirectory("Qualification/out");File.Copy(temp,"Qualification/out/InteractiveGenerated.prefab",true);
            BrightPlayAdmission.CaptureGameplay();
        }finally{EditorSceneManager.ClosePreviewScene(scene);AssetDatabase.DeleteAsset(temp);}
    }
}
