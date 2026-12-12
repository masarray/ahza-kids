using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace AhzaKids.Editor
{
    public static class BrightPlayAndroidField
    {
        const string ScenePath="Assets/AhzaKids/M5/FieldGarage.unity";
        const string Package="com.masarray.ahzakids";
        [MenuItem("Ahza Kids/M5/Build Android FIELD APK")]
        public static void Build()
        {
            if(EditorUserBuildSettings.activeBuildTarget!=BuildTarget.Android)
                throw new BuildFailedException("Switch active build target to Android before FIELD build");
            if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            BrightPlayAdmission.ValidateCommitted();
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var root=BrightPlayGaragePreview.CreateConfigured(scene);
            var cam=new GameObject("Bright Play Camera").AddComponent<Camera>();
            cam.tag="MainCamera";cam.orthographic=true;cam.orthographicSize=4.5f;cam.aspect=16f/9f;
            cam.transform.position=new Vector3(0,0,-10);cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.black;
            cam.gameObject.AddComponent<AudioListener>();root.GetComponent<AhzaKids.BrightPlayGarage>().SetCamera(cam);
            // Persist only serialized configuration; runtime paint, particles and sounds are created in Start.
            if(!EditorSceneManager.SaveScene(scene,ScenePath))throw new BuildFailedException("Cannot save FIELD startup scene");
            PlayerSettings.companyName="Masarray";PlayerSettings.productName="Ahza Kids";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,Package);
            PlayerSettings.bundleVersion="0.5.0";PlayerSettings.Android.bundleVersionCode=5;
            PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToPortrait=false;PlayerSettings.allowedAutorotateToPortraitUpsideDown=false;
            PlayerSettings.allowedAutorotateToLandscapeLeft=true;PlayerSettings.allowedAutorotateToLandscapeRight=true;
            PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion=AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
            PlayerSettings.Android.useCustomKeystore=false;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android,false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,new[]{GraphicsDeviceType.OpenGLES3});
            PlayerSettings.colorSpace=ColorSpace.Gamma;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android,ManagedStrippingLevel.Low);
            EditorUserBuildSettings.buildAppBundle=false;EditorUserBuildSettings.exportAsGoogleAndroidProject=false;
            string output="build/Android/AhzaKids-FIELD.apk";
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
                scenes=new[]{ScenePath},locationPathName=output,target=BuildTarget.Android,options=BuildOptions.None
            });
            if(report.summary.result!=BuildResult.Succeeded||!File.Exists(output))throw new BuildFailedException("Android FIELD build failed: "+report.summary.result);
            Debug.Log("AHZA_FIELD_APK_OK "+output+" bytes="+new FileInfo(output).Length+" errors="+report.summary.totalErrors);
        }
    }
}
