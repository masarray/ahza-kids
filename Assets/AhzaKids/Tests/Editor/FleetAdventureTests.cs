using AhzaKids;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.IO;
public sealed partial class BrightPlayAdmissionTests
{
    [Test] public void FleetMusicRotatesAllDistinctMastersAndSkipsUnavailable()
    {
        var type=typeof(FleetAdventure).Assembly.GetType("AhzaKids.FleetAudio",true);
        var next=type.GetMethod("NextTrack",System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Static);
        var end=type.GetMethod("NearEnd",System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Static);
        int Step(int index,int mask)=>(int)next.Invoke(null,new object[]{index,mask});
        for(int start=0;start<5;start++){
            int current=start,seen=0;
            for(int i=0;i<5;i++){Assert.That(seen&(1<<current),Is.Zero);seen|=1<<current;current=Step(current,31);}
            Assert.That(seen,Is.EqualTo(31));Assert.That(current,Is.EqualTo(start));
        }
        Assert.That(Step(0,0b10101),Is.EqualTo(2));Assert.That(Step(4,0b10101),Is.EqualTo(0));
        Assert.That(Step(2,4),Is.EqualTo(2));Assert.That(Step(2,0),Is.EqualTo(-1));
        bool Near(int position)=>(bool)end.Invoke(null,new object[]{position,48000,48000});
        Assert.That(Near(0),Is.False);Assert.That(Near(30000),Is.True);
    }
    [Test] public void FleetStartupVisibilityAndPointerNavigation()
    {
        var a=AhzaKids.Editor.FleetAdventurePreview.CreateConfigured(SceneManager.GetActiveScene());
        var rt=new RenderTexture(1600,900,24);
        try{
            Assert.That(a.Initialize(),Is.True);Assert.That(a.StartupReady&&a.SelectScreenReady()&&a.StickerClippingActive,Is.True);
            Assert.That(a.transform.Find("Fleet Garage/Platform"),Is.Null,"No floating yellow platform");
            Assert.That(a.transform.Find("Fleet Garage/Colorful workshop backdrop").GetComponent<SpriteRenderer>().enabled,Is.True);
            Assert.That(a.transform.Find("Showroom vehicle nameplate").GetComponent<SpriteRenderer>().enabled,Is.True);
            Assert.That(a.Fleet.PremiumGroundShadowActive,Is.True);
            var cam=a.GetComponentInChildren<Camera>();cam.targetTexture=rt;cam.rect=new Rect(0,0,1,1);cam.aspect=16f/9;
            var press=typeof(FleetAdventure).GetMethod("Press",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
            void Click(string name){var b=a.transform.Find(name);Assert.That(b,Is.Not.Null);Assert.That(b.GetComponent<SpriteRenderer>().enabled,Is.True);Assert.That((bool)press.Invoke(a,new object[]{(Vector2)cam.WorldToScreenPoint(b.position)}),Is.True);a.Advance(.1f);}
            Click("Next car");Assert.That(a.Fleet.SelectedIndex,Is.EqualTo(1));
            Click("Next");Assert.That(a.Mode,Is.EqualTo(FleetAdventure.Stage.Garage));
            Click("Hias sopir");Assert.That(a.Mode,Is.EqualTo(FleetAdventure.Stage.Wardrobe));
            Bounds BoundsOf(string name){var t=a.transform.Find(name);Assert.That(t,Is.Not.Null);return t.GetComponent<SpriteRenderer>().bounds;}
            var kitten=BoundsOf("Kitten");var musang=BoundsOf("Musang");
            Assert.That(kitten.Intersects(musang),Is.False);
            foreach(var name in new[]{"Home","Judul kegiatan","Selesai"}){
                var bounds=BoundsOf(name);
                Assert.That(kitten.Intersects(bounds)||musang.Intersects(bounds),Is.False,"Character portrait overlaps "+name);
            }
            Click("Musang");Assert.That(a.CharacterChoice,Is.EqualTo(1));Assert.That(a.DriverOutfitMatches,Is.True);
            Click("Kitten");Assert.That(a.CharacterChoice,Is.Zero);Click("Selesai");Assert.That(a.Mode,Is.EqualTo(FleetAdventure.Stage.Garage));
            Click("Jalan lagi");Assert.That(a.Mode,Is.EqualTo(FleetAdventure.Stage.WorldSelect));
            Click("Destination 0");Assert.That(a.Mode,Is.EqualTo(FleetAdventure.Stage.Ride));
            Click("Garasi");Assert.That(a.Mode,Is.EqualTo(FleetAdventure.Stage.Garage));
        }finally{Object.DestroyImmediate(a.gameObject);rt.Release();Object.DestroyImmediate(rt);}
    }
    [Test] public void LivingCharacterAndGardenVehicleTouch()
    {
        var a=AhzaKids.Editor.FleetAdventurePreview.CreateConfigured(SceneManager.GetActiveScene());
        var rt=new RenderTexture(1600,900,24);
        try{
            Assert.That(a.Initialize(),Is.True);Assert.That(a.CharacterExpressionsAvailable,Is.True);
            var cam=a.GetComponentInChildren<Camera>();cam.targetTexture=rt;cam.rect=new Rect(0,0,1,1);cam.aspect=16f/9;
            var press=typeof(FleetAdventure).GetMethod("Press",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
            bool Tap(Vector3 p)=>(bool)press.Invoke(a,new object[]{(Vector2)cam.WorldToScreenPoint(p)});
            a.Next();a.OpenWardrobe();a.Advance(.1f);
            SpriteRenderer actor=null;foreach(var sr in a.GetComponentsInChildren<SpriteRenderer>(true))if(sr.name=="Complete standing look"){actor=sr;break;}Assert.That(actor,Is.Not.Null);
            Assert.That(Tap(actor.bounds.center),Is.True);Assert.That(a.CharacterReacting,Is.True);
            Assert.That(a.CharacterTouchEvents,Is.EqualTo(1));Assert.That(a.DriverOutfitMatches,Is.True);
            a.Advance(.1f);a.Advance(.1f);Assert.That(actor.sprite.name,Is.EqualTo("look-0-0-standing-smile"));
            for(int i=0;i<8;i++)a.Advance(.1f);
            Assert.That(a.CharacterReacting,Is.False);Assert.That(a.DriverOutfitMatches,Is.True);
            bool blink=false;for(int i=0;i<90;i++){a.Advance(.05f);if(a.StandingBlink){blink=true;Assert.That(actor.sprite.name,Is.EqualTo("look-0-0-standing-blink"));Assert.That(a.DriverOutfitMatches,Is.True);break;}}
            Assert.That(blink,Is.True);a.Next();a.Next();Assert.That(a.ChooseWorld(0),Is.True);
            blink=false;for(int i=0;i<90;i++){a.Advance(.05f);if(a.DriverBlink){blink=true;Assert.That(a.DriverOutfitMatches,Is.True);break;}}Assert.That(blink,Is.True);
            var tree=a.transform.Find("Driving World/Strip 1 A/Pangkal pohon 2/Pohon").GetComponent<SpriteRenderer>();
            var point=tree.bounds.center;double distance=a.Distance;int coins=a.Coins;
            Assert.That(Tap(point),Is.True);Assert.That(a.SceneryTouchEvents,Is.EqualTo(1));Assert.That(a.GardenWaterActive,Is.False);
            a.Advance(.1f);cam.Render();Assert.That(a.Distance,Is.EqualTo(distance));Assert.That(a.Coins,Is.EqualTo(coins));
            a.Enter(FleetAdventure.Stage.Garage);int fire=-1;
            for(int i=0;i<a.Fleet.Count;i++)if(a.Fleet.VehicleIdAt(i)=="fire")fire=i;
            Assert.That(fire,Is.GreaterThanOrEqualTo(0));Assert.That(a.SelectVehicle(fire),Is.True);
            a.Next();Assert.That(a.ChooseWorld(0),Is.True);
            Assert.That(Tap(tree.bounds.center),Is.True);Assert.That(a.GardenWaterActive,Is.True);
            a.Advance(.1f);Assert.That(a.GardenWaterDrops,Is.InRange(1,8));cam.Render();
            for(int i=0;i<10;i++)a.Advance(.1f);
            Assert.That(a.GardenWaterActive,Is.False);Assert.That(a.GardenWaterDrops,Is.Zero);Assert.That(a.WateredTreeCount,Is.EqualTo(1));
            Assert.That(Tap(tree.bounds.center),Is.True);
            for(int i=0;i<11;i++)a.Advance(.1f);
            Assert.That(a.WateredTreeCount,Is.EqualTo(1),"Watering the same tree has no repeated reward");
            Assert.That(Tap(tree.bounds.center),Is.True);a.Enter(FleetAdventure.Stage.Garage);
            Assert.That(a.GardenWaterActive,Is.False);Assert.That(a.GardenWaterDrops,Is.Zero);
            Assert.That(a.DriverOutfitMatches,Is.True);
            // Real touch path: discover the reachable fire, stop and extinguish once.
            a.Next();Assert.That(a.ChooseWorld(0),Is.True);
            a.SetRunning(true);
            // Drive into the overlapping wash approach (18 - 12) and fire reach (12 +/- 7).
            // The actual Android regression was a modal offer blocking the visible rescue action.
            for(int i=0;i<500&&a.RegionDistanceTravelled<7f;i++)a.Advance(.02f);
            Assert.That(a.NearbyPlaceId,Is.EqualTo("wash"));
            Assert.That(a.InvitationId,Is.Empty,"Optional wash must yield to the nearby fire");
            a.SetRunning(false);for(int i=0;i<120;i++)a.Advance(.02f);
            Assert.That(a.FireEncounterVisible,Is.True);
            Assert.That(a.NearbyPlaceId,Is.EqualTo("wash"));
            Assert.That(a.InvitationId,Is.Empty);
            var hint=a.transform.Find("Garden activity hint").GetComponent<SpriteRenderer>();
            Assert.That(hint.enabled,Is.True);
            Assert.That(Tap(hint.bounds.center),Is.True);Assert.That(a.GardenWaterActive,Is.True);
            for(int i=0;i<12;i++)a.Advance(.1f);
            Assert.That(a.FireExtinguishedCount,Is.EqualTo(1));Assert.That(a.FireEncounterVisible,Is.False);
            Assert.That(a.GardenWaterActive,Is.False);
            a.SetRunning(true);
            for(int i=0;i<100&&a.InvitationId=="";
                i++)a.Advance(.02f);
            Assert.That(a.InvitationId,Is.EqualTo("wash"),"The deferred optional stop returns after rescue");
            Assert.That(a.RespondToInvitation(false),Is.True);
            a.Advance(.02f);Assert.That(a.InvitationId,Is.Empty);
            a.SetRunning(false);
            var hole=a.transform.Find("Driving World/Jalan berlubang 0").GetComponent<SpriteRenderer>();
            var lip=a.transform.Find("Driving World/Pothole foreground 0").GetComponent<SpriteRenderer>();
            Assert.That(lip.transform.position,Is.EqualTo(hole.transform.position));
            Assert.That(lip.transform.localScale,Is.EqualTo(hole.transform.localScale));
            Assert.That(lip.sortingOrder,Is.GreaterThan(a.Fleet.FrontWheel.GetComponent<SpriteRenderer>().sortingOrder));
            Assert.That(lip.sortingOrder,Is.LessThan(a.Fleet.Body.sortingOrder));
            cam.Render();
        }finally{Object.DestroyImmediate(a.gameObject);rt.Release();Object.DestroyImmediate(rt);}
    }
    [Test] public void CityBoutiqueReverseAndCabinRegistration()
    {
        var a=AhzaKids.Editor.FleetAdventurePreview.CreateConfigured(SceneManager.GetActiveScene());
        try{
            Assert.That(a.Initialize(),Is.True);
            for(int i=0;i<a.Fleet.Count;i++){
                Assert.That(a.SelectVehicle(i),Is.True);Assert.That(a.DriverCabinMasked,Is.True);
                Assert.That(a.Fleet.DriverAperture.width,Is.GreaterThan(.6f));Assert.That(a.Fleet.DriverWidth,Is.InRange(.45f,a.Fleet.DriverAperture.height*1.55f),"Cabin-constrained character scale");
                Assert.That(a.Fleet.RearWheel.localPosition.y,Is.EqualTo(a.Fleet.WheelRadius).Within(.001f));
                Assert.That(a.Fleet.FrontWheel.localPosition.y,Is.EqualTo(a.Fleet.WheelRadius).Within(.001f));
            }
            a.SelectVehicle(0);a.Next();a.Next();a.ChooseWorld(0);a.SetPedals(1,0);
            for(int i=0;i<1100&&!a.ShopNearby;i++)a.Advance(.02f);
            Assert.That(a.ShopNearby&&a.BoutiqueVisible,Is.True,"Village has its own boutique");
            a.Enter(FleetAdventure.Stage.WorldSelect);a.ChooseWorld(1);a.SetPedals(1,0);
            for(int i=0;i<1000&&a.RegionDistanceTravelled<70;i++)a.Advance(.02f);
            Assert.That(a.RegionDistanceTravelled,Is.GreaterThanOrEqualTo(70));Assert.That(a.ShopNearby,Is.False);
            a.SetPedals(0,1);
            for(int i=0;i<250&&!a.Reversing;i++)a.Advance(.02f);
            Assert.That(a.Reversing,Is.True);float before=a.RegionDistanceTravelled;int coins=a.Coins;
            for(int i=0;i<600&&!a.ShopNearby;i++)a.Advance(.02f);
            Assert.That(a.ShopNearby&&a.BoutiqueVisible,Is.True);Assert.That(a.RegionDistanceTravelled,Is.LessThan(before));Assert.That(a.SignedSpeed,Is.LessThan(0));Assert.That(a.Coins,Is.EqualTo(coins));
            Assert.That(a.RequestShopStop(),Is.True);
            for(int i=0;i<300&&a.Mode==FleetAdventure.Stage.Ride;i++)a.Advance(.02f);
            Assert.That(a.Mode,Is.EqualTo(FleetAdventure.Stage.Shop));Assert.That(a.Speed,Is.Zero);
            float stop=a.RegionDistanceTravelled;a.Next();Assert.That(a.RegionDistanceTravelled,Is.EqualTo(stop));Assert.That(a.Reversing,Is.False);
            a.SetPedals(0,1);for(int i=0;i<1500&&a.ActiveRegion==1;i++)a.Advance(.02f);
            Assert.That(a.ActiveRegion,Is.EqualTo(6));Assert.That(a.RouteBlend,Is.GreaterThan(.8f));
        }finally{Object.DestroyImmediate(a.gameObject);}
    }
    [Test] public void AutomaticCarWashCycle()
    {
        var a=AhzaKids.Editor.FleetAdventurePreview.CreateConfigured(SceneManager.GetActiveScene());
        var target=new RenderTexture(1600,900,24);var image=new Texture2D(1600,900,TextureFormat.RGBA32,false);var oldActive=RenderTexture.active;
        try{
            Assert.That(a.Initialize(),Is.True);Assert.That(a.SelectVehicle(0),Is.True);
            a.Next();a.Paint(5);a.CycleWheel();var coat=(Color32)a.Fleet.Body.color;int wheel=a.WheelChoice;
            a.Next();Assert.That(a.ChooseWorld(0),Is.True);a.SetPedals(1,0);
            for(int i=0;i<1600&&a.DirtLoad<.15f;i++)a.Advance(.05f);
            Assert.That(a.Dirty,Is.True,"Actual driving accumulates grime before service");
            a.Enter(FleetAdventure.Stage.WorldSelect);Assert.That(a.OpenMapActivity(0),Is.True);
            for(int i=0;i<500&&a.Mode==FleetAdventure.Stage.Ride;i++)a.Advance(.02f);
            Assert.That(a.ServiceInteriorId,Is.EqualTo("wash"));Assert.That(a.AutoWashAvailable,Is.True);
            var camera=a.GetComponentInChildren<Camera>();camera.targetTexture=target;camera.rect=new Rect(0,0,1,1);camera.aspect=16f/9;
            Directory.CreateDirectory("Qualification/out");
            void Capture(string label){camera.Render();RenderTexture.active=target;image.ReadPixels(new Rect(0,0,1600,900),0,0);image.Apply();File.WriteAllBytes("Qualification/out/V15-"+label+".png",image.EncodeToPNG());}
            var face=a.transform.Find("Automatic wash START").GetComponent<SpriteRenderer>();
            var next=a.transform.Find("Automatic wash Jalan lagi").GetComponent<SpriteRenderer>();
            var green=face.sprite;
            // Physical tire radius must meet the original CGI floor/roller contact datum.
            float radius=a.Fleet.WheelRadius*a.Fleet.transform.lossyScale.y;
            foreach(var tire in new[]{a.Fleet.RearWheel,a.Fleet.FrontWheel})
                Assert.That(tire.position.y-radius,Is.EqualTo(-2.25f).Within(.035f),"Roadside wash tires contact the CGI floor");
            var press=typeof(FleetAdventure).GetMethod("Press",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
            int coins=a.Coins,complete=a.WashCompletions;float dirt=a.DirtLoad,road=a.RegionDistanceTravelled;
            Capture("00-ready");Assert.That((bool)press.Invoke(a,new object[]{(Vector2)camera.WorldToScreenPoint(face.bounds.center)}),Is.True);
            Assert.That(a.AutoWashPhase,Is.EqualTo(1),"Instant pointer-down");Assert.That(a.StartAutomaticWash(),Is.False,"Double tap cannot start another cycle");
            Assert.That(a.SetWashTool(FleetAdventure.WashTool.Rinse),Is.False);
            foreach(var name in new[]{"Spons","Bilas"})foreach(var sr in a.transform.Find(name).GetComponentsInChildren<SpriteRenderer>(true))Assert.That(sr.enabled,Is.False,"No ghost tool shadow after pointer-down");
            Capture("01-pressed");
            int frame=a.AutoWashRollerFrame;for(int i=0;i<20;i++)a.Advance(.05f);
            Assert.That(a.AutoWashRollerVisible,Is.True);Assert.That(a.AutoWashRollerFrame,Is.Not.EqualTo(frame));
            for(int i=0;i<24;i++)a.Advance(.05f);
            Assert.That(a.FoamPixels,Is.GreaterThan(0));Assert.That(a.WashParticles,Is.GreaterThan(0));Assert.That(a.DirtLoad,Is.EqualTo(dirt));Capture("02-soap");
            for(int i=0;i<180&&a.AutoWashPhase!=3;i++)a.Advance(.05f);
            Assert.That(a.AutoWashPhase,Is.EqualTo(3));int foam=a.FoamPixels;Assert.That(foam,Is.GreaterThan(0));
            for(int i=0;i<45;i++)a.Advance(.05f);
            Assert.That(a.FoamPixels,Is.LessThan(foam));Assert.That(a.DirtLoad,Is.LessThan(dirt));Capture("03-rinse");
            for(int i=0;i<180&&a.AutoWashPhase!=5;i++)a.Advance(.05f);
            Assert.That(a.AutoWashPhase,Is.EqualTo(5));for(int i=0;i<12;i++)a.Advance(.05f);
            Assert.That(a.CleanGlints,Is.GreaterThan(4));Capture("04-sparkle");
            for(int i=0;i<80&&a.AutoWashPhase!=6;i++)a.Advance(.05f);
            Assert.That(a.AutoWashPhase,Is.EqualTo(6));Assert.That(a.DirtPixels,Is.Zero);Assert.That(a.FoamPixels,Is.Zero);Assert.That(a.Fleet.WheelDirt,Is.Zero);
            Assert.That(a.AutoWashResidual,Is.Zero,"Both machine passes must cover all registered masks before finish fallback");
            Assert.That(a.WashCompletions,Is.EqualTo(complete+1));Assert.That(a.Coins,Is.EqualTo(coins));Assert.That(a.FoamIntegrity&&a.MudIntegrity,Is.True);
            Assert.That((Color32)a.Fleet.Body.color,Is.EqualTo(coat));Assert.That(a.WheelChoice,Is.EqualTo(wheel));Assert.That(a.AutoWashRollerVisible,Is.False);
            Assert.That(face.sprite,Is.Not.EqualTo(green),"Repeat uses the original amber candy");Assert.That(next.sprite,Is.EqualTo(green));
            Assert.That(face.bounds.max.x,Is.LessThan(next.bounds.min.x));Capture("05-finished");
            Assert.That((bool)press.Invoke(a,new object[]{(Vector2)camera.WorldToScreenPoint(face.bounds.center)}),Is.True,"Repeat uses the actual amber button");
            Assert.That(a.AutoWashPhase,Is.EqualTo(1));Assert.That(face.sprite,Is.EqualTo(green));
            for(int i=0;i<260&&a.AutoWashPhase!=6;i++)a.Advance(.05f);
            Assert.That(a.AutoWashPhase,Is.EqualTo(6));Assert.That(a.AutoWashResidual,Is.Zero);Assert.That(a.WashCompletions,Is.EqualTo(complete+2));Assert.That(a.Coins,Is.EqualTo(coins));
            Assert.That(a.StartAutomaticWash(),Is.True);for(int i=0;i<20;i++)a.Advance(.05f);a.Next();
            Assert.That(a.Mode,Is.EqualTo(FleetAdventure.Stage.Ride));Assert.That(a.AutoWashPhase,Is.Zero);Assert.That(a.AutoWashRollerVisible,Is.False);
            Assert.That(a.RegionDistanceTravelled,Is.EqualTo(road));Assert.That(a.Coins,Is.EqualTo(coins));
        }finally{RenderTexture.active=oldActive;Object.DestroyImmediate(a.gameObject);target.Release();Object.DestroyImmediate(target);Object.DestroyImmediate(image);}
    }
    [Test] public void RoadsideServicesRoundTrip()
    {
        var a=AhzaKids.Editor.FleetAdventurePreview.CreateConfigured(SceneManager.GetActiveScene());
        try{
            Assert.That(a.Initialize(),Is.True);
            a.SelectVehicle(0);a.Enter(FleetAdventure.Stage.WorldSelect);Assert.That(a.ChooseWorld(1),Is.True);
            void CaptureV14(string name){
                var camera=a.GetComponentInChildren<Camera>();var target=new RenderTexture(1600,900,24);var image=new Texture2D(1600,900,TextureFormat.RGBA32,false);
                var oldTarget=camera.targetTexture;var oldActive=RenderTexture.active;var oldRect=camera.rect;float oldAspect=camera.aspect;
                try{camera.targetTexture=target;camera.rect=new Rect(0,0,1,1);camera.aspect=16f/9;camera.Render();RenderTexture.active=target;image.ReadPixels(new Rect(0,0,1600,900),0,0);image.Apply();Directory.CreateDirectory("Qualification/out");File.WriteAllBytes("Qualification/out/V14-"+name+".png",image.EncodeToPNG());}
                finally{camera.targetTexture=oldTarget;camera.rect=oldRect;camera.aspect=oldAspect;RenderTexture.active=oldActive;target.Release();Object.DestroyImmediate(target);Object.DestroyImmediate(image);}
            }
            void TapInvitation(bool yes){
                var camera=a.GetComponentInChildren<Camera>();var target=new RenderTexture(1600,900,24);
                var oldTarget=camera.targetTexture;var oldRect=camera.rect;float oldAspect=camera.aspect;
                try{
                    camera.targetTexture=target;camera.rect=new Rect(0,0,1,1);camera.aspect=16f/9;
                    var face=a.transform.Find(yes?"Invitation yes":"Invitation no").GetComponent<SpriteRenderer>();
                    Assert.That(face.enabled,Is.True);Assert.That(face.sprite.texture.width,Is.EqualTo(440));
                    var press=typeof(FleetAdventure).GetMethod("Press",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
                    Assert.That((bool)press.Invoke(a,new object[]{(Vector2)camera.WorldToScreenPoint(face.bounds.center)}),Is.True);
                    Assert.That(a.InvitationId,Is.Empty,"Choice commits synchronously on pointer down");
                    var echo=a.transform.Find("Invitation tactile feedback").GetComponent<SpriteRenderer>();
                    Assert.That(echo.enabled,Is.True);Assert.That(echo.sprite,Is.SameAs(face.sprite));
                    Assert.That(echo.transform.localScale.y,Is.LessThan(face.transform.localScale.y));
                    Assert.That(a.RespondToInvitation(yes),Is.False,"No double action from the visual echo");
                }finally{camera.targetTexture=oldTarget;camera.rect=oldRect;camera.aspect=oldAspect;target.Release();Object.DestroyImmediate(target);}
            }
            void Visit(string id,FleetAdventure.Stage stage){
                a.SetPedals(1,0);
                for(int i=0;i<2200&&a.NearbyPlaceId!=id;i++)a.Advance(.02f);
                Assert.That(a.NearbyPlaceId,Is.EqualTo(id),"Destination must be reachable by driving");
                Assert.That(a.VisibleDestinationBeacons,Is.GreaterThan(0),"A nearby storefront has a visible radiant beacon");
                Assert.That(a.InvitationId,Is.EqualTo(id));CaptureV14("Invitation-"+id);
                if(id=="wash"){TapInvitation(false);CaptureV14("Candy-pressed-no");a.Advance(.02f);Assert.That(a.InvitationId,Is.Empty,"Decline must not spam on the same encounter");Assert.That(a.RequestNearbyPlaceStop(),Is.True);}
                else {TapInvitation(true);if(id=="boutique")CaptureV14("Candy-pressed-yes");}
                for(int i=0;i<400&&a.Mode==FleetAdventure.Stage.Ride;i++)a.Advance(.02f);
                Assert.That(a.Mode,Is.EqualTo(stage));Assert.That(a.Speed,Is.Zero);
                a.Advance(.1f);a.Advance(.1f);Assert.That(a.transform.Find("Invitation tactile feedback").GetComponent<SpriteRenderer>().enabled,Is.False,"Press echo is bounded");
                if(id!="boutique")Assert.That(a.ServiceInteriorId,Is.EqualTo(id),"Roadside service opens its own CGI interior");
            }
            void Resume(){
                float position=a.RegionDistanceTravelled;int region=a.ActiveRegion;
                a.Next();Assert.That(a.Mode,Is.EqualTo(FleetAdventure.Stage.Ride));
                Assert.That(a.RegionDistanceTravelled,Is.EqualTo(position));Assert.That(a.ActiveRegion,Is.EqualTo(region));
            }
            Visit("wash",FleetAdventure.Stage.Wash);Assert.That(a.ActiveVisitId,Is.EqualTo("wash"));Resume();Assert.That(a.ServiceInteriorId,Is.Empty);
            Visit("boutique",FleetAdventure.Stage.Shop);
            void CheckCatalogDepth(int first,int count){
                for(int i=0;i<12;i++){
                    var card=a.transform.Find("Complete outfit "+i).GetComponent<SpriteRenderer>();
                    var shadow=card.transform.Find(card.name+" depth shadow").GetComponent<SpriteRenderer>();
                    bool shown=i>=first&&i<first+count;
                    Assert.That(card.enabled,Is.EqualTo(shown));
                    Assert.That(shadow.enabled,Is.EqualTo(shown),"Hidden outfit cannot leave a depth silhouette");
                    if(shown)Assert.That(shadow.sprite,Is.SameAs(card.sprite),"Depth follows the current character artwork immediately");
                }
            }
            CheckCatalogDepth(0,a.VisibleLookCount);
            Assert.That(a.LookPageCount,Is.EqualTo(3));
            Assert.That(a.ChangeLookPage(),Is.True);Assert.That(a.VisibleLookCount,Is.EqualTo(4));CheckCatalogDepth(4,4);
            Assert.That(a.ChangeLookPage(),Is.True);CheckCatalogDepth(8,4);CaptureV14("Kitten-fashion-page3");
            Assert.That(a.ChooseCharacter(1),Is.True);CheckCatalogDepth(8,4);CaptureV14("Musang-fashion-page3");
            Assert.That(a.ChooseCharacter(0),Is.True);
            Assert.That(a.ChangeLookPage(),Is.True);CheckCatalogDepth(0,a.VisibleLookCount);
            Assert.That(a.ChangeLookPage(),Is.True);CheckCatalogDepth(4,4);int purchaseBalance=a.Coins;
            Assert.That(a.SelectLook(4),Is.True);Assert.That(a.Coins,Is.EqualTo(purchaseBalance-4));Assert.That(a.SelectLook(4),Is.True);Assert.That(a.Coins,Is.EqualTo(purchaseBalance-4));Assert.That(a.DriverOutfitMatches,Is.True);CaptureV14("Kitten-collection");
            Assert.That(a.ChooseCharacter(1),Is.True);CheckCatalogDepth(4,4);Assert.That(a.SelectLook(5),Is.True);Assert.That(a.Coins,Is.EqualTo(purchaseBalance-9));Assert.That(a.DriverOutfitMatches,Is.True);CaptureV14("Musang-collection");
            Assert.That(a.ChangeLookPage(),Is.True);CheckCatalogDepth(8,4);Assert.That(a.SelectLook(11),Is.True);Assert.That(a.Coins,Is.EqualTo(purchaseBalance-11));Assert.That(a.SelectLook(11),Is.True);Assert.That(a.Coins,Is.EqualTo(purchaseBalance-11));Assert.That(a.DriverOutfitMatches,Is.True);CaptureV14("Musang-fashion-purchase");
            Assert.That(a.ChooseCharacter(0),Is.True);Assert.That(a.SelectLook(4),Is.True);Resume();Assert.That(a.LookChoice,Is.EqualTo(4));Assert.That(a.DriverOutfitMatches,Is.True);CaptureV14("Kitten-ride");
            Visit("workshop",FleetAdventure.Stage.Garage);Assert.That(a.ActiveVisitId,Is.EqualTo("workshop"));
            a.Paint(3);Assert.That(a.SelectWheel(2),Is.True);Resume();
            Assert.That(a.WheelChoice,Is.EqualTo(2));
            Visit("dealer",FleetAdventure.Stage.Select);Assert.That(a.ActiveVisitId,Is.EqualTo("dealer"));
            Assert.That(a.SelectVehicle(1),Is.True);Resume();Assert.That(a.Fleet.SelectedIndex,Is.EqualTo(1));
            a.Enter(FleetAdventure.Stage.Select);Assert.That(a.SelectVehicle(0),Is.True);Assert.That(a.WheelChoice,Is.EqualTo(2));string collectionSave=a.CaptureCustomization();Assert.That(a.RestoreCustomization(collectionSave),Is.True);Assert.That(a.OwnsLook(0,4)&&a.OwnsLook(1,5)&&a.OwnsLook(1,11),Is.True);Assert.That(a.LookChoice,Is.EqualTo(4));
            // Discovery must not require finding a city storefront first.
            string[] ids={"wash","boutique","workshop","dealer"};
            FleetAdventure.Stage[] stages={FleetAdventure.Stage.Wash,FleetAdventure.Stage.Shop,FleetAdventure.Stage.Garage,FleetAdventure.Stage.Select};
            for(int i=0;i<ids.Length;i++){
                int balance=a.Coins;double driven=a.Distance;
                a.Enter(FleetAdventure.Stage.WorldSelect);Assert.That(a.OpenMapActivity(i),Is.True);
                Assert.That(a.Mode,Is.EqualTo(stages[i]));Assert.That(a.Coins,Is.EqualTo(balance));Assert.That(a.Distance,Is.EqualTo(driven));
                if(i!=1)Assert.That(a.ServiceInteriorId,Is.EqualTo(ids[i]));Resume();
            }
            a.Enter(FleetAdventure.Stage.WorldSelect);Assert.That(a.OpenMapActivity(4),Is.True);
            Assert.That(a.ActiveRegion,Is.EqualTo(3));Assert.That(a.RegionDistanceTravelled,Is.EqualTo(FleetCanyonCourse.Checkpoint).Within(.01f));Assert.That(a.CanyonVisible,Is.True);
        }finally{Object.DestroyImmediate(a.gameObject);}
    }
    [Test] public void RegionalStopsAndContinuousCanyon()
    {
        var a=AhzaKids.Editor.FleetAdventurePreview.CreateConfigured(SceneManager.GetActiveScene());
        var rt=new RenderTexture(1600,900,24);var tex=new Texture2D(1600,900,TextureFormat.RGBA32,false);var previous=RenderTexture.active;
        try{
            Assert.That(a.Initialize(),Is.True);
            var cam=a.GetComponentInChildren<Camera>();cam.targetTexture=rt;cam.rect=new Rect(0,0,1,1);cam.aspect=16f/9;
            Directory.CreateDirectory("Qualification/out");
            void Capture(string n){cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1600,900),0,0);tex.Apply();File.WriteAllBytes("Qualification/out/V13-"+n+".png",tex.EncodeToPNG());}
            Assert.That(a.TexturedTerrainActive,Is.True);
            Assert.That(FleetCanyonCourse.Surface(FleetCanyonCourse.Landing),Is.Zero);
            Assert.That(FleetCanyonCourse.Surface(FleetCanyonCourse.End),Is.Zero);
            Assert.That(FleetCanyonCourse.Surface(FleetCanyonCourse.Start),Is.Zero);
            Assert.That(FleetCanyonCourse.Surface(FleetCanyonCourse.RampStart),Is.EqualTo(FleetCanyonCourse.RoadDatum));
            Assert.That(FleetCanyonCourse.Surface(FleetCanyonCourse.Landing+.5f),Is.EqualTo(FleetCanyonCourse.RoadDatum));
            Assert.That(FleetCanyonCourse.Supported((FleetCanyonCourse.Lip+FleetCanyonCourse.Landing)*.5f),Is.False);
            for(int region=0;region<7;region++){
                Assert.That(FleetAdventure.DestinationCount(region,0),Is.EqualTo(2));
                Assert.That(FleetAdventure.DestinationCount(region,1),Is.EqualTo(1));
                Assert.That(FleetAdventure.DestinationCount(region,2),Is.EqualTo(region<=1?1:0));
                Assert.That(FleetAdventure.DestinationCount(region,3),Is.EqualTo(region<=1?1:0));
                a.Enter(FleetAdventure.Stage.WorldSelect);Assert.That(a.ChooseWorld(region),Is.True);Capture("Biome-"+region);
                a.Enter(FleetAdventure.Stage.WorldSelect);Assert.That(a.OpenMapActivity(1),Is.True);
                Assert.That(a.Mode,Is.EqualTo(FleetAdventure.Stage.Shop));Assert.That(a.ActiveRegion,Is.EqualTo(region));
                if(region==0){Assert.That(a.VisibleLookCount,Is.EqualTo(3));Assert.That(a.SelectLook(3),Is.False);}
                if(region==4){
                    Assert.That(a.RegionalBoutiqueName,Is.EqualTo("Baju musim dingin"));Assert.That(a.VisibleLookCount,Is.EqualTo(4));
                    for(int c=0;c<2;c++){
                        Assert.That(a.ChooseCharacter(c),Is.True);int balance=a.Coins;
                        Assert.That(a.SelectLook(3),Is.True);Assert.That(a.Coins,Is.EqualTo(balance-6));Assert.That(a.OwnsLook(c,3),Is.True);
                        Assert.That(a.DriverOutfitMatches,Is.True);Capture("Winter-shop-"+c);
                    }
                }
                a.Next();Assert.That(a.ActiveRegion,Is.EqualTo(region));Assert.That(a.Mode,Is.EqualTo(FleetAdventure.Stage.Ride));if(region==4){Assert.That(a.DriverOutfitMatches,Is.True);Capture("Winter-ride");}
                a.Enter(FleetAdventure.Stage.WorldSelect);Assert.That(a.OpenMapActivity(0),Is.True);
                Assert.That(a.ActiveRegion,Is.EqualTo(region));Assert.That(a.ServiceInteriorId,Is.EqualTo("wash"));
            }
            string snapshot=a.CaptureCustomization();a.Enter(FleetAdventure.Stage.Select);Assert.That(a.RestoreCustomization(snapshot),Is.True);
            Assert.That(a.OwnsLook(0,3)&&a.OwnsLook(1,3),Is.True);
            a.SelectVehicle(0);a.Enter(FleetAdventure.Stage.WorldSelect);Assert.That(a.OpenMapActivity(4),Is.True);
            Assert.That(a.CanyonVisible,Is.True);Capture("Canyon-approach");a.SetPedals(1,0);
            bool gap=false,lip=false,contact=false;
            for(int i=0;i<2200&&a.RegionDistanceTravelled<FleetCanyonCourse.End+3;i++){
                a.Advance(.02f);
                if(!lip&&a.RegionDistanceTravelled>FleetCanyonCourse.Lip-3.5f){Capture("Canyon-lip");lip=true;}
                if(!a.Airborne){
                    var view=a.Fleet;float radius=view.WheelRadius*view.transform.lossyScale.y;
                    foreach(var wheel in new[]{view.FrontWheel,view.RearWheel}){
                        float x=a.RegionDistanceTravelled+wheel.position.x-view.transform.position.x;
                        if(x>FleetCanyonCourse.RampStart+.15f&&x<FleetCanyonCourse.Lip-.20f){
                            float bottom=wheel.position.y-view.transform.position.y-radius;
                            Assert.That(bottom,Is.EqualTo(FleetCanyonCourse.WheelHeight(x,radius)).Within(.035f),"Rendered tire must follow measured CGI rail");
                            if(!contact){Capture("Canyon-ramp-contact");contact=true;}
                        }
                    }
                }
                if(!gap&&a.RegionDistanceTravelled>FleetCanyonCourse.Lip+1.5f){
                    Assert.That(a.CanyonArtworkActive,Is.True);Assert.That(a.CanyonFramingLift,Is.EqualTo(FleetCanyonCourse.MaxFramingLift).Within(.01f));
                    Capture("Canyon-gap");
                    // Freeze the actual camera/world state and move only the shader's
                    // obstacle coordinates out of view for an ordinary mountain reference.
                    var road=a.transform.Find("Driving World/Strip 2 A").GetComponent<SpriteRenderer>();
                    var mat=road.sharedMaterial;var saved=mat.GetVector("_Course");
                    var interrupted=tex.GetPixels32();
                    var art=a.transform.Find("Driving World/Canyon CGI layers").gameObject;
                    Assert.That(art.GetComponentsInChildren<SpriteRenderer>().Length,Is.EqualTo(4));
                    var left=art.transform.Find("CGI left cliff").GetComponent<SpriteRenderer>();
                    var right=art.transform.Find("CGI right cliff").GetComponent<SpriteRenderer>();
                    Assert.That(left.sprite,Is.SameAs(right.sprite));
                    Assert.That(right.flipX,Is.True);
                    Assert.That(left.sprite.texture.width,Is.EqualTo(1536));
                    Assert.That(left.sprite.texture.height,Is.EqualTo(1024));
                    var ramp=art.transform.Find("CGI independent jump ramp").GetComponent<SpriteRenderer>();
                    Assert.That(ramp.sprite.texture.width,Is.EqualTo(1536));
                    Assert.That(ramp.sprite.texture.height,Is.EqualTo(864));
                    Assert.That(ramp.sprite.pivot.x,Is.EqualTo(46f).Within(.01f));
                    Assert.That(ramp.sprite.pivot.y,Is.EqualTo(32f).Within(.01f));
                    Assert.That(ramp.transform.localPosition.x,Is.EqualTo(left.transform.localPosition.x-(FleetCanyonCourse.Lip-FleetCanyonCourse.RampStart)).Within(.001f));
                    Assert.That(ramp.transform.localPosition.y,Is.EqualTo(left.transform.localPosition.y).Within(.001f));
                    var launch=ramp.transform.localPosition+Vector3.Scale(new Vector3(14.38f,3.30f,0),ramp.transform.localScale);
                    Assert.That(launch.x,Is.EqualTo(left.transform.localPosition.x).Within(.001f));
                    Assert.That(launch.y,Is.EqualTo(left.transform.localPosition.y+FleetCanyonCourse.RampRise).Within(.001f));
                    Assert.That(right.transform.localPosition.x-left.transform.localPosition.x,Is.EqualTo(FleetCanyonCourse.Landing-FleetCanyonCourse.Lip).Within(.001f));
                    try{
                        art.SetActive(false);
                        mat.SetVector("_Course",saved+new Vector4(1000,1000,1000,0));
                        Capture("Canyon-mountain-reference");
                        var reference=tex.GetPixels32();
                        var props=new MaterialPropertyBlock();road.GetPropertyBlock(props);
                        float origin=props.GetFloat("_RouteOrigin"),ground=props.GetFloat("_GroundY");
                        int SameRoad(float routeX){
                            var pixel=cam.WorldToScreenPoint(new Vector3(routeX-origin,ground+.85f,0));
                            int px=Mathf.RoundToInt(pixel.x),py=Mathf.RoundToInt(pixel.y);
                            Assert.That(px,Is.InRange(0,1599));Assert.That(py,Is.InRange(0,899));
                            int idx=py*1600+px;
                            return interrupted[idx].Equals(reference[idx])?1:0;
                        }
                        Assert.That(SameRoad(FleetCanyonCourse.Landing+4.8f),Is.EqualTo(1),"Ordinary mountain road outside the authored cap must be unchanged");
                        Assert.That(SameRoad(FleetCanyonCourse.Landing+.5f),Is.Zero,"Fractured landing cap must replace the ordinary rectangular road edge");
                        int visibleGapPixels=0;
                        for(int k=1;k<10;k++){
                            float sample=Mathf.Lerp(FleetCanyonCourse.Lip,FleetCanyonCourse.Landing,k*.1f);
                            visibleGapPixels+=1-SameRoad(sample);
                        }
                        Assert.That(visibleGapPixels,Is.GreaterThan(0),"Gap must remove ordinary asphalt even if the car occludes some samples");
                        for(int row=650;row<900;row+=31)for(int col=0;col<1600;col+=37)
                            Assert.That(interrupted[row*1600+col],Is.EqualTo(reference[row*1600+col]),"Mountain sky/parallax unchanged");
                    }finally{mat.SetVector("_Course",saved);art.SetActive(true);}
                    gap=true;
                }
            }
            Assert.That(lip&&gap&&contact&&a.CanyonClears>0,Is.True);Capture("Canyon-exit");
        }finally{
            var camera=a.GetComponentInChildren<Camera>();if(camera&&camera.targetTexture==rt)camera.targetTexture=null;
            RenderTexture.active=previous;rt.Release();Object.DestroyImmediate(rt);Object.DestroyImmediate(tex);Object.DestroyImmediate(a.gameObject);
        }
    }
    [Test] public void CanyonJumpCheckpointAndReward()
    {
        var a=AhzaKids.Editor.FleetAdventurePreview.CreateConfigured(SceneManager.GetActiveScene());
        try{
            Assert.That(FleetCanyonCourse.Supported((FleetCanyonCourse.Lip+FleetCanyonCourse.Landing)*.5f),Is.False);
            Assert.That(FleetCanyonCourse.Surface(FleetCanyonCourse.Lip),Is.GreaterThan(.7f));
            int[] xs={46,120,225,350,450,550,650,750,850,950,1050,1150,1250,1350,1430,1484};
            int[] ys={640,639,617,607,596,585,570,553,533,509,480,447,409,365,325,310};
            for(int i=0;i<xs.Length;i++){
                float x=Mathf.Lerp(FleetCanyonCourse.RampStart,FleetCanyonCourse.Lip,(xs[i]-46f)/1438f);
                float expected=.82f*(640-ys[i])/330f;
                Assert.That(FleetCanyonCourse.Surface(x),Is.EqualTo(expected).Within(.002f));
                Assert.That(FleetCanyonCourse.WheelHeight(x,.45f),Is.GreaterThanOrEqualTo(expected-.002f));
            }
            float r=.45f,cornerX=FleetCanyonCourse.Landing-r*.5f;
            Assert.That(FleetCanyonCourse.LandingCorner(cornerX,r,out float corner),Is.True);
            Assert.That(FleetCanyonCourse.CanCatchLanding(cornerX,r,corner+.02f,-1),Is.True);
            Assert.That(FleetCanyonCourse.CanCatchLanding(cornerX,r,-1.1f,-1),Is.False,"No magical recovery below cliff face");
            Assert.That(FleetCanyonCourse.CanCatchLanding(cornerX,r,corner,1),Is.False,"No false upward contact");
            Assert.That(FleetCanyonCourse.ProjectedHalfSpan(3,1),Is.EqualTo(Mathf.Sqrt(8)*.5f).Within(.001f));
            Assert.That(a.Initialize(),Is.True);a.SelectVehicle(0);
            a.Enter(FleetAdventure.Stage.WorldSelect);Assert.That(a.ChooseWorld(3),Is.True);
            a.SetPedals(1,0);
            for(int i=0;i<2000&&a.RegionDistanceTravelled<82;i++)a.Advance(.02f);
            Assert.That(a.ActiveRegion,Is.EqualTo(3));
            a.SetRunning(false);for(int i=0;i<300&&a.Speed>.01f;i++)a.Advance(.02f);
            int before=a.Coins;a.SetPedals(.08f,0);
            bool fell=false;float fallSeconds=0,lowest=0;
            void CanyonCapture(string name){
                var camera=a.GetComponentInChildren<Camera>();
                var target=new RenderTexture(1600,900,24);var image=new Texture2D(1600,900,TextureFormat.RGBA32,false);
                var oldTarget=camera.targetTexture;var oldActive=RenderTexture.active;var oldRect=camera.rect;float oldAspect=camera.aspect;
                try{camera.targetTexture=target;camera.rect=new Rect(0,0,1,1);camera.aspect=16f/9;camera.Render();RenderTexture.active=target;image.ReadPixels(new Rect(0,0,1600,900),0,0);image.Apply();Directory.CreateDirectory("Qualification/out");File.WriteAllBytes("Qualification/out/V13-"+name+".png",image.EncodeToPNG());}
                finally{camera.targetTexture=oldTarget;camera.rect=oldRect;camera.aspect=oldAspect;RenderTexture.active=oldActive;target.Release();Object.DestroyImmediate(target);Object.DestroyImmediate(image);}
            }
            bool fallCapture=false;
            for(int i=0;i<2200&&a.CanyonRetries==0;i++){a.Advance(.02f);if(a.CanyonFalling){fell=true;fallSeconds+=.02f;lowest=Mathf.Min(lowest,a.BodyTravel);if(!fallCapture&&fallSeconds>.10f){CanyonCapture("Canyon-falling");fallCapture=true;}}}
            Assert.That(fell,Is.True,"Failed jump must display a falling phase before retry");Assert.That(fallSeconds,Is.GreaterThan(.55f));Assert.That(lowest,Is.LessThan(-3f));
            Assert.That(a.CanyonRetries,Is.EqualTo(1),"Insufficient speed falls, then returns to checkpoint");
            Assert.That(a.RegionDistanceTravelled,Is.EqualTo(FleetCanyonCourse.Checkpoint).Within(.10f));
            Assert.That(a.Speed,Is.LessThan(.05f));Assert.That(a.Coins,Is.GreaterThanOrEqualTo(before));
            int retryCoins=a.Coins;bool visible=false,airborne=false;
            a.SetPedals(1,0);
            for(int i=0;i<1400&&a.CanyonClears==0;i++){a.Advance(.02f);visible|=a.CanyonVisible;airborne|=a.Airborne;}
            Assert.That(visible&&airborne,Is.True);Assert.That(a.CanyonClears,Is.EqualTo(1),"Successful jump lands both axles");
            Assert.That(a.CanyonRetries,Is.EqualTo(1));Assert.That(a.Coins,Is.GreaterThanOrEqualTo(retryCoins+FleetCanyonCourse.Reward));
            Assert.That(a.RegionDistanceTravelled,Is.GreaterThan(FleetCanyonCourse.Landing));
            // A separate moderate-speed attempt deliberately targets the near-edge landing envelope.
            // Use real pedal input and feedback, never inject solver state.
            bool climbed=false;
            foreach(float target in new[]{7.4f,7.7f,8f}){
                a.Enter(FleetAdventure.Stage.WorldSelect);Assert.That(a.OpenMapActivity(4),Is.True);
                int priorClears=a.CanyonClears,priorRetries=a.CanyonRetries;
                for(int i=0;i<1000&&a.CanyonClears==priorClears&&a.CanyonRetries==priorRetries;i++){
                    if(a.CanyonClimbing){a.SetPedals(1,0);if(!climbed){CanyonCapture("Canyon-climbing");climbed=true;}}
                    else if(!a.Airborne)a.SetPedals(a.Speed<target-.10f?.65f:a.Speed<target+.10f?.055f:0,a.Speed>target+.10f?.20f:0);
                    a.Advance(.02f);
                }
                if(climbed){Assert.That(a.CanyonClears,Is.GreaterThan(priorClears),"Front-wheel lip grip must finish the climb");break;}
            }
            Assert.That(climbed,Is.True,"At least one measured-speed near-edge attempt must show climbing");
        }finally{Object.DestroyImmediate(a.gameObject);}
    }
    [Test, Timeout(360000)] public void FleetDrivingExpressionsAndApertureRaster()
    {
        var a=AhzaKids.Editor.FleetAdventurePreview.CreateConfigured(SceneManager.GetActiveScene());
        var rt=new RenderTexture(800,450,24);var tex=new Texture2D(800,450,TextureFormat.RGBA32,false);var previous=RenderTexture.active;
        try{
            Assert.That(a.Initialize(),Is.True);Assert.That(a.AllDrivingExpressionsAvailable,Is.True);
            var save=a.CaptureCustomization().Replace("\"kittenOwned\":1","\"kittenOwned\":7").Replace("\"musangOwned\":1","\"musangOwned\":7");
            Assert.That(a.RestoreCustomization(save),Is.True);
            var cam=a.GetComponentInChildren<Camera>();cam.targetTexture=rt;cam.rect=new Rect(0,0,1,1);cam.aspect=16f/9;
            SpriteRenderer driver=null;foreach(var sr in a.GetComponentsInChildren<SpriteRenderer>(true))if(sr.name=="Complete driving look"){driver=sr;break;}Assert.That(driver,Is.Not.Null);
            Directory.CreateDirectory("Qualification/out");
            // Inspect the FINAL GPU-imported atlas, not the original opaque Figma master.
            // This catches a black rectangular portrait even when the mouth contrast test passes.
            foreach(string key in new[]{"driver-kitten-v11","driver-musang-v11"}){
                var atlas=Resources.Load<Sprite>("AhzaWorldV2/LookV9/"+key).texture;
                Assert.That(atlas.format,Is.EqualTo(TextureFormat.RGBA32),key+" alpha-capable imported format");
                var alphaRT=RenderTexture.GetTemporary(1280,960,0,RenderTextureFormat.ARGB32);
                var alphaRead=new Texture2D(1280,960,TextureFormat.RGBA32,false);
                try{
                    Graphics.Blit(atlas,alphaRT);RenderTexture.active=alphaRT;
                    alphaRead.ReadPixels(new Rect(0,0,1280,960),0,0);alphaRead.Apply();
                    var pixels=alphaRead.GetPixels32();
                    for(int row=0;row<3;row++)for(int col=0;col<4;col++){
                        int ox=col*320,oy=row*320,opaque=0,clear=0;
                        for(int y=0;y<320;y++)for(int x=0;x<320;x++){
                            byte alpha=pixels[(oy+y)*1280+ox+x].a;
                            if(alpha>240)opaque++;if(alpha<8)clear++;
                            if(x<4||x>=316||y<4||y>=316)Assert.That(alpha,Is.LessThan(8),key+" cell border "+col+"/"+row);
                        }
                        Assert.That(clear,Is.GreaterThan(15000),key+" transparent silhouette "+col+"/"+row);
                        Assert.That(opaque,Is.GreaterThan(10000),key+" solid character "+col+"/"+row);
                    }
                }finally{RenderTexture.active=rt;RenderTexture.ReleaseTemporary(alphaRT);Object.DestroyImmediate(alphaRead);}
            }
            var expressionFrames=new Sprite[2,3,2];
            Color32[] Render(string name=null){
                cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,800,450),0,0);tex.Apply();
                if(name!=null)File.WriteAllBytes("Qualification/out/"+name+".png",tex.EncodeToPNG());
                return tex.GetPixels32();
            }
            for(int c=0;c<2;c++)for(int i=0;i<3;i++){
                a.Enter(FleetAdventure.Stage.Garage);a.OpenWardrobe();Assert.That(a.ChooseCharacter(c),Is.True);Assert.That(a.SelectLook(i),Is.True);a.Enter(FleetAdventure.Stage.Select);
                expressionFrames[c,i,0]=driver.sprite;
                bool blink=false,laugh=false,glance=false;
                for(int j=0;j<360;j++){
                    a.Advance(.05f);Assert.That(a.DriverOutfitMatches,Is.True);
                    if(a.DriverBlink&&!blink){blink=true;Render("V11Driver-"+c+"-"+i+"-blink");}
                    if(a.DriverLaugh&&!laugh){laugh=true;expressionFrames[c,i,1]=driver.sprite;Render("V11Driver-"+c+"-"+i+"-laugh");}
                    if(a.DriverGlance&&!glance){glance=true;Render("V11Driver-"+c+"-"+i+"-glance");}
                    if(blink&&laugh&&glance)break;
                }
                Assert.That(blink&&laugh&&glance,Is.True,"Every driving outfit needs three genuine expression frames: "+c+"/"+i);
            }
            for(int i=0;i<a.Fleet.Count;i++){
                Assert.That(a.SelectVehicle(i),Is.True);a.Fleet.SetSuspension(0,0,0,0);
                Assert.That(a.DriverCabinMasked,Is.True);var f=a.Fleet;var w=f.DriverAperture;
                var lo=cam.WorldToScreenPoint(f.Body.transform.TransformPoint(new Vector3(w.xMin,w.yMin,0)));
                var hi=cam.WorldToScreenPoint(f.Body.transform.TransformPoint(new Vector3(w.xMax,w.yMax,0)));
                var visible=Render("V11Cabin-"+f.SelectedId);driver.enabled=false;
                Color32[] hidden;try{hidden=Render();}finally{driver.enabled=true;}
                int inside=0,outside=0;
                for(int y=0;y<450;y++)for(int x=0;x<800;x++){
                    var p=visible[y*800+x];var q=hidden[y*800+x];
                    if(Mathf.Max(Mathf.Abs(p.r-q.r),Mathf.Max(Mathf.Abs(p.g-q.g),Mathf.Abs(p.b-q.b)))<10)continue;
                    if(x>=lo.x-2&&x<=hi.x+2&&y>=lo.y-2&&y<=hi.y+2)inside++;else outside++;
                }
                Assert.That(inside,Is.GreaterThan(20),f.SelectedId+" visible driver");
                Assert.That(outside,Is.Zero,f.SelectedId+" driver must not cover paint or door");
            }
            // Containment alone was insufficient: it accepted a head whose mouth was hidden.
            // Compare the real composited neutral/laugh mouth change against the SAME sprites
            // without cabin occlusion, at driving scale and 1600x900 field resolution.
            var field=new RenderTexture(1600,900,24);
            var fullFrame=new Texture2D(1600,900,TextureFormat.RGBA32,false);
            try{
                cam.targetTexture=field;cam.aspect=16f/9;
                for(int car=0;car<a.Fleet.Count;car++){
                    a.Enter(FleetAdventure.Stage.Select);Assert.That(a.SelectVehicle(car),Is.True);
                    var id=a.Fleet.SelectedId;
                    // Visual evidence must use the normal outfit-binding path, not a raw sprite override.
                    a.Enter(FleetAdventure.Stage.Garage);a.OpenWardrobe();
                    Assert.That(a.ChooseCharacter(0),Is.True);Assert.That(a.SelectLook(2),Is.True);
                    foreach(var stage in new[]{FleetAdventure.Stage.Garage,FleetAdventure.Stage.Ride}){
                    if(stage==FleetAdventure.Stage.Ride){
                        a.Enter(FleetAdventure.Stage.Garage);a.OpenWardrobe();
                        Assert.That(a.ChooseCharacter(1),Is.True);Assert.That(a.SelectLook(2),Is.True);
                    }
                    a.Enter(stage);a.Fleet.SetSuspension(0,0,0,0);
                    Assert.That(a.DriverRendererCount,Is.EqualTo(1),id+" only the original complete driver sprite");
                    foreach(var sr in a.GetComponentsInChildren<SpriteRenderer>(true))
                        Assert.That(sr.name,Is.Not.EqualTo("Registered steering forelimb"),id+" no extra hand");
                    if(id=="speed"||id=="sports")Assert.That(a.Fleet.DriverWidth,Is.GreaterThanOrEqualTo(.85f),id+" natural head proportion; torso may be occluded");
                    driver.transform.localPosition=Vector3.zero;driver.transform.localRotation=Quaternion.identity;
                    // Registered 320px masters: the mouth/nose expression is right of center
                    // and below the eyes, across both characters and their three outfits.
                    Vector3 lo=cam.WorldToScreenPoint(driver.transform.TransformPoint(new Vector3(.025f,-.275f,0)));
                    Vector3 hi=cam.WorldToScreenPoint(driver.transform.TransformPoint(new Vector3(.285f,-.035f,0)));
                    int x=Mathf.FloorToInt(Mathf.Min(lo.x,hi.x)),y=Mathf.FloorToInt(Mathf.Min(lo.y,hi.y));
                    int width=Mathf.CeilToInt(Mathf.Abs(hi.x-lo.x))+2,height=Mathf.CeilToInt(Mathf.Abs(hi.y-lo.y))+2;
                    Assert.That(x>=0&&y>=0&&x+width<=1600&&y+height<=900,Is.True,id+" mouth crop in viewport");
                    var crop=new Texture2D(width,height,TextureFormat.RGBA32,false);
                    int savedOrder=driver.sortingOrder;var savedMask=driver.maskInteraction;var savedSprite=driver.sprite;
                    try{
                        Color32[] Mouth(Sprite sprite,bool reference){
                            driver.sprite=sprite;driver.sortingOrder=reference?250:savedOrder;
                            driver.maskInteraction=reference?SpriteMaskInteraction.None:savedMask;
                            cam.Render();RenderTexture.active=field;crop.ReadPixels(new Rect(x,y,width,height),0,0);crop.Apply();return crop.GetPixels32();
                        }
                        float Change(Color32[] first,Color32[] second){
                            float sum=0;for(int k=0;k<first.Length;k++){var p=first[k];var q=second[k];
                                int delta=Mathf.Max(Mathf.Abs(p.r-q.r),Mathf.Max(Mathf.Abs(p.g-q.g),Mathf.Abs(p.b-q.b)));
                                if(delta>=12)sum+=delta;
                            }return sum;
                        }
                        Assert.That(a.DriverOutfitMatches,Is.True,id+" actual stage look binding");
                        cam.Render();RenderTexture.active=field;fullFrame.ReadPixels(new Rect(0,0,1600,900),0,0);fullFrame.Apply();
                        File.WriteAllBytes("Qualification/out/"+(stage==FleetAdventure.Stage.Garage?"V12GarageFace-":"V12RideFace-")+id+".png",fullFrame.EncodeToPNG());
                        // The hidden cabin is invariant for this stationary stage and vehicle.
                        // Reuse its raster and both neutral frames; avoid redundant GPU readbacks.
                        Color32[] hidden;driver.enabled=false;try{hidden=Mouth(savedSprite,false);}finally{driver.enabled=true;}
                        for(int c=0;c<2;c++)for(int look=0;look<3;look++){
                            var neutral=expressionFrames[c,look,0];var laugh=expressionFrames[c,look,1];
                            Assert.That(neutral&&laugh,Is.True);
                            var neutralReferencePixels=Mouth(neutral,true);
                            var neutralActualPixels=Mouth(neutral,false);
                            float reference=Change(neutralReferencePixels,Mouth(laugh,true));
                            float actual=Change(neutralActualPixels,Mouth(laugh,false));
                            Assert.That(reference,Is.GreaterThan(120),id+" authored mouth contrast "+c+"/"+look);
                            Assert.That(actual,Is.GreaterThanOrEqualTo(reference*.80f),id+" "+stage+" visible laugh mouth "+c+"/"+look+" "+actual+"/"+reference);
                            // The neutral mouth must also be visible, rather than merely a changing eye pixel.
                            float neutralReference=Change(neutralReferencePixels,hidden),neutralActual=Change(neutralActualPixels,hidden);
                            Assert.That(neutralReference,Is.GreaterThan(120),id+" neutral face reference");
                            Assert.That(neutralActual,Is.GreaterThanOrEqualTo(neutralReference*.80f),id+" "+stage+" neutral mouth "+c+"/"+look);
                        }
                    }finally{driver.sprite=savedSprite;driver.sortingOrder=savedOrder;driver.maskInteraction=savedMask;Object.DestroyImmediate(crop);}
                    }
                }
            }finally{cam.targetTexture=rt;RenderTexture.active=rt;field.Release();Object.DestroyImmediate(field);Object.DestroyImmediate(fullFrame);}
        }finally{RenderTexture.active=previous;Object.DestroyImmediate(a.gameObject);rt.Release();Object.DestroyImmediate(rt);Object.DestroyImmediate(tex);}
    }
    [Test] public void FleetVisualWheelOcclusionAllVehicles()
    {
        var a=AhzaKids.Editor.FleetAdventurePreview.CreateConfigured(SceneManager.GetActiveScene());
        var rt=new RenderTexture(1600,900,24);
        var tex=new Texture2D(1600,900,TextureFormat.RGBA32,false);
        var previous=RenderTexture.active;
        try{
            Assert.That(a.Initialize(),Is.True);
            var cam=a.GetComponentInChildren<Camera>();cam.targetTexture=rt;cam.rect=new Rect(0,0,1,1);cam.aspect=16f/9;
            Directory.CreateDirectory("Qualification/out");
            Color32[] Render(string name=null){
                cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1600,900),0,0);tex.Apply();
                if(name!=null)File.WriteAllBytes("Qualification/out/"+name+".png",tex.EncodeToPNG());
                return tex.GetPixels32();
            }
            void VerifyWheels(string pose){
                var f=a.Fleet;var rr=f.RearWheel.GetComponent<SpriteRenderer>();var fr=f.FrontWheel.GetComponent<SpriteRenderer>();
                Assert.That(rr.sortingOrder,Is.EqualTo(FleetVehicleView.WheelOrder));Assert.That(fr.sortingOrder,Is.EqualTo(FleetVehicleView.WheelOrder));
                Assert.That(f.WheelShineStationary,Is.True);
                Assert.That(rr.sortingOrder,Is.LessThan(f.Body.sortingOrder));Assert.That(FleetVehicleView.WheelReflectionOrder+1,Is.LessThan(f.Body.sortingOrder));
                var visible=Render("FIELD148-"+f.SelectedId+"-"+pose);
                var changed=new System.Collections.Generic.List<SpriteRenderer>();
                Color32[] reference;
                try{
                    foreach(var sr in f.GetComponentsInChildren<SpriteRenderer>(true)){
                        if(sr.enabled&&sr!=rr&&sr!=fr&&sr.sortingOrder!=FleetVehicleView.WheelReflectionOrder){sr.enabled=false;changed.Add(sr);}
                    }
                    reference=Render();
                }finally{foreach(var sr in changed)sr.enabled=true;}
                foreach(var wheel in new[]{f.RearWheel,f.FrontWheel}){
                    var center=cam.WorldToScreenPoint(wheel.position);
                    float radius=f.WheelRadius*f.transform.lossyScale.x*.86f;
                    float pixels=Mathf.Abs(cam.WorldToScreenPoint(wheel.position+Vector3.right*radius).x-center.x);
                    int n=0,bad=0;
                    for(int y=Mathf.CeilToInt(center.y-pixels);y<=Mathf.FloorToInt(center.y+pixels);y+=2)
                    for(int x=Mathf.CeilToInt(center.x-pixels);x<=Mathf.FloorToInt(center.x+pixels);x+=2){
                        // Fender occlusion above the hub is intentional. Ground-facing rubber must stay visible.
                        if(x<0||x>=1600||y<0||y>=900||y>center.y-pixels*.15f||(x-center.x)*(x-center.x)+(y-center.y)*(y-center.y)>pixels*pixels)continue;
                        var u=visible[y*1600+x];var v=reference[y*1600+x];n++;
                        if(Mathf.Max(Mathf.Abs(u.r-v.r),Mathf.Max(Mathf.Abs(u.g-v.g),Mathf.Abs(u.b-v.b)))>8)bad++;
                    }
                    Assert.That(n,Is.GreaterThan(150),f.SelectedId+" exposed lower tire raster coverage");
                    Assert.That(bad,Is.LessThanOrEqualTo(n/5),f.SelectedId+" "+pose+" lower tire obscured");
                }
            }
            for(int i=0;i<a.Fleet.Count;i++){
                Assert.That(a.SelectVehicle(i),Is.True);
                Assert.That(a.Fleet.PremiumMaterialsActive,Is.True);
                a.Fleet.SetSuspension(0,0,0,0);a.Fleet.SetServicePhase(false);VerifyWheels("rest");
                if(i==0||i==5||i==8){a.Fleet.SetPaint(new Color32(245,58,165,255));Render("PremiumVehiclePaint-"+a.Fleet.SelectedId);a.Fleet.ClearPaint();}
                if(a.Fleet.HasServiceLight){a.Fleet.SetServicePhase(true);VerifyWheels("blue");}
                a.Fleet.SetSuspension(.04f,.34f,-.08f,6f);a.Fleet.SetWheelAngle(45);VerifyWheels("compression");
                a.Fleet.SetSuspension(.04f,.34f,.45f,6f);VerifyWheels("suspension");
            }
        }finally{RenderTexture.active=previous;Object.DestroyImmediate(a.gameObject);rt.Release();Object.DestroyImmediate(rt);Object.DestroyImmediate(tex);}
    }
    [Test] public void FleetAdventureContinuityAndLoop()
    {
        var a=AhzaKids.Editor.FleetAdventurePreview.CreateConfigured(SceneManager.GetActiveScene());
        try{
            Assert.That(a.Initialize(),Is.True);Assert.That(a.Mode,Is.EqualTo(FleetAdventure.Stage.Select));
            Assert.That(a.SelectVehicle(2),Is.True);var f=a.Fleet;var chosen=f.SelectedId;
            a.Next();a.Paint(5);a.CycleWheel();a.CycleSticker();a.CycleUpgrade();var color=(Color32)f.Body.color;
            a.Next();Assert.That(a.Mode,Is.EqualTo(FleetAdventure.Stage.WorldSelect));Assert.That(a.ChooseWorld(0),Is.True);a.SetRunning(true);
            float maxJump=0;for(int i=0;i<500;i++){a.Advance(.05f);maxJump=Mathf.Max(maxJump,a.JumpHeight);}
            Assert.That(a.Distance,Is.GreaterThan(100));Assert.That(a.Laps,Is.GreaterThanOrEqualTo(2));
            Assert.That(a.MudHits,Is.GreaterThan(0));Assert.That(a.Jumps,Is.GreaterThan(0));Assert.That(maxJump,Is.GreaterThan(.5f));
            Assert.That(a.RoadOffset,Is.InRange(0f,16f));Assert.That(a.RoadTileSpacing,Is.EqualTo(16).Within(.001f));
            Assert.That(a.Dirty&&a.MudIntegrity,Is.True);Assert.That(f.SelectedId,Is.EqualTo(chosen));
            Assert.That(a.WheelChoice,Is.EqualTo(1));Assert.That(a.StickerChoice,Is.EqualTo(2));Assert.That(a.UpgradeChoice,Is.Zero);Assert.That((Color32)f.Body.color,Is.EqualTo(color));
            a.SetRunning(false);for(int i=0;i<30;i++)a.Advance(.05f);Assert.That(a.Speed,Is.Zero);
            a.Next();Assert.That(a.Mode,Is.EqualTo(FleetAdventure.Stage.Wash));Assert.That(a.Dirty,Is.True);
            for(int y=0;y<400&&a.Dirty;y+=20)for(int x=0;x<900&&a.Dirty;x+=20){var p=a.WashPixel(x,y);a.Scrub(p,p);}
            Assert.That(a.Dirty,Is.False);Assert.That(a.MudIntegrity,Is.True);Assert.That((Color32)f.Body.color,Is.EqualTo(color));
            a.Next();Assert.That(a.Mode,Is.EqualTo(FleetAdventure.Stage.Ride));Assert.That(f.SelectedId,Is.EqualTo(chosen));Assert.That(a.Dirty,Is.False);
            a.Enter(FleetAdventure.Stage.Select);a.SelectVehicle(0);Assert.That(a.WheelChoice,Is.Zero);a.SelectVehicle(2);Assert.That(a.WheelChoice,Is.EqualTo(1));Assert.That((Color32)f.Body.color,Is.EqualTo(color));
        }finally{Object.DestroyImmediate(a.gameObject);}
    }
    [Test] public void FleetAdventureNativeRaster()
    {
        var a=AhzaKids.Editor.FleetAdventurePreview.CreateConfigured(SceneManager.GetActiveScene());
        var rt=new RenderTexture(1600,900,24);var tex=new Texture2D(1600,900,TextureFormat.RGBA32,false);
        var previous=RenderTexture.active;
        try{
            Assert.That(a.Initialize(),Is.True);a.SelectVehicle(1);a.Next();a.Next();a.ChooseWorld(0);
            var cam=a.GetComponentInChildren<Camera>();cam.targetTexture=rt;cam.rect=new Rect(0,0,1,1);cam.aspect=16f/9;
            Directory.CreateDirectory("Qualification/out");
            void Capture(string name){cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1600,900),0,0);tex.Apply();File.WriteAllBytes("Qualification/out/"+name+".png",tex.EncodeToPNG());}
            Capture("MeadowRide");a.SetRunning(true);for(int i=0;i<220;i++)a.Advance(.05f);Assert.That(a.Dirty,Is.True);Capture("MeadowScrolled");
            a.Next();Capture("FleetWashDirty");for(int y=0;y<400&&a.Dirty;y+=20)for(int x=0;x<900&&a.Dirty;x+=20){var p=a.WashPixel(x,y);a.Scrub(p,p);}
            Assert.That(a.Dirty,Is.False);for(int i=0;i<20;i++)a.Advance(.05f);Capture("FleetWashClean");
        }finally{RenderTexture.active=previous;Object.DestroyImmediate(a.gameObject);rt.Release();Object.DestroyImmediate(rt);Object.DestroyImmediate(tex);}
    }
    [Test] public void PedalAudioWorldAndServiceFleet()
    {
        var a=AhzaKids.Editor.FleetAdventurePreview.CreateConfigured(SceneManager.GetActiveScene());
        var rt=new RenderTexture(1600,900,24);var tex=new Texture2D(1600,900,TextureFormat.RGBA32,false);var previous=RenderTexture.active;
        try{
            Assert.That(a.Initialize(),Is.True);Assert.That(a.Fleet.Count,Is.EqualTo(10));Assert.That(a.WorldCount,Is.EqualTo(7));Assert.That(a.LayerDepthActive,Is.True);
            foreach(var key in new[]{"music_menu","music_garage","music_drive","music_wash","music_wardrobe","sfx_paint","sfx_wheel","sfx_sticker","sfx_dress","sfx_jump","sfx_landing","sfx_bubble","sfx_wash_sponge","sfx_wash_rinse","sfx_clean","sfx_reward"}){
                var clip=Resources.Load<AudioClip>("AhzaAudio/"+key);Assert.That(clip,Is.Not.Null,key);Assert.That(clip.length,Is.GreaterThan(0),key);Assert.That(clip.channels,Is.EqualTo(1),key);
            }
            Assert.That(a.SelectVehicle(4),Is.True);a.Next();a.Paint(4);var coat=(Color32)a.Fleet.Body.color;a.Next();
            var cam=a.GetComponentInChildren<Camera>();cam.targetTexture=rt;cam.rect=new Rect(0,0,1,1);cam.aspect=16f/9;
            Directory.CreateDirectory("Qualification/out");
            void Capture(string n){cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1600,900),0,0);tex.Apply();File.WriteAllBytes("Qualification/out/"+n+".png",tex.EncodeToPNG());}
            Capture("M9Destinations");Assert.That(a.ChooseWorld(1),Is.True);Assert.That(a.SelectedWorld,Is.EqualTo(1));Capture("M9City");
            a.SetPedals(1,0);float oldAngle=a.Fleet.FrontWheel.localRotation.eulerAngles.z;for(int i=0;i<20;i++)a.Advance(.05f);
            Assert.That(a.Speed,Is.GreaterThan(3));Assert.That(a.EnginePitch,Is.GreaterThan(1));Assert.That(a.EngineVolume,Is.GreaterThan(.25f));Assert.That(a.EngineGear,Is.EqualTo(1),"First gear must sustain a full second");Assert.That(a.CameraLead,Is.GreaterThan(.20f).And.LessThanOrEqualTo(.90f));Assert.That(a.RoadObstacleVariants,Is.EqualTo(8));
            var drivingWorld=a.transform.Find("Driving World");Assert.That(drivingWorld,Is.Not.Null);
            for(int i=0;i<5;i++)Assert.That(drivingWorld.Find("Jalan berlubang "+i).GetComponent<SpriteRenderer>().sprite.name,Is.EqualTo("premium-pothole"));
            for(int i=0;i<3;i++)Assert.That(drivingWorld.Find("Mud puddle "+i).GetComponent<SpriteRenderer>().sprite.name,Is.EqualTo("premium-mud"));
            Assert.That(a.Fleet.WheelMaterialSeparated,Is.True);Assert.That(a.DriverRendererCount,Is.EqualTo(1));Assert.That(a.ShiftGrowlRemaining,Is.InRange(0f,1f));Assert.That(a.Fleet.RearWheel.GetComponent<SpriteRenderer>().sortingOrder,Is.LessThan(a.Fleet.Body.sortingOrder));Assert.That(Mathf.Abs(Mathf.DeltaAngle(oldAngle,a.Fleet.FrontWheel.localRotation.eulerAngles.z)),Is.GreaterThan(1));
            float launchVolume=a.EngineVolume;int lastGear=a.EngineGear;float elapsed=a.GearAge;
            float[] earlyPitch=new float[6],latePitch=new float[6],lateGain=new float[6];
            earlyPitch[1]=.9f;latePitch[1]=a.EnginePitch;lateGain[1]=a.EngineVolume;
            bool caughtUp=false;
            for(int i=0;i<130;i++){
                float priorX=a.RideScreenX,priorRoad=a.RoadOffset;double priorDistance=a.Distance;
                a.Advance(.05f);elapsed+=.05f;
                float dx=a.RideScreenX-priorX,travel=(float)(a.Distance-priorDistance);
                Assert.That(Mathf.Abs(dx),Is.LessThanOrEqualTo(.126f));
                Assert.That(a.CameraLead,Is.InRange(0f,.90f));
                float expected=Mathf.Repeat(priorRoad+travel-dx,16f);
                Assert.That(Mathf.Abs(Mathf.DeltaAngle(expected*22.5f,a.RoadOffset*22.5f)),Is.LessThan(.1f),"Track and camera use the same displacement");
                if(a.EngineGear!=lastGear){Assert.That(a.EngineGear,Is.EqualTo(lastGear+1));Assert.That(elapsed,Is.GreaterThanOrEqualTo(.999f));lastGear=a.EngineGear;elapsed=a.GearAge;}
                if(lastGear>=2&&lastGear<=4){
                    if(a.GearAge>=.15f&&a.GearAge<=.25f)earlyPitch[lastGear]=a.EnginePitch;
                    if(a.GearAge>=.80f){latePitch[lastGear]=a.EnginePitch;lateGain[lastGear]=a.EngineVolume;}
                }
                caughtUp|=a.EngineGear==5&&a.CameraLead<.10f;
            }
            for(int gear=1;gear<=4;gear++){Assert.That(earlyPitch[gear],Is.GreaterThan(0));Assert.That(latePitch[gear]-earlyPitch[gear],Is.GreaterThan(.25f),"Each gear must have its own audible RPM rise");Assert.That(lateGain[gear],Is.GreaterThan(.45f));}
            Assert.That(a.EngineGear,Is.EqualTo(5));Assert.That(a.EngineVolume,Is.LessThan(launchVolume));Assert.That(caughtUp,Is.True,"Camera returns to original composition at steady speed");a.Honk();a.Honk();Assert.That(a.HornCount,Is.EqualTo(1));
            a.SetPedals(0,0);float coast=a.Speed;a.Advance(.1f);Assert.That(a.Speed,Is.LessThan(coast));Assert.That(a.Speed,Is.GreaterThan(0));
            a.SetPedals(1,1);int minGear=a.EngineGear;bool downshift=false;for(int i=0;i<30;i++){a.Advance(.05f);downshift|=a.EngineGear>0&&a.EngineGear<minGear;minGear=Mathf.Min(minGear,a.EngineGear);}Assert.That(downshift,Is.True);Assert.That(a.Speed,Is.Zero);Assert.That(a.EngineGear,Is.Zero);Assert.That(a.BrakeLightAlpha,Is.GreaterThan(.85f));Capture("FIELD146Brake");Assert.That(a.MusicTargetGain,Is.EqualTo(.68f));Assert.That(a.BrakeSmokeEvents,Is.GreaterThan(0));a.ResetPedals();Assert.That(a.GasInput+a.BrakeInput,Is.Zero);for(int i=0;i<5;i++)a.Advance(.05f);Assert.That(a.BrakeLightAlpha,Is.LessThan(.01f));
            a.Enter(FleetAdventure.Stage.WorldSelect);Assert.That(a.ChooseWorld(2),Is.True);Assert.That(a.SelectedWorld,Is.EqualTo(2));Capture("M9Coast");
            Assert.That(a.Fleet.SelectedId,Is.EqualTo("police"));Assert.That((Color32)a.Fleet.Body.color,Is.EqualTo(coat));
            a.Enter(FleetAdventure.Stage.Select);Assert.That(a.SelectVehicle(7),Is.True);Assert.That(a.Fleet.SelectedId,Is.EqualTo("garbage"));Capture("M9Recycling");
        }finally{RenderTexture.active=previous;Object.DestroyImmediate(a.gameObject);rt.Release();Object.DestroyImmediate(rt);Object.DestroyImmediate(tex);}
    }
    [Test] public void IndonesianMotionRigAndScenery()
    {
        var a=AhzaKids.Editor.FleetAdventurePreview.CreateConfigured(SceneManager.GetActiveScene());
        var rt=new RenderTexture(1600,900,24);var tex=new Texture2D(1600,900,TextureFormat.RGBA32,false);var previous=RenderTexture.active;
        try{
            Assert.That(a.Initialize(),Is.True);Assert.That(a.VisibleStageTitle,Is.EqualTo("joy-stage-select"));
            string[] names={"Mobil Kota","Mobil Jip","Mobil Balap","Mobil Pikap","Mobil Polisi","Ambulans","Mobil Pemadam","Truk Sampah","Truk Monster","Mobil Sport"};
            for(int j=0;j<names.Length;j++){Assert.That(a.SelectVehicle(j),Is.True);Assert.That(a.Fleet.SelectedName,Is.EqualTo(names[j]));Assert.That(a.VisibleCarTitle,Is.EqualTo("joy-car-"+a.Fleet.SelectedId));}a.SelectVehicle(7);
            var cam=a.GetComponentInChildren<Camera>();cam.targetTexture=rt;cam.rect=new Rect(0,0,1,1);cam.aspect=16f/9;
            Directory.CreateDirectory("Qualification/out");
            void Capture(string n){cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1600,900),0,0);tex.Apply();File.WriteAllBytes("Qualification/out/"+n+".png",tex.EncodeToPNG());}
            Capture("M91SelectID");a.Next();Assert.That(a.VisibleStageTitle,Is.EqualTo("joy-stage-garage"));a.Paint(3);a.Advance(.1f);Capture("M91GarageID");
            a.Next();Assert.That(a.ChooseWorld(0),Is.True);Assert.That(a.MovingSceneryCount,Is.EqualTo(8));
            a.SetPedals(1,0);for(int j=0;j<5;j++)a.Advance(.05f);
            Assert.That(Mathf.Abs(a.SceneryAngle),Is.GreaterThan(.1f));Assert.That(Mathf.Abs(a.DriverHeadAngle),Is.GreaterThan(.1f));
            a.Honk();a.Advance(.1f);Assert.That(a.DriverRendererCount,Is.EqualTo(1),"No separate limb during expression and suspension");Capture("M91MotionPose");
            for(int j=0;j<90;j++){a.Advance(.05f);Assert.That(a.DriverOutfitMatches,Is.True);}
            a.Enter(FleetAdventure.Stage.WorldSelect);Assert.That(a.ChooseWorld(1),Is.True);Assert.That(a.MovingSceneryCount,Is.Zero);
            a.Enter(FleetAdventure.Stage.WorldSelect);Assert.That(a.ChooseWorld(2),Is.True);Assert.That(a.MovingSceneryCount,Is.EqualTo(6));
            a.Advance(.1f);Capture("M91CoastMotion");a.Next();Assert.That(a.VisibleStageTitle,Is.EqualTo("joy-stage-wash"));Capture("M91WashID");
            Assert.That(a.Fleet.SelectedName,Is.EqualTo("Truk Sampah"));
        }finally{RenderTexture.active=previous;Object.DestroyImmediate(a.gameObject);rt.Release();Object.DestroyImmediate(rt);Object.DestroyImmediate(tex);}
    }
    [Test] public void ProgressiveRoadDirtAndGarageCareLoop()
    {
        var a=AhzaKids.Editor.FleetAdventurePreview.CreateConfigured(SceneManager.GetActiveScene());
        var rt=new RenderTexture(1600,900,24);var tex=new Texture2D(1600,900,TextureFormat.RGBA32,false);var previous=RenderTexture.active;
        try{
            Assert.That(a.Initialize(),Is.True);Assert.That(a.SelectVehicle(4),Is.True);
            a.Next();a.Paint(4);a.CycleWheel();a.CycleSticker();a.CycleUpgrade();var coat=(Color32)a.Fleet.Body.color;
            a.Next();Assert.That(a.ChooseWorld(0),Is.True);
            var cam=a.GetComponentInChildren<Camera>();cam.targetTexture=rt;cam.rect=new Rect(0,0,1,1);cam.aspect=16f/9;
            Directory.CreateDirectory("Qualification/out");
            void Capture(string n){cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1600,900),0,0);tex.Apply();File.WriteAllBytes("Qualification/out/"+n+".png",tex.EncodeToPNG());}
            Capture("M92CleanRide");for(int j=0;j<20;j++)a.Advance(.05f);Assert.That(a.DirtLoad,Is.Zero);
            // Inspect the real production texture at the first deposition event and full coverage.
            // Test both directions on the identical registered mask, then reset to clean for the full driving/wash loop.
            var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
            var stateArray=(System.Array)typeof(FleetAdventure).GetField("states",flags).GetValue(a);
            var state=stateArray.GetValue(a.Fleet.SelectedIndex);
            var surface=state.GetType().GetField("dirt").GetValue(state);
            var deposit=surface.GetType().GetMethod("AccumulateRoadDirt");var flush=surface.GetType().GetMethod("Flush");var clear=surface.GetType().GetMethod("Clear");
            SpriteRenderer dirtLayer=null;
            foreach(var layer in a.Fleet.Body.GetComponentsInChildren<SpriteRenderer>(true))
                if(layer.sortingOrder==a.Fleet.Body.sortingOrder+35&&layer.sprite)dirtLayer=layer;
            Assert.That(dirtLayer,Is.Not.Null);
            float Centroid(){
                var texture=dirtLayer.sprite.texture;var pixels=texture.GetPixels32();double sum=0,weighted=0;
                for(int i=0;i<pixels.Length;i++){sum+=pixels[i].a;weighted+=pixels[i].a*((i/texture.width+.5f)/texture.height);}
                Assert.That(sum,Is.GreaterThan(0));return (float)(weighted/sum);
            }
            void Pulse(float snow,bool splash,float origin){
                float before=a.DirtLoad;
                deposit.Invoke(surface,new object[]{splash,snow,origin,1f});
                Assert.That(a.DirtLoad-before,Is.LessThanOrEqualTo((snow>.5f?10f:splash?16f:9f)/255f+.00001f),"A single deposition must never blanket the car");
            }
            float First(float snow,string name){Pulse(snow,snow==0f,.5f);Assert.That(a.DirtLoad,Is.GreaterThan(0).And.LessThan(.025f));flush.Invoke(surface,null);float center=Centroid();Capture(name);return center;}
            float mudFirst=First(0f,"FIELD155MudFirst");
            for(int i=0;i<110;i++)Pulse(0f,true,i%2==0?.23f:.74f);
            flush.Invoke(surface,null);float full=Centroid();Assert.That(a.DirtLoad,Is.GreaterThan(.35f));
            clear.Invoke(surface,null);
            float snowFirst=First(1f,"FIELD155SnowFirst");
            Assert.That(mudFirst,Is.LessThan(full-.025f),"Mud begins below the full silhouette centroid");
            Assert.That(snowFirst,Is.GreaterThan(full+.025f),"Snow starts on upper body surfaces");
            Assert.That(snowFirst-mudFirst,Is.GreaterThan(.12f));
            clear.Invoke(surface,null);Assert.That(a.DirtLoad,Is.Zero);
            // Stationary snowfall must be time-driven, top-first and bounded; no axle movement.
            a.Enter(FleetAdventure.Stage.WorldSelect);Assert.That(a.ChooseWorld(4),Is.True);
            double snowStart=a.Distance;
            for(int j=0;j<10;j++)a.Advance(.05f);
            Assert.That(a.DirtLoad,Is.Zero,"Sub-second snow exposure must not apply a blanket");
            for(int j=0;j<60;j++){float before=a.DirtLoad;a.Advance(.05f);Assert.That(a.DirtLoad-before,Is.LessThanOrEqualTo(10f/255f+.00001f));}
            Assert.That(a.Distance,Is.EqualTo(snowStart));Assert.That(a.DirtContactEvents,Is.Zero);
            Assert.That(a.DirtLoad,Is.GreaterThan(0).And.LessThan(.08f));
            Assert.That(Centroid(),Is.GreaterThan(mudFirst+.12f));
            Capture("FIELD160ParkedSnow");
            clear.Invoke(surface,null);
            a.Enter(FleetAdventure.Stage.WorldSelect);Assert.That(a.ChooseWorld(0),Is.True);
            // Every dry-road increase must be explained by one or more actual wheel contacts.
            a.SetPedals(1,0);
            for(int j=0;j<160&&a.DirtContactEvents==0;j++){float before=a.DirtLoad;int contacts=a.DirtContactEvents;a.Advance(.05f);if(a.DirtContactEvents==contacts)Assert.That(a.DirtLoad,Is.EqualTo(before));}
            float dust=a.DirtLoad;Assert.That(dust,Is.GreaterThan(0).And.LessThan(.08f));
            for(int j=0;j<1500&&a.DirtLoad<.32f;j++){
                float before=a.DirtLoad;int contacts=a.DirtContactEvents;a.Advance(.05f);int added=a.DirtContactEvents-contacts;
                if(added==0)Assert.That(a.DirtLoad,Is.EqualTo(before),"Smooth road cannot generate dirt");
                else Assert.That(a.DirtLoad-before,Is.LessThanOrEqualTo(added*16f/255f+.00001f));
            }
            Assert.That(a.DirtLoad,Is.GreaterThanOrEqualTo(.32f),"Repeated obstacle contacts create washable accumulated grime");Assert.That(a.MudHits,Is.GreaterThan(0));Assert.That(a.DirtLoad,Is.GreaterThan(dust));Assert.That(a.Fleet.WheelDirt,Is.GreaterThan(0));float dirty=a.DirtLoad;
            Assert.That(a.MudIntegrity,Is.True);Capture("M92DirtyRide");
            a.ReturnToGarage();Assert.That(a.Mode,Is.EqualTo(FleetAdventure.Stage.Wash));Assert.That(a.DirtLoad,Is.EqualTo(dirty));
            Assert.That(a.Speed+a.GasInput+a.BrakeInput,Is.Zero);
            a.OpenWorkshop();Assert.That(a.Mode,Is.EqualTo(FleetAdventure.Stage.Garage));Assert.That(a.DirtLoad,Is.EqualTo(dirty));
            a.Paint(5);coat=(Color32)a.Fleet.Body.color;a.OpenWash();Assert.That(a.Mode,Is.EqualTo(FleetAdventure.Stage.Wash));Capture("M92DirtyWash");
            for(int y=0;y<400&&a.Dirty;y+=20)for(int x=0;x<900&&a.Dirty;x+=20){var p=a.WashPixel(x,y);a.Scrub(p,p);}
            Assert.That(a.Dirty,Is.False);Assert.That(a.DirtLoad,Is.Zero);Assert.That(a.Fleet.WheelDirt,Is.Zero);Assert.That(a.MudIntegrity,Is.True);
            for(int j=0;j<10;j++)a.Advance(.05f);Capture("M92CleanWash");
            Assert.That((Color32)a.Fleet.Body.color,Is.EqualTo(coat));Assert.That(a.WheelChoice,Is.EqualTo(1));Assert.That(a.StickerChoice,Is.EqualTo(2));Assert.That(a.UpgradeChoice,Is.Zero);
            a.Next();Assert.That(a.Mode,Is.EqualTo(FleetAdventure.Stage.Ride));Assert.That(a.Fleet.SelectedId,Is.EqualTo("police"));
            Assert.That(a.DirtContactEvents,Is.Zero);
            a.SetPedals(1,0);for(int j=0;j<220&&a.DirtContactEvents==0;j++){a.Advance(.05f);if(a.DirtContactEvents==0)Assert.That(a.DirtLoad,Is.Zero);}
            Assert.That(a.DirtLoad,Is.GreaterThan(0).And.LessThan(.08f),"Wash resets accumulated deposition, not just opacity");
            float saved=a.DirtLoad;a.Enter(FleetAdventure.Stage.Select);a.SelectVehicle(0);Assert.That(a.DirtLoad,Is.Zero);a.SelectVehicle(4);Assert.That(a.DirtLoad,Is.EqualTo(saved));
        }finally{RenderTexture.active=previous;Object.DestroyImmediate(a.gameObject);rt.Release();Object.DestroyImmediate(rt);Object.DestroyImmediate(tex);}
    }
    [Test] public void PremiumFleetWashFoamRinseAndFeedback()
    {
        var a=AhzaKids.Editor.FleetAdventurePreview.CreateConfigured(SceneManager.GetActiveScene());
        var rt=new RenderTexture(1600,900,24);var tex=new Texture2D(1600,900,TextureFormat.RGBA32,false);var previous=RenderTexture.active;
        try{
            Assert.That(a.Initialize(),Is.True);Assert.That(a.SelectVehicle(4),Is.True);
            // Reproduce the exact sub-epsilon residue reported by the failed FIELD run,
            // and check both GPU property blocks rather than only the public cached value.
            var wheelBlock=new MaterialPropertyBlock();
            void CheckWheelDirt(float expected){
                Assert.That(a.Fleet.WheelDirt,Is.EqualTo(expected));
                foreach(var wheel in new[]{a.Fleet.RearWheel,a.Fleet.FrontWheel}){
                    wheel.GetComponent<SpriteRenderer>().GetPropertyBlock(wheelBlock);
                    Assert.That(wheelBlock.GetFloat("_WheelDirt"),Is.EqualTo(expected));
                }
            }
            foreach(float load in new[]{.35f,.000028114482f,.00001f,0f}){
                a.Fleet.SetWheelDirt(load);CheckWheelDirt(Mathf.Clamp01(load*1.45f));
            }
            a.Next();a.Paint(5);a.CycleWheel();var coat=(Color32)a.Fleet.Body.color;
            a.Next();Assert.That(a.ChooseWorld(0),Is.True);a.SetPedals(1,0);
            for(int j=0;j<1500&&a.DirtLoad<.32f;j++)a.Advance(.05f);a.ReturnToGarage();Assert.That(a.DirtLoad,Is.GreaterThanOrEqualTo(.32f),"Wash starts with accumulated contact grime");
            var cam=a.GetComponentInChildren<Camera>();cam.targetTexture=rt;cam.rect=new Rect(0,0,1,1);cam.aspect=16f/9;
            Directory.CreateDirectory("Qualification/out");
            void Capture(string n){cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1600,900),0,0);tex.Apply();File.WriteAllBytes("Qualification/out/"+n+".png",tex.EncodeToPNG());}
            Assert.That(a.SelectedWashTool,Is.EqualTo(FleetAdventure.WashTool.Sponge));Assert.That(a.WashAudioClips,Is.EqualTo(3));
            Assert.That(a.DirtCapacity,Is.GreaterThan(a.PaintCapacity),"Care includes nonpainted trim, glass and roof");Assert.That(a.BodyFoamCapacity,Is.EqualTo(a.DirtCapacity));Assert.That(a.DriverUsesCabinSteering,Is.True);
            var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;var press=typeof(FleetAdventure).GetMethod("Press",flags);var move=typeof(FleetAdventure).GetMethod("Move",flags);var release=typeof(FleetAdventure).GetMethod("ReleasePointer",flags);
            Vector2 Screen(Vector3 point)=>(Vector2)cam.WorldToScreenPoint(point);
            Assert.That((bool)press.Invoke(a,new object[]{Screen(a.transform.Find("Spons").position)}),Is.True);Assert.That(a.WashToolHeld,Is.True);var contact=a.WashPixel(450,120);move.Invoke(a,new object[]{Screen(contact)});Assert.That(a.FoamPixels,Is.GreaterThan(0));release.Invoke(a,new object[]{Screen(contact)});Assert.That(a.WashToolHeld,Is.False);float unwashed=a.DirtLoad;a.SetWashTool(FleetAdventure.WashTool.Rinse);for(int y=0;y<400;y+=20)for(int x=0;x<900;x+=20){var p=a.WashPixel(x,y);a.WashStroke(p,p);}Assert.That(a.Dirty,Is.True);Assert.That(a.DirtLoad,Is.LessThan(unwashed).And.GreaterThan(0));Assert.That(a.WashCompletions,Is.Zero);a.SetWashTool(FleetAdventure.WashTool.Sponge);
            for(int y=60;y<220;y+=40)for(int x=180;x<720;x+=35){var p=a.WashPixel(x,y);a.WashStroke(p,p);}
            a.WashStroke(a.Fleet.RearWheel.position,a.Fleet.RearWheel.position);Assert.That(a.WheelFoamPixels,Is.GreaterThan(0));a.Advance(.05f);Assert.That(a.FoamPixels,Is.GreaterThan(0));Assert.That(a.FoamIntegrity&&a.NaturalFoamMaterial,Is.True);
            Assert.That(a.WashParticles,Is.InRange(1,36));Assert.That(a.WashAudioEvents,Is.GreaterThan(0));Assert.That(a.SpongeScrubActive,Is.True);Capture("M93Soap");
            for(int y=0;y<400;y+=20)for(int x=0;x<900;x+=20){var p=a.WashPixel(x,y);a.WashStroke(p,p);}Assert.That(a.Dirty,Is.True);
            int before=a.FoamPixels;Assert.That(a.SetWashTool(FleetAdventure.WashTool.Rinse),Is.True);
            bool hit=false;for(int y=60;y<220&&!hit;y+=20)for(int x=180;x<720&&!hit;x+=20){var p=a.WashPixel(x,y);hit=a.WashStroke(p,p);}
            Assert.That(hit,Is.True);a.Advance(.05f);Assert.That(a.WashJetVisible&&a.RinseStreamActive,Is.True);Assert.That(a.FoamPixels,Is.LessThanOrEqualTo(before));Assert.That(a.WashRunoffCount,Is.GreaterThan(0));Assert.That(a.WashSplashCount,Is.GreaterThan(0));Capture("M93Rinse");
            a.Advance(.1f);Assert.That(a.WashRunoffCount,Is.GreaterThan(0));Capture("M14Runoff");
            for(int y=0;y<400&&(a.Dirty||a.FoamPixels>0);y+=20)for(int x=0;x<900&&(a.Dirty||a.FoamPixels>0);x+=20){var p=a.WashPixel(x,y);a.WashStroke(p,p);}
            Assert.That(a.Dirty,Is.False,$"Full soap/rinse must remove dense dirt: remaining {a.DirtPixels} pixels, load {a.DirtLoad}, foam {a.FoamPixels}");
            CheckWheelDirt(0f);Assert.That(a.FoamPixels,Is.Zero);Assert.That(a.WheelFoamPixels,Is.Zero);Assert.That(a.WashCompletions,Is.EqualTo(1));Assert.That(a.FoamIntegrity&&a.MudIntegrity,Is.True);
            a.Advance(.05f);Capture("M93Clean");Assert.That(a.CleanGlints,Is.GreaterThan(0));
            a.Advance(.30f);Capture("M14CleanShine");Assert.That((Color32)a.Fleet.Body.color,Is.EqualTo(coat));Assert.That(a.WheelChoice,Is.EqualTo(1));
            for(int j=0;j<30;j++)a.Advance(.05f);Assert.That(a.WashParticles,Is.Zero);Assert.That(a.WashJetVisible,Is.False);
            a.OpenWorkshop();Assert.That(a.FoamPixels+a.WashParticles,Is.Zero);a.OpenWash();Assert.That(a.SelectedWashTool,Is.EqualTo(FleetAdventure.WashTool.Sponge));Assert.That(a.FoamPixels,Is.Zero);
        }finally{RenderTexture.active=previous;Object.DestroyImmediate(a.gameObject);rt.Release();Object.DestroyImmediate(rt);Object.DestroyImmediate(tex);}
    }
    [Test] public void DrivingFeelTerrainLightingAndCleanShine()
    {
        var a=AhzaKids.Editor.FleetAdventurePreview.CreateConfigured(SceneManager.GetActiveScene());
        var rt=new RenderTexture(1600,900,24);var tex=new Texture2D(1600,900,TextureFormat.RGBA32,false);var previous=RenderTexture.active;
        try{
            Assert.That(a.Initialize(),Is.True);for(int i=0;i<a.Fleet.Count;i++){Assert.That(a.SelectVehicle(i),Is.True);foreach(float d in new[]{-1.6f,-.7f,0,.7f,1.6f}){a.Fleet.SetSuspension(0,d,d*.5f+.3f,-28);Assert.That(a.Fleet.SuspensionRegistrationError,Is.LessThan(FleetVehicleView.RegistrationTravelLimit),a.Fleet.SelectedId);a.Fleet.SetSuspension(d,0,d*.5f-.3f,28);Assert.That(a.Fleet.SuspensionRegistrationError,Is.LessThan(FleetVehicleView.RegistrationTravelLimit),a.Fleet.SelectedId);}a.Fleet.SetSuspension(0,0,0,0);}Assert.That(a.SelectVehicle(8),Is.True);
            var cam=a.GetComponentInChildren<Camera>();cam.targetTexture=rt;cam.rect=new Rect(0,0,1,1);cam.aspect=16f/9;
            Directory.CreateDirectory("Qualification/out");
            void Capture(string n){cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1600,900),0,0);tex.Apply();File.WriteAllBytes("Qualification/out/"+n+".png",tex.EncodeToPNG());}
            Assert.That(a.Fleet.WheelRadius,Is.EqualTo(1.06f).Within(.001f));Assert.That(a.Fleet.BodyLift,Is.GreaterThan(.4f));Capture("M94Monster");
            Assert.That(a.SelectVehicle(9),Is.True);Assert.That(a.MaxSpeed,Is.EqualTo(13));Capture("M94Sports");
            a.Next();a.Next();Assert.That(a.ChooseWorld(0),Is.True);Assert.That(a.PedalsVisible,Is.True);Capture("M94Day");
            a.SetPedals(1,0);for(int j=0;j<20;j++)a.Advance(.05f);
            Assert.That(a.Speed,Is.GreaterThan(7));Assert.That(a.DirtLoad,Is.LessThan(.05f));
            float coast=a.Speed;a.SetPedals(0,0);for(int j=0;j<20;j++)a.Advance(.05f);
            Assert.That(a.Speed,Is.GreaterThan(coast*.85f));Assert.That(a.Speed,Is.LessThan(coast));
            a.SetPedals(1,0);bool dip=false,climb=false,lag=false,captured=false;
            for(int j=0;j<150;j++){a.Advance(.04f);Assert.That(a.Fleet.SuspensionRegistrationError,Is.LessThan(FleetVehicleView.RegistrationTravelLimit+a.AirDroop));dip|=a.FrontTravel<-.04f||a.RearTravel<-.04f;
                climb|=a.FrontTravel>.3f&&a.Jumps==0;lag|=Mathf.Abs(a.BodyTravel-(a.FrontTravel+a.RearTravel)*.5f)>.025f;
                if(!captured&&a.JumpHeight>.55f){Capture("M94Ramp");captured=true;}}
            Assert.That(dip&&climb&&lag&&captured,Is.True);Assert.That(a.Jumps,Is.GreaterThan(0));
            a.SetRunning(false);for(int j=0;j<300;j++)a.Advance(.05f);
            Assert.That(a.Speed,Is.Zero);Assert.That(a.NightAmount,Is.GreaterThan(.9f));Assert.That(a.PedalsVisible,Is.True);Assert.That(a.transform.Find("Driving World/Premium night sky").GetComponent<SpriteRenderer>().color.a,Is.GreaterThan(.8f));Capture("M94Night");
            a.Next();Assert.That(a.Dirty,Is.True);
            for(int y=0;y<400&&a.Dirty;y+=20)for(int x=0;x<900&&a.Dirty;x+=20){var q=a.WashPixel(x,y);a.Scrub(q,q);}
            Assert.That(a.Dirty,Is.False);for(int j=0;j<10;j++)a.Advance(.05f);Assert.That(a.CleanGlints,Is.GreaterThan(2));Capture("M94Shine");
            for(int j=0;j<40;j++)a.Advance(.05f);Assert.That(a.CleanGlints,Is.Zero);a.Next();Assert.That(a.Fleet.SelectedId,Is.EqualTo("sports"));
        }finally{RenderTexture.active=previous;Object.DestroyImmediate(a.gameObject);rt.Release();Object.DestroyImmediate(rt);Object.DestroyImmediate(tex);}
    }
    [Test] public void IndependentAxleSpringsAndFenderPose()
    {
        // Exact production integrator: a staggered touchdown must not change the other
        // axle's spring state; test both landing orders and a simultaneous landing.
        const float dt=1f/120f,scale=.70f;
        var falling=new FleetAdventure.AxleSpring();
        for(int i=1;i<=60;i++)falling.Advance(-4f*i/60f,0,dt,scale);
        for(int order=0;order<2;order++){
            var front=falling;var rear=falling;var control=falling;
            float firstPeak=0,secondPeak=0,rebound=0;bool compressed=false;
            for(int i=0;i<240;i++){
                float secondWheel=i<30?-4f:0;
                front.Advance(order==0?0:secondWheel,0,dt,scale);
                rear.Advance(order==0?secondWheel:0,0,dt,scale);
                if(i<30){
                    control.Advance(-4f,0,dt,scale);
                    var untouched=order==0?rear:front;
                    Assert.That(untouched.Offset,Is.EqualTo(control.Offset).Within(.000001f));
                    Assert.That(untouched.Velocity,Is.EqualTo(control.Velocity).Within(.000001f));
                }
                float first=order==0?front.Offset:rear.Offset,second=order==0?rear.Offset:front.Offset;
                firstPeak=Mathf.Max(firstPeak,-first);secondPeak=Mathf.Max(secondPeak,-second);
                compressed|=first<-.06f;if(compressed)rebound=Mathf.Max(rebound,first);
            }
            Assert.That(firstPeak,Is.GreaterThan(.08f));Assert.That(secondPeak,Is.GreaterThan(.08f));
            Assert.That(firstPeak,Is.LessThanOrEqualTo(FleetVehicleView.CompressionTravel*scale));
            Assert.That(rebound,Is.LessThan(.025f),"No secondary full-body bounce");
            Assert.That(Mathf.Abs(front.Offset)+Mathf.Abs(rear.Offset),Is.LessThan(.005f));
        }
        var bothFront=falling;var bothRear=falling;
        for(int i=0;i<120;i++){
            bothFront.Advance(0,0,dt,scale);bothRear.Advance(0,0,dt,scale);
            Assert.That(bothFront.Offset,Is.EqualTo(bothRear.Offset));
        }
        var a=AhzaKids.Editor.FleetAdventurePreview.CreateConfigured(SceneManager.GetActiveScene());
        try{
            Assert.That(a.Initialize(),Is.True);
            for(int i=0;i<a.Fleet.Count;i++){
                Assert.That(a.SelectVehicle(i),Is.True);var f=a.Fleet;
                f.SetAxleSuspension(0,0,0,0,0,0);
                var rear=f.RearWheel.position;var front=f.FrontWheel.position;
                var rearRest=f.Body.transform.InverseTransformPoint(rear);var frontRest=f.Body.transform.InverseTransformPoint(front);
                f.SetAxleSuspension(0,0,0,-.35f,0,0);
                Assert.That(Vector3.Distance(rear,f.RearWheel.position)+Vector3.Distance(front,f.FrontWheel.position),Is.LessThan(.0001f));
                Assert.That(f.Body.transform.InverseTransformPoint(front).y-frontRest.y,Is.GreaterThan(.30f),f.SelectedId+" front compression");
                Assert.That(Mathf.Abs(f.Body.transform.InverseTransformPoint(rear).y-rearRest.y),Is.LessThan(.035f),f.SelectedId+" rear unaffected");
                f.SetAxleSuspension(0,0,-.35f,0,0,0);
                Assert.That(f.Body.transform.InverseTransformPoint(rear).y-rearRest.y,Is.GreaterThan(.30f),f.SelectedId+" rear compression");
                Assert.That(Mathf.Abs(f.Body.transform.InverseTransformPoint(front).y-frontRest.y),Is.LessThan(.035f),f.SelectedId+" front unaffected");
                f.SetAxleSuspension(0,0,-.30f,-.30f,0,0);
                Assert.That(f.Body.transform.InverseTransformPoint(front).y-frontRest.y,Is.EqualTo(.30f).Within(.002f));
                Assert.That(f.Body.transform.InverseTransformPoint(rear).y-rearRest.y,Is.EqualTo(.30f).Within(.002f));
                Assert.That(f.SuspensionRegistrationError,Is.LessThan(FleetVehicleView.RegistrationTravelLimit));
                f.SetAxleSuspension(0,0,0,0,0,0);
            }
        }finally{Object.DestroyImmediate(a.gameObject);}
    }
    [Test] public void AirborneBrakeGravityAndDaylightRecovery()
    {
        var a=AhzaKids.Editor.FleetAdventurePreview.CreateConfigured(SceneManager.GetActiveScene());
        try{
            Assert.That(a.Initialize(),Is.True);
            a.Next();a.Paint(4);var original=(Color32)a.Fleet.Body.color;
            Assert.That(a.SelectVehicle(1),Is.True);
            Assert.That(a.Mode,Is.EqualTo(FleetAdventure.Stage.Garage));
            Assert.That(a.SelectVehicle(0),Is.True);
            Assert.That((Color32)a.Fleet.Body.color,Is.EqualTo(original));
            a.Next();Assert.That(a.ChooseWorld(0),Is.True);a.SetPedals(1,0);
            for(int i=0;i<600&&!a.Airborne;i++)a.Advance(.02f);
            Assert.That(a.Airborne,Is.True,"A real axle takeoff must occur");
            a.SetRunning(false);
            float maxCompression=0;
            for(int i=0;i<150;i++){
                a.Advance(.02f);
                if(a.LandingImpactEvents>0)maxCompression=Mathf.Max(maxCompression,(a.FrontTravel+a.RearTravel)*.5f-a.BodyTravel);
                Assert.That(a.FrontSuspensionCompression,Is.InRange(-FleetVehicleView.SuspensionTravel-.0001f,FleetVehicleView.CompressionTravel+.0001f));
                Assert.That(a.RearSuspensionCompression,Is.InRange(-FleetVehicleView.SuspensionTravel-.0001f,FleetVehicleView.CompressionTravel+.0001f));
                Assert.That(a.Fleet.SuspensionRegistrationError,Is.LessThan(FleetVehicleView.RegistrationTravelLimit));
            }
            Assert.That(maxCompression,Is.GreaterThan(.06f),"Landing transfers momentum into sprung chassis compression");
            Assert.That(a.Speed,Is.Zero);
            Assert.That(a.Airborne,Is.False,"Gravity must resolve flight even when horizontal speed is zero");Assert.That(a.LandingImpactEvents,Is.GreaterThan(0));Assert.That(a.LastLandingStrength,Is.GreaterThan(0));
            float stable=a.JumpHeight;
            for(int i=0;i<50;i++)a.Advance(.02f);
            Assert.That(a.JumpHeight,Is.EqualTo(stable).Within(.01f),"Only physical terrain support may remain");
            bool dark=false,dayAgain=false;
            for(int i=0;i<600;i++){a.Advance(.1f);dark|=a.NightAmount>.9f;dayAgain|=dark&&a.NightAmount<.01f;}
            Assert.That(dark&&dayAgain,Is.True,"Night must return to daylight even while stationary");
        }finally{Object.DestroyImmediate(a.gameObject);}
    }
    [Test] public void MechanicalPedalsAndCompactServiceLights()
    {
        var a=AhzaKids.Editor.FleetAdventurePreview.CreateConfigured(SceneManager.GetActiveScene());
        var rt=new RenderTexture(1600,900,24);var tex=new Texture2D(1600,900,TextureFormat.RGBA32,false);var previous=RenderTexture.active;
        try{
            Assert.That(a.Initialize(),Is.True);
            var cam=a.GetComponentInChildren<Camera>();cam.targetTexture=rt;cam.rect=new Rect(0,0,1,1);cam.aspect=16f/9;
            Directory.CreateDirectory("Qualification/out");
            void Capture(string n){cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1600,900),0,0);tex.Apply();File.WriteAllBytes("Qualification/out/"+n+".png",tex.EncodeToPNG());}
            for(int i=0;i<a.Fleet.Count;i++){
                Assert.That(a.SelectVehicle(i),Is.True);
                bool service=a.Fleet.SelectedId=="police"||a.Fleet.SelectedId=="ambulance"||a.Fleet.SelectedId=="fire";
                Assert.That(a.Fleet.HasServiceLight,Is.EqualTo(service));
                if(service){
                    a.Fleet.SetServicePhase(false);Assert.That(a.Fleet.ServiceLightBlue,Is.False);
                    Capture("M94b-"+a.Fleet.SelectedId+"-red");
                    a.Fleet.SetServicePhase(true);Assert.That(a.Fleet.ServiceLightBlue,Is.True);
                    Capture("M94b-"+a.Fleet.SelectedId+"-blue");
                    Assert.That(a.Fleet.transform.Find("Trim").GetComponent<SpriteRenderer>().sprite.name,Is.EqualTo("compact-trim-blue"));
                    a.Fleet.SetServicePhase(false);
                    Assert.That(a.Fleet.transform.Find("Trim").GetComponent<SpriteRenderer>().sprite.name,Is.EqualTo("compact-trim-red"));
                }
            }
            Assert.That(a.SelectVehicle(4),Is.True);a.Next();
            Assert.That(a.PedalFacesVisible,Is.False);
            a.Next();Assert.That(a.ChooseWorld(0),Is.True);Assert.That(a.PedalFacesVisible&&a.PedalsVisible&&a.PedalHousingStable,Is.True);
            Assert.That(a.AlloyPedalArt&&a.PedalHingesStable,Is.True);Assert.That(a.transform.Find("Gas pedal").GetComponent<SpriteRenderer>().sprite.name,Is.EqualTo("joy-alloy-gas-open-base"));Assert.That(a.transform.Find("Brake pedal").GetComponent<SpriteRenderer>().sprite.name,Is.EqualTo("joy-alloy-brake-open-base"));
            Assert.That(a.GasShadowAlpha,Is.EqualTo(.28f).Within(.001f));Assert.That(a.BrakeShadowAlpha,Is.EqualTo(.28f).Within(.001f));
            Capture("M94bPedalsIdle");
            a.SetPedals(1,0);for(int i=0;i<12;i++)a.Advance(.02f);
            Assert.That(a.GasPadTravel,Is.GreaterThan(.16f));Assert.That(a.BrakePadTravel,Is.Zero.Within(.001f));Assert.That(a.PedalHousingStable&&a.PedalsVisible,Is.True);
            Assert.That(a.PedalHingesStable,Is.True);
            Assert.That(a.GasShadowAlpha,Is.Zero);Assert.That(a.BrakeShadowAlpha,Is.EqualTo(.28f).Within(.001f));
            Capture("M94bGasPressed");
            a.SetPedals(0,1);for(int i=0;i<30;i++)a.Advance(.02f);
            Assert.That(a.BrakePadTravel,Is.GreaterThan(.16f));Assert.That(a.GasPadTravel,Is.LessThan(.01f));Assert.That(a.PedalHousingStable&&a.PedalsVisible,Is.True);
            Assert.That(a.PedalHingesStable,Is.True);
            Assert.That(a.BrakeShadowAlpha,Is.Zero);Assert.That(a.GasShadowAlpha,Is.EqualTo(.28f).Within(.01f));
            Capture("M94bBrakePressed");
            float pressedTravel=a.BrakePadTravel;a.SetPedals(0,0);a.Advance(.02f);
            Assert.That(a.BrakePadTravel,Is.GreaterThan(0).And.LessThan(pressedTravel));
            for(int i=0;i<29;i++)a.Advance(.02f);
            Assert.That(a.BrakePadTravel,Is.LessThan(.01f));Assert.That(a.PedalHingesStable,Is.True);Assert.That(a.BrakeShadowAlpha,Is.EqualTo(.28f).Within(.01f));
            bool red=false,blue=false;
            for(int i=0;i<30;i++){a.Advance(.1f);red|=!a.Fleet.ServiceLightBlue;blue|=a.Fleet.ServiceLightBlue;}
            Assert.That(red&&blue,Is.True);
            a.Enter(FleetAdventure.Stage.Garage);Assert.That(a.PedalFacesVisible,Is.False);
        }finally{RenderTexture.active=previous;Object.DestroyImmediate(a.gameObject);rt.Release();Object.DestroyImmediate(rt);Object.DestroyImmediate(tex);}
    }
    [Test] public void SeamlessLivingWorldRouteContinuity()
    {
        var a=AhzaKids.Editor.FleetAdventurePreview.CreateConfigured(SceneManager.GetActiveScene());
        var rt=new RenderTexture(1600,900,24);var tex=new Texture2D(1600,900,TextureFormat.RGBA32,false);var previous=RenderTexture.active;
        try{
            Assert.That(a.Initialize(),Is.True);a.Next();a.Paint(4);var coat=(Color32)a.Fleet.Body.color;
            a.Next();Assert.That(a.ChooseWorld(1),Is.True);Assert.That(a.RouteRegionCount,Is.EqualTo(7));
            var cam=a.GetComponentInChildren<Camera>();cam.targetTexture=rt;cam.rect=new Rect(0,0,1,1);cam.aspect=16f/9;
            Directory.CreateDirectory("Qualification/out");
            void Capture(string n){cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1600,900),0,0);tex.Apply();File.WriteAllBytes("Qualification/out/"+n+".png",tex.EncodeToPNG());}
            a.SetPedals(1,0);
            int[] route={1,0,3,2,4,5,6,1};
            string[] premiumNames={"meadow","city","coast","mountain","snow","rain","desert"};
            for(int k=0;k<route.Length-1;k++){
                Assert.That(a.ActiveRegion,Is.EqualTo(route[k]));
                {var world=a.transform.Find("Driving World");
                    for(int layer=0;layer<(route[k]<3?3:2);layer++){
                        string expected=layer==2?"premium-road":"premium-"+premiumNames[route[k]]+(layer==0?"-far":"-middle");
                        var sa=world.Find("Strip "+layer+" A").GetComponent<SpriteRenderer>();var sb=world.Find("Strip "+layer+" B").GetComponent<SpriteRenderer>();
                        Assert.That(sa.sprite.name,Is.EqualTo(expected));Assert.That(sb.sprite,Is.SameAs(sa.sprite));Assert.That(sa.sprite.rect.size,Is.EqualTo(new Vector2(1600,900)));
                    }Capture("PremiumWorld"+route[k]);
                }if(route[k]>=4){a.Advance(.05f);Assert.That(a.WeatherParticleCount,Is.EqualTo(route[k]==6?0:72));Capture("M144Climate"+route[k]);
                    if(route[k]!=6){
                        var root=a.transform.Find("Driving World");var positions=new System.Collections.Generic.HashSet<Vector2>();
                        for(int q=0;q<144;q++){var particle=root.Find("Weather "+q).GetComponent<SpriteRenderer>();if(particle.enabled)positions.Add((Vector2)particle.transform.localPosition);}
                        Assert.That(positions.Count,Is.EqualTo(72),"Independent particle positions");
                    }
                }
                bool mid=false,climateChecked=false;float climateStart=a.SnowDirtFraction;
                for(int i=0;i<400&&a.ActiveRegion==route[k];i++){
                    double before=a.Distance;a.Advance(.1f);
                    Assert.That(a.Distance,Is.GreaterThanOrEqualTo(before));Assert.That(a.RoadTileSpacing,Is.EqualTo(16).Within(.001f));
                    Assert.That((Color32)a.Fleet.Body.color,Is.EqualTo(coat));Assert.That(a.Mode,Is.EqualTo(FleetAdventure.Stage.Ride));
                    if(!climateChecked&&(route[k]==4||route[k]==5)&&a.RegionDistanceTravelled>150f&&a.ActiveRegion==route[k]){
                        Assert.That(a.DirtLoad,Is.GreaterThan(.15f));
                        if(route[k]==4)Assert.That(a.SnowDirtFraction,Is.GreaterThan(climateStart),"Falling snow gradually changes deposited material");
                        else Assert.That(a.SnowDirtFraction,Is.LessThan(climateStart),"Actual road contacts gradually add mud over snow");
                        var block=new MaterialPropertyBlock();
                        foreach(var wheel in new[]{a.Fleet.RearWheel,a.Fleet.FrontWheel}){
                            wheel.GetComponent<SpriteRenderer>().GetPropertyBlock(block);
                            Assert.That(block.GetFloat("_WheelSnow"),Is.EqualTo(a.SnowDirtFraction).Within(.0001f));
                        }
                        // Multiple runtime paint layers exist; identify the dirt surface by its actual registered sort order.
                        SpriteRenderer dirt=null;
                        foreach(var layer in a.Fleet.Body.GetComponentsInChildren<SpriteRenderer>(true))
                            if(layer.sortingOrder==a.Fleet.Body.sortingOrder+35&&layer.sprite)dirt=layer;
                        Assert.That(dirt,Is.Not.Null);
                        var pixels=dirt.sprite.texture.GetPixels32();int visible=0,matching=0;
                        foreach(var px in pixels)if(px.a>=20){visible++;if(route[k]==4?px.r>180&&px.g>180&&px.b>180:px.r<150&&px.g<120&&px.b<100)matching++;}
                        Assert.That(visible,Is.GreaterThan(0));Assert.That(matching,Is.GreaterThan(0),"Mixed material must retain actual local snow/mud colors");
                        Capture("FIELD1410ClimateDirt"+route[k]);climateChecked=true;
                    }
                    if(!mid&&a.RouteBlend>.4f&&a.RouteBlend<.7f){
                        mid=true;Capture("M10Transition"+k);
                        if(k==0){a.SetRunning(false);for(int j=0;j<30;j++)a.Advance(.1f);
                            float blend=a.RouteBlend;double stopped=a.Distance;
                            for(int j=0;j<10;j++)a.Advance(.1f);
                            Assert.That(a.Distance,Is.EqualTo(stopped));Assert.That(a.RouteBlend,Is.EqualTo(blend));a.SetPedals(1,0);}
                    }
                }
                Assert.That(mid,Is.True);if(route[k]==4||route[k]==5)Assert.That(climateChecked,Is.True);Assert.That(a.ActiveRegion,Is.EqualTo(route[k+1]));Assert.That(a.Speed,Is.GreaterThan(0));
                if(k==1)Capture("M10Mountain");
            }
        }finally{RenderTexture.active=previous;Object.DestroyImmediate(a.gameObject);rt.Release();Object.DestroyImmediate(rt);Object.DestroyImmediate(tex);}
    }
    [Test] public void WheelStudioChoicesAndFixedReflection()
    {
        var a=AhzaKids.Editor.FleetAdventurePreview.CreateConfigured(SceneManager.GetActiveScene());
        var rt=new RenderTexture(1600,900,24);var tex=new Texture2D(1600,900,TextureFormat.RGBA32,false);var previous=RenderTexture.active;
        try{
            Assert.That(a.Initialize(),Is.True);a.Next();Assert.That(a.WheelOptionCount,Is.EqualTo(11));Assert.That(a.GarageWorkshopVisible,Is.True);
            var backdrop=a.transform.Find("Fleet Garage/Colorful workshop backdrop");Assert.That(backdrop,Is.Not.Null);var art=backdrop.GetComponent<SpriteRenderer>().sprite;Assert.That(art.name,Is.EqualTo("premium-workshop"));Assert.That(art.rect.size,Is.EqualTo(new Vector2(1536,864)));
            var cam=a.GetComponentInChildren<Camera>();cam.targetTexture=rt;cam.rect=new Rect(0,0,1,1);cam.aspect=16f/9;
            Directory.CreateDirectory("Qualification/out");
            void Capture(string n){cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1600,900),0,0);tex.Apply();File.WriteAllBytes("Qualification/out/"+n+".png",tex.EncodeToPNG());}
            Assert.That(a.PaintOptionCount,Is.EqualTo(18));Assert.That(a.transform.Find("Garage option 0 0").GetComponent<SpriteRenderer>().sprite.name,Is.EqualTo("garage-circle"));Assert.That(a.VisibleGarageChoices,Is.EqualTo(18));Assert.That(a.GarageControlsDisjoint,Is.True);Capture("M144GarageColor");
            var press=typeof(FleetAdventure).GetMethod("Press",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);var button=a.transform.Find("Garage category 0");Assert.That(button,Is.Not.Null);var rest=button.localPosition;int clicks=a.ButtonPressEvents;Assert.That((bool)press.Invoke(a,new object[]{(Vector2)cam.WorldToScreenPoint(button.position)}),Is.True);a.Advance(.035f);Assert.That(button.localPosition.y,Is.LessThan(rest.y));Assert.That(a.ButtonPressEvents,Is.EqualTo(clicks+1));a.Advance(.1f);a.Advance(.1f);Assert.That(button.localPosition,Is.EqualTo(rest));
            a.Paint(17);Assert.That(a.SelectGarageCategory(1),Is.True);Assert.That(a.VisibleGarageChoices,Is.EqualTo(11));Assert.That(a.GarageControlsDisjoint,Is.True);Capture("M144GarageWheel");
            Assert.That(a.SelectGarageCategory(2),Is.True);Assert.That(a.VisibleGarageChoices,Is.EqualTo(5));Assert.That(a.GarageControlsDisjoint,Is.True);Capture("M144GarageSticker");Assert.That(a.SelectSticker(1),Is.False);
            Assert.That(a.SelectGarageCategory(1),Is.True);
            string[] legacy={"sport","offroad","candy","star"};for(int i=0;i<legacy.Length;i++){Assert.That(a.SelectWheel(i+1),Is.True);Assert.That(a.Fleet.WheelStyleId,Is.EqualTo("joy-wheel-"+legacy[i]));Assert.That(a.Fleet.CgiWheelActive,Is.True);a.Fleet.SetWheelAngle(95);Assert.That(a.Fleet.WheelShineStationary,Is.True);}
            string[] names={"turbo","rally","mesh","trail","aero","royal"};
            for(int i=0;i<names.Length;i++){
                Assert.That(a.SelectWheel(i+5),Is.True);Assert.That(a.Fleet.WheelStyleId,Is.EqualTo("wheel-studio-"+names[i]));Assert.That(a.Fleet.CgiWheelActive,Is.True);Assert.That(a.Fleet.WheelShineStationary,Is.True);
                Capture("M11Wheel"+i);
            }
            a.CycleWheel();Assert.That(a.WheelChoice,Is.Zero);
            Assert.That(a.SelectWheel(6),Is.True);int original=a.Fleet.SelectedIndex;
            Assert.That(a.SelectVehicle((original+1)%a.Fleet.Count),Is.True);Assert.That(a.WheelChoice,Is.Zero);
            Assert.That(a.SelectVehicle(original),Is.True);Assert.That(a.WheelChoice,Is.EqualTo(6));
            a.Fleet.SetWheelAngle(95);Assert.That(a.Fleet.WheelShineStationary,Is.True);Capture("M11WheelRotated");
            a.Next();Assert.That(a.ChooseWorld(0),Is.True);a.SetPedals(1,0);
            for(int i=0;i<160;i++){a.Advance(.05f);Assert.That(a.Fleet.WheelShineStationary,Is.True);}
            Assert.That(a.WheelChoice,Is.EqualTo(6));Assert.That(a.Fleet.WheelStyleId,Is.EqualTo("wheel-studio-rally"));
            Assert.That(a.SelectWheel(0),Is.False);Capture("M11Ride");
        }finally{RenderTexture.active=previous;Object.DestroyImmediate(a.gameObject);rt.Release();Object.DestroyImmediate(rt);Object.DestroyImmediate(tex);}
    }
    [Test] public void LivingDriveEffectsAndStickerPlacement()
    {
        var a=AhzaKids.Editor.FleetAdventurePreview.CreateConfigured(SceneManager.GetActiveScene());
        var rt=new RenderTexture(1600,900,24);var tex=new Texture2D(1600,900,TextureFormat.RGBA32,false);var previous=RenderTexture.active;
        try{
            Assert.That(a.Initialize(),Is.True);a.Next();Assert.That(a.StickerOptionCount,Is.EqualTo(6));Assert.That(a.StickerClippingActive,Is.True);
            var cam=a.GetComponentInChildren<Camera>();cam.targetTexture=rt;cam.rect=new Rect(0,0,1,1);cam.aspect=16f/9;
            Directory.CreateDirectory("Qualification/out");
            void Capture(string n){cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1600,900),0,0);tex.Apply();File.WriteAllBytes("Qualification/out/"+n+".png",tex.EncodeToPNG());}
            Vector3 FindPoint(){for(int y=90;y<300;y+=30)for(int x=200;x<700;x+=30){var p=a.Fleet.Body.transform.TransformPoint(new Vector3((x-450)/100f,(200-y)/100f,0));if(a.PlaceSticker(p))return p;}throw new System.Exception("No sticker surface");}
            Assert.That(a.SelectSticker(3),Is.True);var p=FindPoint();
            Assert.That(a.SelectSticker(4),Is.True);Assert.That(a.PlaceSticker(p),Is.True);
            Assert.That(a.PlacedStickerCount,Is.EqualTo(2));Assert.That(a.MoveSticker(1,p),Is.True);Assert.That(a.UndoSticker(),Is.True);
            Assert.That(a.PlaceSticker(p),Is.True);var local=a.StickerLocalPosition(0);Capture("M12StickerStudio");
            int index=a.Fleet.SelectedIndex;Assert.That(a.SelectVehicle((index+1)%a.Fleet.Count),Is.True);Assert.That(a.PlacedStickerCount,Is.Zero);
            Assert.That(a.SelectVehicle(index),Is.True);Assert.That(a.PlacedStickerCount,Is.EqualTo(2));Assert.That(a.StickerLocalPosition(0),Is.EqualTo(local));
            a.Next();Assert.That(a.ChooseWorld(0),Is.True);for(int i=0;i<15;i++)a.Advance(.1f);Assert.That(a.SmokeCount,Is.GreaterThan(0));Assert.That(a.HeadlightAlpha,Is.Zero);int idle=a.SmokeEmissions;Capture("M12IdleSmoke");
            a.SetPedals(1,0);for(int i=0;i<15;i++)a.Advance(.1f);Assert.That(a.SmokeEmissions-idle,Is.GreaterThan(idle));Capture("M12ThrottleSmoke");
            bool mud=false,hole=false,night=false;
            for(int i=0;i<600;i++){
                a.Advance(.1f);
                Assert.That(a.SmokeCount,Is.LessThanOrEqualTo(12));Assert.That(a.SplashCount,Is.LessThanOrEqualTo(24));
                if(!mud&&a.MudSplashEvents>0&&a.SplashCount>0){mud=true;Capture("M12MudSplash");}
                if(!hole&&a.PotholeSplashEvents>0&&a.SplashCount>0){hole=true;Capture("M12PotholeSplash");}
                if(!night&&a.HeadlightAlpha>.6f){night=true;Capture("M12NightLamps");}
            }
            Assert.That(mud&&hole&&night,Is.True);Assert.That(a.PlacedStickerCount,Is.EqualTo(2));Assert.That(a.StickerLocalPosition(0),Is.EqualTo(local));
            a.Next();Assert.That(a.SmokeCount+a.SplashCount,Is.Zero);Assert.That(a.HeadlightAlpha,Is.Zero);Assert.That(a.PlacedStickerCount,Is.EqualTo(2));
        }finally{RenderTexture.active=previous;Object.DestroyImmediate(a.gameObject);rt.Release();Object.DestroyImmediate(rt);Object.DestroyImmediate(tex);}
    }
    [Test] public void DriverWardrobeCombinationAndContinuity()
    {
        var a=AhzaKids.Editor.FleetAdventurePreview.CreateConfigured(SceneManager.GetActiveScene());
        var rt=new RenderTexture(1600,900,24);var tex=new Texture2D(1600,900,TextureFormat.RGBA32,false);var previous=RenderTexture.active;
        try{
            Assert.That(a.Initialize(),Is.True);a.Next();a.OpenWardrobe();
            Assert.That(a.StandingWardrobeVisible&&a.DriverOutfitMatches,Is.True);
            var cam=a.GetComponentInChildren<Camera>();cam.targetTexture=rt;cam.rect=new Rect(0,0,1,1);cam.aspect=16f/9;
            Directory.CreateDirectory("Qualification/out");
            void Capture(string n){cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1600,900),0,0);tex.Apply();File.WriteAllBytes("Qualification/out/"+n+".png",tex.EncodeToPNG());}
            Transform Direct(Transform parent,string name){foreach(Transform child in parent)if(child.name==name)return child;Assert.Fail("Missing "+name);return null;}
            var seated=Direct(a.Fleet.Body.transform,"Pengemudi / rig");var standing=Direct(a.transform,"Standing character / dress-up");
            var driver=seated.GetComponentInChildren<SpriteRenderer>(true);var full=standing.GetComponentInChildren<SpriteRenderer>(true);
            Assert.That(seated.GetComponentsInChildren<SpriteRenderer>(true).Length,Is.EqualTo(1));
            Assert.That(standing.GetComponentsInChildren<SpriteRenderer>(true).Length,Is.EqualTo(1));
            Assert.That(seated.GetComponentsInChildren<UnityEngine.Rendering.SortingGroup>(true),Is.Empty);
            Assert.That(standing.GetComponentsInChildren<UnityEngine.Rendering.SortingGroup>(true),Is.Empty);
            Assert.That(driver.sortingOrder,Is.LessThan(a.Fleet.Body.sortingOrder));Assert.That(a.DriverCabinMasked,Is.True);Assert.That(full.sortingOrder,Is.EqualTo(6));
            Capture("M13WardrobeDefault");Assert.That(a.SelectLook(1),Is.False,"Unowned clothing must be purchased at roadside shop");
            a.Next();a.Next();Assert.That(a.ChooseWorld(1),Is.True);Assert.That(a.ShopNearby,Is.False);a.SetPedals(1,0);
            for(int i=0;i<1600&&!a.ShopNearby;i++)a.Advance(.02f);
            Assert.That(a.ShopNearby,Is.True);Assert.That(a.Distance,Is.InRange(45d,47d),"City boutique should be discoverable as its building enters view");Assert.That(a.RequestShopStop(),Is.True);
            for(int i=0;i<180&&a.Mode==FleetAdventure.Stage.Ride;i++)a.Advance(.02f);
            Assert.That(a.Mode,Is.EqualTo(FleetAdventure.Stage.Shop));Assert.That(a.Speed,Is.Zero);Assert.That(a.StandingWardrobeVisible,Is.True);
            int balance=a.Coins;
            var press=typeof(FleetAdventure).GetMethod("Press",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
            void TapOutfitAction(int i){var plate=Direct(a.transform,"Outfit action plate "+i);Assert.That(plate.GetComponent<SpriteRenderer>().enabled,Is.True);Assert.That((bool)press.Invoke(a,new object[]{(Vector2)cam.WorldToScreenPoint(plate.position)}),Is.True);a.Advance(.1f);}
            TapOutfitAction(1);Assert.That(a.Coins,Is.EqualTo(balance-4));Assert.That(a.OwnsLook(0,1),Is.True);
            TapOutfitAction(1);Assert.That(a.Coins,Is.EqualTo(balance-4),"No duplicate charge");
            Assert.That(driver.sprite.name,Does.StartWith("look-0-1-driving"));Assert.That(full.sprite.name,Is.EqualTo("look-0-1-standing"));Capture("M13Wardrobe1");
            Assert.That(a.SelectLook(2),Is.True);Assert.That(a.DriverOutfitMatches,Is.True);Capture("M13Wardrobe2");
            Assert.That(a.ChooseCharacter(1),Is.True);Assert.That(a.LookChoice,Is.Zero);Assert.That(a.DriverOutfitMatches,Is.True);Capture("FIELD158Musang");Capture("M13Wardrobe3");
            Assert.That(a.ChooseCharacter(0),Is.True);Assert.That(a.SelectLook(2),Is.True);Capture("M14WardrobeMixed");
            double stopped=a.Distance;a.Next();Assert.That(a.Mode,Is.EqualTo(FleetAdventure.Stage.Ride));Assert.That(a.Distance,Is.EqualTo(stopped));Assert.That(a.DriverOutfitMatches,Is.True);Capture("M13WardrobeRide");
            // Repeated activation transitions must render without a native sorting assertion.
            for(int pass=0;pass<2;pass++){
                a.Enter(FleetAdventure.Stage.Shop);Assert.That(a.StandingWardrobeVisible,Is.True);cam.Render();
                a.Next();Assert.That(a.Mode,Is.EqualTo(FleetAdventure.Stage.Ride));Assert.That(a.Distance,Is.EqualTo(stopped));Assert.That(a.DriverOutfitMatches,Is.True);cam.Render();
            }
            a.ReturnToGarage();if(a.Mode==FleetAdventure.Stage.Wash)a.OpenWorkshop();
            string purchased=a.CaptureCustomization();int remaining=a.Coins;
            a.Enter(FleetAdventure.Stage.Select);Assert.That(a.RestoreCustomization(purchased),Is.True);
            Assert.That(a.Coins,Is.EqualTo(remaining));Assert.That(a.OwnsLook(0,1)&&a.OwnsLook(0,2),Is.True);
            Assert.That(a.LookChoice,Is.EqualTo(2));Assert.That(a.DriverOutfitMatches,Is.True);
            Assert.That(a.RestoreCustomization(purchased.Replace("\"coins\":"+remaining,"\"coins\":-1")),Is.False);
            a.Next();
            for(int car=0;car<a.Fleet.Count;car++){
                Assert.That(a.SelectVehicle(car),Is.True);a.OpenWardrobe();
                for(int character=0;character<2;character++){Assert.That(a.ChooseCharacter(character),Is.True);Assert.That(a.SelectLook(0),Is.True);Assert.That(a.DriverOutfitMatches,Is.True);if(character==0){for(int look=1;look<3;look++){Assert.That(a.SelectLook(look),Is.True);Assert.That(a.DriverOutfitMatches,Is.True);}}}
                a.Next();
            }
        }finally{RenderTexture.active=previous;Object.DestroyImmediate(a.gameObject);rt.Release();Object.DestroyImmediate(rt);Object.DestroyImmediate(tex);}
    }
    [Test] public void FinalGarageCustomizationRoundTrip()
    {
        FleetAdventure a=null,b=null;
        try{
            a=AhzaKids.Editor.FleetAdventurePreview.CreateConfigured(SceneManager.GetActiveScene());
            Assert.That(a.Initialize(),Is.True);Assert.That(a.SelectVehicle(3),Is.True);a.Next();a.Paint(5);
            Assert.That(a.SelectWheel(10),Is.True);Assert.That(a.SelectSticker(6),Is.True);
            Vector3 spot=Vector3.zero;bool placed=false;
            for(int y=90;y<300&&!placed;y+=30)for(int x=200;x<700&&!placed;x+=30){
                spot=a.Fleet.Body.transform.TransformPoint(new Vector3((x-450)/100f,(200-y)/100f,0));placed=a.PlaceSticker(spot);
            }
            Assert.That(placed,Is.True);var local=a.StickerLocalPosition(0);var color=(Color32)a.Fleet.Body.color;
            a.CycleUpgrade();Assert.That(a.UpgradeChoice,Is.Zero);
            a.CycleUpgrade();Assert.That(a.UpgradeChoice,Is.Zero);a.CycleUpgrade();Assert.That(a.UpgradeChoice,Is.Zero);
            a.OpenWardrobe();Assert.That(a.ChooseCharacter(1),Is.True);for(int i=0;i<a.WardrobeSlotCount;i++)Assert.That(a.SetWardrobe(i,i%3+1),Is.True);
            a.Next();Assert.That(a.SelectVehicle(0),Is.True);a.Paint(1);
            string snapshot=a.CaptureCustomization();Assert.That(snapshot.Length,Is.GreaterThan(0));
            b=AhzaKids.Editor.FleetAdventurePreview.CreateConfigured(SceneManager.GetActiveScene());Assert.That(b.Initialize(),Is.True);
            Assert.That(b.RestoreCustomization(snapshot),Is.True);Assert.That(b.WheelChoice,Is.Zero);
            Assert.That((Color32)b.Fleet.Body.color,Is.EqualTo((Color32)a.Fleet.Body.color));
            Assert.That(b.SelectVehicle(3),Is.True);Assert.That(b.CharacterChoice,Is.EqualTo(1));Assert.That(b.WheelChoice,Is.EqualTo(10));Assert.That(b.StickerChoice,Is.EqualTo(6));
            Assert.That(b.PlacedStickerCount,Is.EqualTo(1));Assert.That(Vector3.Distance(b.StickerLocalPosition(0),local),Is.LessThan(.0001f));
            Assert.That((Color32)b.Fleet.Body.color,Is.EqualTo(color));Assert.That(b.DriverOutfitMatches,Is.True);
            for(int i=0;i<b.WardrobeSlotCount;i++)Assert.That(b.WardrobeChoice(i),Is.EqualTo(i%3+1));
            Assert.That(b.RestoreCustomization(snapshot.Replace("[1,2,3,1,2,3,1,2]","[1,2,3,1,2,3]")),Is.True);Assert.That(b.WardrobeChoice(6)+b.WardrobeChoice(7),Is.Zero);Assert.That(b.RestoreCustomization(snapshot),Is.True);
            Assert.That(b.UpgradeChoice,Is.Zero);Assert.That(b.SelectVehicle(4),Is.True);Assert.That(b.WheelChoice+b.PlacedStickerCount+b.DriverAccessoryCount,Is.Zero);
            Assert.That(b.RestoreCustomization("{\"schema\":99,\"vehicles\":[]}"),Is.False);
            Assert.That(b.RestoreCustomization(snapshot.Replace("\"wheel\":10","\"wheel\":999")),Is.False);
            Assert.That(b.SelectVehicle(3),Is.True);Assert.That(b.WheelChoice,Is.EqualTo(10));
            Assert.That(b.RestoreCustomization(snapshot.Replace("\"upgrade\":0","\"upgrade\":2")),Is.True);Assert.That(b.UpgradeChoice,Is.Zero);
        }finally{if(a)Object.DestroyImmediate(a.gameObject);if(b)Object.DestroyImmediate(b.gameObject);}
    }
}
