using AhzaKids;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace AhzaKids.Editor
{
    public static class FleetAdventurePreview
    {
        const string Root="Assets/AhzaKids/M4_1/Sprites/";
        static Sprite Load(string key){var s=AssetDatabase.LoadAssetAtPath<Sprite>(Root+key+".png");if(!s)throw new System.IO.InvalidDataException("Missing "+key);return s;}
        static Sprite[] LoadAll(params string[] keys){var a=new Sprite[keys.Length];for(int i=0;i<a.Length;i++)a[i]=Load(keys[i]);return a;}
        public static FleetAdventure CreateConfigured(Scene scene)
        {
            var root=new GameObject("Ahza Adventure");SceneManager.MoveGameObjectToScene(root,scene);
            var cam=new GameObject("Adventure Camera").AddComponent<Camera>();cam.transform.SetParent(root.transform,false);
            cam.tag="MainCamera";cam.orthographic=true;cam.orthographicSize=4.5f;cam.aspect=16f/9f;cam.transform.position=new Vector3(0,0,-10);cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.black;cam.gameObject.AddComponent<AudioListener>();
            var a=root.AddComponent<FleetAdventure>();
            a.Configure(cam,Load("environment__background"),Load("environment__platform"),Load("ui__home"),Load("ui__next"),
                LoadAll("paint__red","paint__orange","paint__yellow","paint__lime","paint__azure","paint__violet"),
                LoadAll("accessory__wheel-sport","accessory__wheel-offroad","accessory__wheel-candy","accessory__wheel-star"),
                LoadAll("accessory__decal-bolt","accessory__decal-rainbow"),LoadAll("accessory__upgrade-rocket","accessory__upgrade-spoiler"));
            return a;
        }
        [MenuItem("Ahza Kids/M8/Open Meadow Drive adventure")]
        public static void Open()
        {
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);var a=CreateConfigured(scene);Selection.activeGameObject=a.gameObject;
        }
    }
}
