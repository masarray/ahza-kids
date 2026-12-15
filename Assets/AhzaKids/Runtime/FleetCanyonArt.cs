using UnityEngine;
namespace AhzaKids
{
    // The registered RGBA cap owns asphalt, aggregate, earth and rock in one raster.
    // Its measured contact edge is anchored to the canonical course; physics is unchanged.
    sealed class FleetCanyonArt
    {
        const string Path="AhzaWorldV2/TerrainV13/";
        readonly SpriteRenderer left,right,valley,ramp,panorama;
        float panoramaBlend; Color sceneTint=Color.white;
        readonly Sprite capArt,rampCrop;
        // Raster and course share the measured near-deck rail registration.
        readonly Material valleyMaterial,capMaterial;
        public GameObject Root{get;}
        FleetCanyonArt(Transform parent,Sprite cap,Sprite valleySprite,Sprite rampSprite,Sprite panoramaSprite,Shader depth)
        {
            Root=new GameObject("Canyon CGI layers");Root.transform.SetParent(parent,false);
            // Source back/front road edges y=220/360 (top origin); ground datum y=312.
            // Measured outer alpha edge at ground datum x=1039.
            capArt=Sprite.Create(cap.texture,new Rect(0,0,1536,1024),new Vector2(1039f/1536,712f/1024),100,0,SpriteMeshType.FullRect);
            // Keep the actual transparent deck and trusses; register the near driving edge, not the image bounds.
            rampCrop=Sprite.Create(rampSprite.texture,new Rect(0,192,1536,480),new Vector2(FleetCanyonCourse.RampEntryX/1536f,(672f-FleetCanyonCourse.RampEntryY)/480f),100,0,SpriteMeshType.FullRect);
            valley=Layer("CGI valley depth",valleySprite,-75);
            panorama=Layer("Continuous alpine canyon panorama",panoramaSprite,-74);
            panorama.transform.localScale=Vector3.one*(20f/panoramaSprite.bounds.size.x);
            left=Layer("CGI left cliff",capArt,-67);
            right=Layer("CGI right cliff",capArt,-67);right.flipX=true;
            ramp=Layer("CGI independent jump ramp",rampCrop,-19);
            // 140 source pixels map to the 1.60 world-unit road depth.
            float capScale=160f/140f;
            left.transform.localScale=right.transform.localScale=new Vector3(capScale,capScale,1);
            valley.transform.localScale=new Vector3(12.5f/valleySprite.bounds.size.x,6.2f/valleySprite.bounds.size.y,1);
            ramp.transform.localScale=new Vector3((FleetCanyonCourse.Lip-FleetCanyonCourse.RampStart)*100f/(FleetCanyonCourse.RampLipX-FleetCanyonCourse.RampEntryX),FleetCanyonCourse.RampRise*100f/(FleetCanyonCourse.RampEntryY-FleetCanyonCourse.RampLipY),1);
            valleyMaterial=new Material(depth){name="Canyon valley raster / soft alpha"};
            valleyMaterial.SetFloat("_Radius",.5f);valleyMaterial.SetFloat("_CanyonValleyFade",1);
            valley.sharedMaterial=valleyMaterial;
            capMaterial=new Material(depth){name="CGI integrated road cap / approach blend"};
            capMaterial.SetFloat("_Radius",0);capMaterial.SetFloat("_CanyonCapFade",1);
            left.sharedMaterial=right.sharedMaterial=capMaterial;
            Root.SetActive(false);
        }
        SpriteRenderer Layer(string name,Sprite sprite,int order){
            var g=new GameObject(name);g.transform.SetParent(Root.transform,false);
            var sr=g.AddComponent<SpriteRenderer>();sr.sprite=sprite;sr.sortingOrder=order;return sr;
        }
        public static FleetCanyonArt Create(Transform parent){
            var cap=Resources.Load<Sprite>(Path+"canyon-road-cliff-cap");
            var valley=Resources.Load<Sprite>(Path+"canyon-valley");
            var ramp=Resources.Load<Sprite>(Path+"canyon-launch-ramp-3d");
            var panorama=Resources.Load<Sprite>(Path+"canyon-panorama-v16");
            var depth=Resources.Load<Shader>("AhzaWorldV2/SceneryDepth");
            if(!cap||cap.texture.width!=1536||cap.texture.height!=1024||!valley||valley.texture.width!=1024||valley.texture.height!=683||!ramp||ramp.texture.width!=1536||ramp.texture.height!=864||!depth||!depth.isSupported)return null;
            if(!panorama||panorama.texture.width!=768||panorama.texture.height!=512)return null;
            return new FleetCanyonArt(parent,cap,valley,ramp,panorama,depth);
        }
        public void Update(bool mountain,float distance,float rideX,float ground){
            float origin=rideX-distance;
            panoramaBlend=mountain?FleetCanyonCourse.PanoramaBlend(distance):0;
            bool banks=mountain&&origin+FleetCanyonCourse.Landing+5f>-8.5f&&origin+FleetCanyonCourse.RampStart-5f<8.5f;
            bool visible=banks||panoramaBlend>.001f;
            if(Root.activeSelf!=visible)Root.SetActive(visible);
            if(!visible)return;
            left.enabled=right.enabled=ramp.enabled=valley.enabled=banks;
            panorama.enabled=panoramaBlend>.001f;
            panorama.transform.localPosition=new Vector3(Mathf.Clamp((FleetCanyonCourse.Center-distance)*.08f,-1.8f,1.8f),-FleetCanyonCourse.FrameLift(3,distance),0);
            ApplyTint();
            left.transform.localPosition=new Vector3(origin+FleetCanyonCourse.Lip,ground,0);
            right.transform.localPosition=new Vector3(origin+FleetCanyonCourse.Landing,ground,0);
            valley.transform.localPosition=new Vector3(origin+(FleetCanyonCourse.Lip+FleetCanyonCourse.Landing)*.5f,ground-1.70f,0);
            ramp.transform.localPosition=new Vector3(origin+FleetCanyonCourse.RampStart,ground,0);
        }
        public void SetTint(Color tone){sceneTint=tone;ApplyTint();}
        void ApplyTint(){left.color=right.color=ramp.color=sceneTint;valley.color=new Color(sceneTint.r,sceneTint.g,sceneTint.b,1-panoramaBlend);panorama.color=new Color(sceneTint.r,sceneTint.g,sceneTint.b,panoramaBlend);}
        public void Dispose(){
            BrightPlayPaint.Release(capArt);BrightPlayPaint.Release(rampCrop);BrightPlayPaint.Release(valleyMaterial);BrightPlayPaint.Release(capMaterial);
        }
    }
}
