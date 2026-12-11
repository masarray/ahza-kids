using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using AhzaKids;

namespace AhzaKids.Editor
{
    public static class BrightPlayMotionPreview
    {
        public const string MotionPrefab="Assets/AhzaKids/M4_2/BrightPlayMotion.prefab";
        public static GameObject CreateInstance(UnityEngine.SceneManagement.Scene scene)
        {
            var root=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(BrightPlayAdmission.Prefab),scene);
            if(!root)throw new InvalidDataException("Missing admitted garage prefab");
            var motion=root.AddComponent<BrightPlayMotion>();
            if(!motion.Initialize()){Object.DestroyImmediate(root);throw new InvalidDataException("Motion rig binding failed");}
            return root;
        }
        [MenuItem("Ahza Kids/M4.2/Open motion preview")]
        public static void Open()
        {
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var root=CreateInstance(scene);
            var cam=new GameObject("Bright Play Camera").AddComponent<Camera>();
            cam.orthographic=true;cam.orthographicSize=4.5f;cam.aspect=16f/9f;
            cam.transform.position=new Vector3(0,0,-10);cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.black;
            Selection.activeGameObject=root;
        }
        [MenuItem("Ahza Kids/M4.2/Generate motion prefab")]
        public static void Generate()
        {
            var scene=EditorSceneManager.NewPreviewScene();
            try
            {
                var root=CreateInstance(scene);
                if(!PrefabUtility.SaveAsPrefabAsset(root,MotionPrefab))throw new InvalidDataException("Motion prefab save failed");
            }
            finally {EditorSceneManager.ClosePreviewScene(scene);}
            AssetDatabase.SaveAssets();
        }
    }
    [CustomEditor(typeof(BrightPlayMotion))]
    public sealed class BrightPlayMotionInspector: UnityEditor.Editor
    {
        float speed,turn;
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var motion=(BrightPlayMotion)target;
            EditorGUILayout.HelpBox("Enter Play Mode to audition idle, blink and motion. Controls are editor-only; gameplay binding is M4.3.",MessageType.Info);
            using(new EditorGUI.DisabledScope(!Application.isPlaying))
            {
                float next=EditorGUILayout.Slider("Wheel speed (deg/s)",speed,-720,720);
                if(next!=speed){speed=next;motion.SetWheelSpeed(speed);}
                next=EditorGUILayout.Slider("Steering",turn,-1,1);
                if(next!=turn){turn=next;motion.SetSteering(turn);}
                if(GUILayout.Button("Happy reaction"))motion.React();
                if(GUILayout.Button("Reset pose")){speed=turn=0;motion.ResetMotion();}
            }
        }
    }
}
