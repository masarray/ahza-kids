using System.IO;
using AhzaKids;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AhzaKids.Editor
{
    public static class BrightPlayGaragePreview
    {
        public const string Prefab="Assets/AhzaKids/M4_3/BrightPlayInteractive.prefab";
        static Sprite Asset(string key)
        {
            var s=AssetDatabase.LoadAssetAtPath<Sprite>(BrightPlayAdmission.Root+"/Sprites/"+key.Replace("/","__")+".png");
            if(!s)throw new InvalidDataException("Missing registered sprite "+key);return s;
        }
        public static GameObject CreateConfigured(Scene scene)
        {
            var root=BrightPlayMotionPreview.CreateInstance(scene);
            var g=root.AddComponent<BrightPlayGarage>();
            g.Configure(Asset("vehicle/paint-mask"),new[]{Asset("accessory/wheel-sport"),Asset("accessory/wheel-offroad"),Asset("accessory/wheel-candy"),Asset("accessory/wheel-star")},
                new[]{Asset("accessory/decal-bolt"),Asset("accessory/decal-rainbow")},new[]{Asset("accessory/upgrade-rocket"),Asset("accessory/upgrade-spoiler")});
            return root;
        }
        [MenuItem("Ahza Kids/M4.3/Open interactive garage")]
        public static void Open()
        {
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var root=CreateConfigured(scene);
            var cam=new GameObject("Bright Play Camera").AddComponent<Camera>();cam.tag="MainCamera";
            cam.orthographic=true;cam.orthographicSize=4.5f;cam.aspect=16f/9f;cam.transform.position=new Vector3(0,0,-10);
            cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.black;cam.gameObject.AddComponent<AudioListener>();
            Selection.activeGameObject=root;
        }
        [MenuItem("Ahza Kids/M4.3/Generate interactive prefab")]
        public static void Generate()
        {
            var scene=EditorSceneManager.NewPreviewScene();
            try{var root=CreateConfigured(scene);if(!PrefabUtility.SaveAsPrefabAsset(root,Prefab))throw new InvalidDataException("Interactive prefab save failed");}
            finally{EditorSceneManager.ClosePreviewScene(scene);}
            AssetDatabase.SaveAssets();
        }
    }
}
