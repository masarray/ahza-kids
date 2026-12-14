using AhzaKids;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace AhzaKids.Editor
{
    public static class FleetPreview
    {
        [MenuItem("Ahza Kids/M8/Open Fleet V1 selector")]
        public static void Open()
        {
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var fleet=new GameObject("Fleet V1").AddComponent<FleetVehicleView>();
            var camera=new GameObject("Fleet Camera").AddComponent<Camera>();
            camera.tag="MainCamera";camera.orthographic=true;camera.orthographicSize=4.2f;camera.transform.position=new Vector3(0,1.9f,-10);
            camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color32(221,243,250,255);
            var arrow=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/AhzaKids/M4_1/Sprites/ui__next.png");
            if(!arrow)throw new System.IO.InvalidDataException("Missing registered next icon");
            SpriteRenderer Button(string name,float x,bool flip){var sr=new GameObject(name).AddComponent<SpriteRenderer>();sr.sprite=arrow;sr.flipX=flip;sr.transform.position=new Vector3(x,1.9f,0);sr.transform.localScale=Vector3.one*(1.0f/arrow.bounds.size.x);sr.sortingOrder=10;return sr;}
            var selector=new GameObject("Fleet Selector").AddComponent<FleetSelectionPreview>();
            selector.Configure(fleet,camera,Button("Previous",-5.5f,true),Button("Next",5.5f,false));
            Selection.activeGameObject=fleet.gameObject;
        }
    }
}
