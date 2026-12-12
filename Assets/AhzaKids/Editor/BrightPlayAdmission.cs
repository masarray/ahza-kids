using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace AhzaKids.Editor
{
    public static class BrightPlayAdmission
    {
        public const string Root = "Assets/AhzaKids/M4_1";
        public const string Prefab = Root + "/BrightPlayGarage.prefab";
        [Serializable] public class Asset { public string key, filename; public int[] size; public float[] pivot; }
        [Serializable] public class Joint { public string name, parent; public float[] localUnity; }
        [Serializable] public class Layer { public string key, joint; public int order; public float[] origin, localUnity; }
        [Serializable] public class Contract { public int schema,width,height,ppu; public Asset[] assets; public Joint[] joints,sockets; public Layer[] sprites; }
        static Vector3 V(float[] p) => new Vector3(p[0],p[1],0);
        static void Require(bool ok,string message) { if(!ok) throw new InvalidDataException(message); }
        public static Contract Load()
        {
            var m=JsonUtility.FromJson<Contract>(File.ReadAllText(Root+"/manifest.json"));
            Require(m!=null && m.schema==1 && m.width==1600 && m.height==900 && m.ppu==100 &&
                m.assets.Length==47 && m.joints.Length==11 && m.sockets.Length==9 && m.sprites.Length==35,"Invalid contract");
            return m;
        }
        static Dictionary<string,Sprite> Import(Contract m,bool configure)
        {
            var sprites=new Dictionary<string,Sprite>();
            foreach(var a in m.assets)
            {
                string path=Root+"/Sprites/"+a.filename;
                var ti=AssetImporter.GetAtPath(path) as TextureImporter;
                Require(ti!=null,"Missing importer "+path);
                if(configure)
                {
                    ti.textureType=TextureImporterType.Sprite;ti.spriteImportMode=SpriteImportMode.Single;
                    ti.mipmapEnabled=false;ti.alphaIsTransparency=true;ti.sRGBTexture=true;ti.isReadable=false;
                    ti.npotScale=TextureImporterNPOTScale.None;ti.maxTextureSize=2048;
                    ti.textureCompression=TextureImporterCompression.Uncompressed;ti.filterMode=FilterMode.Bilinear;ti.wrapMode=TextureWrapMode.Clamp;
                    var settings=new TextureImporterSettings();ti.ReadTextureSettings(settings);
                    settings.spriteMode=(int)SpriteImportMode.Single;settings.spriteAlignment=(int)SpriteAlignment.Custom;
                    settings.spritePivot=new Vector2(a.pivot[0],a.pivot[1]);settings.spritePixelsPerUnit=m.ppu;
                    settings.spriteMeshType=SpriteMeshType.FullRect;ti.SetTextureSettings(settings);ti.SaveAndReimport();
                }
                var sp=AssetDatabase.LoadAssetAtPath<Sprite>(path);
                Require(sp!=null,"Missing sprite "+path);
                Require(Mathf.Abs(sp.rect.width-a.size[0])<0.01f && Mathf.Abs(sp.rect.height-a.size[1])<0.01f &&
                    Mathf.Abs(sp.pixelsPerUnit-m.ppu)<0.01f && Vector2.Distance(sp.pivot,new Vector2(a.pivot[0]*a.size[0],a.pivot[1]*a.size[1]))<0.1f,
                    "Sprite dimensions/PPU/pivot mismatch "+a.key);
                sprites.Add(a.key,sp);
            }
            return sprites;
        }
        static Transform Child(Transform parent,string name,Vector3 pos)
        {
            var t=new GameObject(name).transform;t.SetParent(parent,false);t.localPosition=pos;return t;
        }
        static GameObject Construct(Contract m,Dictionary<string,Sprite> sprites)
        {
            var root=new GameObject("BrightPlayGarage");
            try
            {
                var parents=new Dictionary<string,Transform>{{"",root.transform}};
                foreach(var j in m.joints) parents.Add(j.name,Child(parents[j.parent??""],j.name,V(j.localUnity)));
                foreach(var s in m.sockets) Child(parents[s.parent??""],"Socket_"+s.name,V(s.localUnity));
                foreach(var l in m.sprites)
                {
                    var t=Child(parents[l.joint??""],l.key.Replace('/','_'),V(l.localUnity));
                    var sr=t.gameObject.AddComponent<SpriteRenderer>();sr.sprite=sprites[l.key];sr.sortingOrder=l.order*10;
                }
                return root;
            }
            catch { UnityEngine.Object.DestroyImmediate(root);throw; }
        }
        static Transform CheckChild(Transform parent,string name,Vector3 local)
        {
            var t=parent.Find(name);
            Require(t!=null && t.parent==parent && Vector3.Distance(t.localPosition,local)<0.0001f &&
                Quaternion.Angle(t.localRotation,Quaternion.identity)<0.01f && Vector3.Distance(t.localScale,Vector3.one)<0.0001f,"Transform mismatch "+name);
            return t;
        }
        static void Check(GameObject root,Contract m,Dictionary<string,Sprite> sprites)
        {
            Require(root!=null,"Missing prefab");
            var parents=new Dictionary<string,Transform>{{"",root.transform}};
            foreach(var j in m.joints) parents.Add(j.name,CheckChild(parents[j.parent??""],j.name,V(j.localUnity)));
            foreach(var s in m.sockets) CheckChild(parents[s.parent??""],"Socket_"+s.name,V(s.localUnity));
            foreach(var l in m.sprites)
            {
                var t=CheckChild(parents[l.joint??""],l.key.Replace('/','_'),V(l.localUnity));
                var sr=t.GetComponent<SpriteRenderer>();
                Require(sr!=null && sr.enabled && sr.sprite==sprites[l.key] && sr.sortingOrder==l.order*10 && sr.color==Color.white && sr.sharedMaterial!=null,
                    "Renderer binding/order mismatch "+l.key);
                var a=Array.Find(m.assets,x=>x.key==l.key);
                Vector3 expected=new Vector3((l.origin[0]+a.size[0]*a.pivot[0]-m.width*.5f)/m.ppu,
                    (m.height*.5f-l.origin[1]-a.size[1]*(1-a.pivot[1]))/m.ppu,0);
                Require(Vector3.Distance(t.position-root.transform.position,expected)<0.0002f,"World registration mismatch "+l.key);
            }
            Require(root.GetComponentsInChildren<SpriteRenderer>(true).Length==35 && root.GetComponentsInChildren<Transform>(true).Length==56,"Hierarchy count mismatch");
        }
        [MenuItem("Ahza Kids/M4.1/Validate committed prefab")]
        public static void ValidateCommitted()
        {
            var m=Load();var sprites=Import(m,false);var root=PrefabUtility.LoadPrefabContents(Prefab);
            try{Check(root,m,sprites);}finally{PrefabUtility.UnloadPrefabContents(root);}
            Debug.Log("M4.1 native committed prefab: 47 imported sprites, 35 renderers, 11 joints, 9 sockets PASS");
        }
        public static void ValidateNativeGeneration()
        {
            var m=Load();var sprites=Import(m,false);var root=Construct(m,sprites);
            const string temporary=Root+"/__AdmissionGenerated.prefab";
            Require(!File.Exists(temporary),"Temporary prefab path occupied");
            try
            {
                Check(root,m,sprites);
                Require(PrefabUtility.SaveAsPrefabAsset(root,temporary)!=null,"Native prefab save failed");
                var loaded=PrefabUtility.LoadPrefabContents(temporary);
                try{Check(loaded,m,sprites);}finally{PrefabUtility.UnloadPrefabContents(loaded);}
                Directory.CreateDirectory("Qualification/out");
                File.Copy(temporary,"Qualification/out/NativeGenerated.prefab",true);
            }
            finally{UnityEngine.Object.DestroyImmediate(root);AssetDatabase.DeleteAsset(temporary);}
            Debug.Log("M4.1 native prefab generation and reload PASS");
        }
        [MenuItem("Ahza Kids/M4.1/Rebuild native prefab")]
        public static void Rebuild()
        {
            var m=Load();var sprites=Import(m,true);var root=Construct(m,sprites);
            try{Check(root,m,sprites);Require(PrefabUtility.SaveAsPrefabAsset(root,Prefab)!=null,"Native prefab save failed");}
            finally{UnityEngine.Object.DestroyImmediate(root);}
            AssetDatabase.SaveAssets();ValidateCommitted();
        }
        [MenuItem("Ahza Kids/M4.1/Open preview")]
        public static void Preview()
        {
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var root=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Prefab));
            var camera=new GameObject("Bright Play Camera").AddComponent<Camera>();
            camera.orthographic=true;camera.orthographicSize=4.5f;camera.aspect=16f/9f;
            camera.transform.position=new Vector3(0,0,-10);camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;
            Selection.activeGameObject=root;
        }
        public static void CaptureNative() => CaptureScene(false,false);
        public static void CaptureMotion() => CaptureScene(true,false);
        public static void CaptureGameplay() => CaptureScene(false,true);
        public static void CaptureWash() => CaptureScene(false,true,true);
        public static void CaptureFinish() => CaptureScene(false,true,false,true);
        static void CaptureScene(bool animated,bool gameplay,bool wash=false,bool finish=false)
        {
            ValidateCommitted();
            Require(SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null,"Native render requires a graphics device");
            var scene=EditorSceneManager.NewPreviewScene();
            var root=gameplay?BrightPlayGaragePreview.CreateConfigured(scene):(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Prefab),scene);
            if(gameplay)
            {
                var g=root.GetComponent<AhzaKids.BrightPlayGarage>();Require(g.Initialize(),"Gameplay init failed");
                g.SelectColor(finish?5:0);g.SelectTool(1);
                g.ApplySelectedColor();for(int i=0;i<40;i++)g.AdvanceFeedback(1f/60f);
                Require(g.PaintedPixels==g.PaintCapacity&&g.PaintCapacity>100000&&g.PaintSettled&&g.PaintMaskIntegrity(),"Whole-body finish proof failed");
                g.FlushPaint();if(!finish){g.ReplaceWheels(2);g.SetSticker(1);g.ToggleUpgrade(0);g.ToggleUpgrade(1);}
                for(int i=0;i<(finish?40:6);i++)g.AdvanceFeedback(1f/60f);
                Debug.Log("M4.3 paint pixels "+g.PaintedPixels+", feedback events "+g.FeedbackCount+", particles "+g.ActiveParticles);
            }
            if(wash){var g=root.GetComponent<AhzaKids.BrightPlayGarage>();g.SetMode(AhzaKids.BrightPlayGarage.Department.Wash);Require(g.DirtPixels>1000&&g.DirtMaskIntegrity(),"Wash dirt missing");}
            if(animated)
            {
                var motion=root.AddComponent<AhzaKids.BrightPlayMotion>();
                Require(motion.Initialize(),"Motion initialization failed");
                motion.SetWheelSpeed(180);motion.SetSteering(.8f);motion.React();
                for(int i=0;i<18;i++)motion.Advance(1f/60f);
            }
            var go=new GameObject("Admission camera");UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go,scene);
            var cam=go.AddComponent<Camera>();cam.scene=scene;
            // Preview scenes are deliberately excluded from the default camera scene mask.
            cam.overrideSceneCullingMask=EditorSceneManager.GetSceneCullingMask(scene);
            cam.cullingMask=~0;cam.enabled=false;cam.orthographic=true;cam.orthographicSize=4.5f;cam.aspect=16f/9f;
            cam.transform.position=new Vector3(0,0,-10);cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.black;
            var rt=new RenderTexture(1600,900,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default);var old=RenderTexture.active;
            var tex=new Texture2D(1600,900,TextureFormat.RGBA32,false);
            try
            {
                Require(rt.Create(),"Cannot allocate native render target");
                cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;
                tex.ReadPixels(new Rect(0,0,1600,900),0,0);tex.Apply();
                Directory.CreateDirectory("Qualification/out");File.WriteAllBytes(finish?"Qualification/out/FinishViolet.png":wash?"Qualification/out/WashDirty.png":gameplay?"Qualification/out/GameplayPose.png":animated?"Qualification/out/MotionPose.png":"Qualification/out/UnityRest.png",tex.EncodeToPNG());
                // Fail the Unity test itself for a clear-only/blank capture, while preserving evidence.
                var pixels=tex.GetPixels32();int visible=0;
                foreach(var px in pixels) if(px.r>16 || px.g>16 || px.b>16) visible++;
                Require(visible>pixels.Length*0.9,"Native render is blank or incomplete: "+visible+" visible pixels");
                Debug.Log("M4.1 native raster captured: "+visible+"/"+pixels.Length+" visible pixels, "+SystemInfo.graphicsDeviceType+", "+QualitySettings.activeColorSpace);
                if(wash)
                {
                    var g=root.GetComponent<AhzaKids.BrightPlayGarage>();int count=g.PaintedPixels;
                    for(int y=0;y<211;y+=20)for(int x=0;x<866;x+=20)g.WashStroke(g.PaintPixelWorld(x,y),g.PaintPixelWorld(x,y));
                    g.FlushPaint();for(int i=0;i<60;i++)g.AdvanceFeedback(1f/60f);
                    Require(g.WashComplete&&g.PaintedPixels==count&&g.DirtMaskIntegrity(),"Wash completion proof failed");
                    cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1600,900),0,0);tex.Apply();
                    File.WriteAllBytes("Qualification/out/WashClean.png",tex.EncodeToPNG());
                }
            }
            finally{cam.targetTexture=null;RenderTexture.active=old;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(tex);EditorSceneManager.ClosePreviewScene(scene);}
        }
        [MenuItem("Ahza Kids/M4.1/Capture native reference")]
        public static void CaptureMenu()=>CaptureNative();
    }
}
