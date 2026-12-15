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
        static void ConfigureLauncherIcons()
        {
#if UNITY_ANDROID
            const string root="Assets/AhzaKids/Branding/";
            Texture2D Load(string name)
            {
                var t=AssetDatabase.LoadAssetAtPath<Texture2D>(root+name+".png");
                if(!t||t.width!=512||t.height!=512)throw new BuildFailedException("Missing launcher texture: "+name);
                return t;
            }
            var legacy=Load("launcher");
            var background=Load("adaptive-background");
            var foreground=Load("adaptive-foreground");
            var target=NamedBuildTarget.Android;
            foreach(var kind in new[]{UnityEditor.Android.AndroidPlatformIconKind.Legacy,UnityEditor.Android.AndroidPlatformIconKind.Round,UnityEditor.Android.AndroidPlatformIconKind.Adaptive})
            {
                var slots=PlayerSettings.GetPlatformIcons(target,kind);
                if(slots.Length==0)throw new BuildFailedException("Missing Android icon slots: "+kind);
                foreach(var slot in slots)
                {
                    if(kind==UnityEditor.Android.AndroidPlatformIconKind.Adaptive)
                    {
                        // Unity Android adaptive slots are background first, foreground second.
                        // Inverting them places the opaque blurred background over the sharp master.
                        slot.SetTextures(background,foreground);
                    }
                    else slot.SetTexture(legacy);
                }
                PlayerSettings.SetPlatformIcons(target,kind,slots);
            }
            Debug.Log("AHZA_FIELD_LAUNCHER_ICON configured: legacy, round, adaptive");
#else
            throw new BuildFailedException("Android launcher configuration requires Android active target");
#endif
        }
        [MenuItem("Ahza Kids/M5/Build Android FIELD APK")]
        public static void Build()
        {
            if(EditorUserBuildSettings.activeBuildTarget!=BuildTarget.Android)
                throw new BuildFailedException("Switch active build target to Android before FIELD build");
            if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            // Legacy prefab admission belongs to explicit qualification, not routine FIELD packaging.
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            FleetAdventurePreview.CreateConfigured(scene);
            // Persist only serialized configuration; runtime paint, particles and sounds are created in Start.
            if(!EditorSceneManager.SaveScene(scene,ScenePath))throw new BuildFailedException("Cannot save FIELD startup scene");
            PlayerSettings.companyName="Masarray";PlayerSettings.productName="Ahza Kids";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,Package);
            ConfigureLauncherIcons();
            PlayerSettings.bundleVersion="0.16.5";PlayerSettings.Android.bundleVersionCode=46;
            Debug.Log("AHZA_FIELD_VERSION "+PlayerSettings.bundleVersion+" / "+PlayerSettings.Android.bundleVersionCode);
            PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToPortrait=false;PlayerSettings.allowedAutorotateToPortraitUpsideDown=false;
            PlayerSettings.allowedAutorotateToLandscapeLeft=true;PlayerSettings.allowedAutorotateToLandscapeRight=true;
            PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel25;
            PlayerSettings.Android.targetSdkVersion=AndroidSdkVersions.AndroidApiLevel35;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
            PlayerSettings.Android.useCustomKeystore=false;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android,false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,new[]{GraphicsDeviceType.OpenGLES3});
            PlayerSettings.colorSpace=ColorSpace.Gamma;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android,ManagedStrippingLevel.Low);
            // UUM-138419: dynamically created SpriteMask native class 331 can be removed
            // from Android IL2CPP builds when the Tilemap module is not installed.
            // Preserve engine native classes for FIELD; managed stripping remains Low.
            PlayerSettings.stripEngineCode=false;
            Debug.Log("AHZA_FIELD_ENGINE_STRIPPING "+PlayerSettings.stripEngineCode);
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
