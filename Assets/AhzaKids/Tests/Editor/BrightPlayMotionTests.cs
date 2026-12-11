using System;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using AhzaKids;
using AhzaKids.Editor;

public sealed partial class BrightPlayAdmissionTests
{
    const string Vehicle="VehicleRoot", Head=Vehicle+"/Cabin/Torso/Head";
    static void WithMotion(Action<GameObject,BrightPlayMotion> test)
    {
        var scene=EditorSceneManager.NewPreviewScene();
        try
        {
            var root=BrightPlayMotionPreview.CreateInstance(scene);
            test(root,root.GetComponent<BrightPlayMotion>());
        }
        finally {EditorSceneManager.ClosePreviewScene(scene);}
    }
    static void Tick(BrightPlayMotion m,int frames){for(int i=0;i<frames;i++)m.Advance(1f/60f);}
    [Test] public void MotionIdleBlinkReaction()
    {
        WithMotion((root,m)=>{
            var head=root.transform.Find(Head);
            var eye=root.transform.Find(Head+"/EyeLeft");
            Tick(m,42);
            Assert.That(Quaternion.Angle(head.localRotation,Quaternion.identity),Is.GreaterThan(1));
            Tick(m,126); // 2.8 s total, peak blink.
            Assert.That(m.BlinkAmount,Is.GreaterThan(.95f));
            Assert.That(eye.localScale.y,Is.LessThan(.2f));
            Tick(m,18);Assert.That(eye.localScale.y,Is.EqualTo(1).Within(.001f));
            m.React();Tick(m,18);
            Assert.That(m.ReactionAmount,Is.GreaterThan(.9f));
            Assert.That(head.localScale.x,Is.GreaterThan(1));
            Tick(m,120);Assert.That(m.ReactionAmount,Is.LessThan(.001f));
        });
    }
    [Test] public void MotionWheelsSteeringAndGrip()
    {
        WithMotion((root,m)=>{
            m.SetWheelSpeed(180);m.SetSteering(1);Tick(m,60);
            Assert.That(m.WheelAngle,Is.InRange(150,170));
            var rear=root.transform.Find(Vehicle+"/RearWheel");
            var front=root.transform.Find(Vehicle+"/FrontWheel");
            Assert.That(Quaternion.Angle(rear.localRotation,front.localRotation),Is.LessThan(.01f));
            Assert.That(Quaternion.Angle(rear.localRotation,Quaternion.identity),Is.GreaterThan(100));
            var s=root.transform.Find(Vehicle+"/Cabin/Steering");
            Assert.That(Quaternion.Angle(s.localRotation,Quaternion.identity),Is.InRange(17,19));
            var hand=root.transform.Find(Vehicle+"/Cabin/Torso/Arm/Socket_hand-grip");
            var grip=s.Find("Socket_steering-grip");
            Assert.That(Vector3.Distance(hand.position,grip.position),Is.LessThan(.035f));
            m.SetWheelSpeed(-180);Tick(m,60);
            Assert.That(m.WheelAngle,Is.InRange(10,40));
        });
    }
    [Test] public void MotionResetAndBoundedAdvance()
    {
        WithMotion((root,m)=>{
            var nodes=root.GetComponentsInChildren<Transform>(true);
            var positions=Array.ConvertAll(nodes,n=>n.localPosition);
            var rotations=Array.ConvertAll(nodes,n=>n.localRotation);
            var scales=Array.ConvertAll(nodes,n=>n.localScale);
            m.SetWheelSpeed(5000);m.SetSteering(float.NaN);m.React();Tick(m,1200);
            m.Advance(float.NaN);m.Advance(float.PositiveInfinity);m.Advance(-1);
            float before=m.WheelAngle;m.Advance(1000);
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(before,m.WheelAngle)),Is.LessThanOrEqualTo(72.01f));
            m.ResetMotion();Assert.That(m.Initialize(),Is.True);
            for(int i=0;i<nodes.Length;i++){
                Assert.That(Vector3.Distance(nodes[i].localPosition,positions[i]),Is.LessThan(.00001f));
                Assert.That(Quaternion.Angle(nodes[i].localRotation,rotations[i]),Is.LessThan(.01f));
                Assert.That(Vector3.Distance(nodes[i].localScale,scales[i]),Is.LessThan(.00001f));
            }
            Assert.That(root.GetComponentsInChildren<SpriteRenderer>().Length,Is.EqualTo(35));
        });
    }
    [Test] public void MotionPrefabRoundTripAndRaster()
    {
        const string temp="Assets/AhzaKids/M4_2/__MotionAdmission.prefab";
        Assert.That(File.Exists(temp),Is.False);
        try
        {
            WithMotion((root,m)=>Assert.That(PrefabUtility.SaveAsPrefabAsset(root,temp),Is.Not.Null));
            var loaded=PrefabUtility.LoadPrefabContents(temp);
            try {
                var m=loaded.GetComponent<BrightPlayMotion>();
                Assert.That(m,Is.Not.Null);Assert.That(m.Initialize(),Is.True);
                Tick(m,42);Assert.That(Quaternion.Angle(loaded.transform.Find(Head).localRotation,Quaternion.identity),Is.GreaterThan(1));
                Assert.That(loaded.GetComponentsInChildren<SpriteRenderer>().Length,Is.EqualTo(35));
            } finally {PrefabUtility.UnloadPrefabContents(loaded);}
            Directory.CreateDirectory("Qualification/out");
            File.Copy(temp,"Qualification/out/MotionGenerated.prefab",true);
            BrightPlayAdmission.CaptureMotion();
        } finally {AssetDatabase.DeleteAsset(temp);}
    }
}
