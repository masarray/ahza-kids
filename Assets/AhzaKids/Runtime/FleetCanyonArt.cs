using UnityEngine;
namespace AhzaKids
{
    // The authored CGI layers contain no sky or baked road. One course coordinate
    // registers both cliff lips, the independent ramp and the distant valley.
    sealed class FleetCanyonArt
    {
        const string Path="AhzaWorldV2/TerrainV13/";
        readonly SpriteRenderer left,right,valley,ramp;
        readonly Sprite leftCrop,rightCrop,rampCrop;
        readonly Material valleyMaterial;
        public GameObject Root{get;}
        FleetCanyonArt(Transform parent,Sprite banks,Sprite valleySprite,Sprite rampSprite,Shader depth)
        {
            Root=new GameObject("Canyon CGI layers");Root.transform.SetParent(parent,false);
            leftCrop=Sprite.Create(banks.texture,new Rect(0,0,650,800),new Vector2(640f/650,760f/800),100,0,SpriteMeshType.FullRect);
            rightCrop=Sprite.Create(banks.texture,new Rect(880,0,656,800),new Vector2(8f/656,760f/800),100,0,SpriteMeshType.FullRect);
            rampCrop=Sprite.Create(rampSprite.texture,new Rect(18,189,985,184),Vector2.zero,100,0,SpriteMeshType.FullRect);
            valley=Layer("CGI valley depth",valleySprite,-75);
            left=Layer("CGI left cliff",leftCrop,-73);
            right=Layer("CGI right cliff",rightCrop,-73);
            ramp=Layer("CGI independent jump ramp",rampCrop,-19);
            left.transform.localScale=right.transform.localScale=new Vector3(.65f,.65f,1);
            valley.transform.localScale=new Vector3(8.1f/valleySprite.bounds.size.x,5.5f/valleySprite.bounds.size.y,1);
            ramp.transform.localScale=new Vector3((FleetCanyonCourse.Lip-FleetCanyonCourse.RampStart)/rampCrop.bounds.size.x,(FleetCanyonCourse.RampRise+.06f)/rampCrop.bounds.size.y,1);
            valleyMaterial=new Material(depth){name="Canyon valley raster / soft alpha"};
            valleyMaterial.SetFloat("_Radius",.5f);valleyMaterial.SetFloat("_CanyonValleyFade",1);
            valley.sharedMaterial=valleyMaterial;
            Root.SetActive(false);
        }
        SpriteRenderer Layer(string name,Sprite sprite,int order){
            var g=new GameObject(name);g.transform.SetParent(Root.transform,false);
            var sr=g.AddComponent<SpriteRenderer>();sr.sprite=sprite;sr.sortingOrder=order;return sr;
        }
        public static FleetCanyonArt Create(Transform parent){
            var banks=Resources.Load<Sprite>(Path+"canyon-cliff-banks");
            var valley=Resources.Load<Sprite>(Path+"canyon-valley");
            var ramp=Resources.Load<Sprite>(Path+"canyon-launch-ramp");
            var depth=Resources.Load<Shader>("AhzaWorldV2/SceneryDepth");
            if(!banks||banks.texture.width!=1536||banks.texture.height!=1024||!valley||valley.texture.width!=1024||valley.texture.height!=683||!ramp||ramp.texture.width!=1024||ramp.texture.height!=576||!depth||!depth.isSupported)return null;
            return new FleetCanyonArt(parent,banks,valley,ramp,depth);
        }
        public void Update(bool mountain,float distance,float rideX,float ground){
            float origin=rideX-distance;
            bool visible=mountain&&origin+FleetCanyonCourse.Landing+4.4f>-8.5f&&origin+FleetCanyonCourse.RampStart-4.4f<8.5f;
            if(Root.activeSelf!=visible)Root.SetActive(visible);
            if(!visible)return;
            left.transform.localPosition=new Vector3(origin+FleetCanyonCourse.Lip,ground-.50f,0);
            right.transform.localPosition=new Vector3(origin+FleetCanyonCourse.Landing,ground-.50f,0);
            valley.transform.localPosition=new Vector3(origin+(FleetCanyonCourse.Lip+FleetCanyonCourse.Landing)*.5f,ground-1.35f,0);
            ramp.transform.localPosition=new Vector3(origin+FleetCanyonCourse.RampStart,ground-.06f,0);
        }
        public void Dispose(){
            BrightPlayPaint.Release(leftCrop);BrightPlayPaint.Release(rightCrop);BrightPlayPaint.Release(rampCrop);BrightPlayPaint.Release(valleyMaterial);
        }
    }
}
