using System;
using System.Collections.Generic;
using UnityEngine;

namespace AhzaKids
{
    // One vehicle view and one per-vehicle customization state across activities and app sessions.
    // The outdoor tile transforms and feedback pool are allocated once.
    [DisallowMultipleComponent]
    public sealed class FleetAdventure : MonoBehaviour
    {
        public enum Stage { Select,Garage,Ride,Wash,WorldSelect,Wardrobe,Shop }
        public enum WashTool { Sponge,Rinse }
        [SerializeField] Camera view;
        [SerializeField] Sprite garageBackground,platform,home,next;
        [SerializeField] Sprite[] paintIcons,wheelStyles,decals,upgrades;
        static readonly Color32[] Palette={new Color32(248,56,56,255),new Color32(248,136,40,255),new Color32(248,200,40,255),new Color32(168,248,72,255),new Color32(8,184,248,255),new Color32(168,120,248,255),new Color32(255,92,157,255),new Color32(255,178,209,255),new Color32(255,104,85,255),new Color32(255,163,89,255),new Color32(255,225,92,255),new Color32(40,196,118,255),new Color32(38,213,192,255),new Color32(50,144,252,255),new Color32(88,94,225,255),new Color32(179,73,226,255),new Color32(247,248,255,255),new Color32(255,205,152,255)};
        const float Tile=16,Period=72,CarX=-2.15f,Ground=-2.85f,MudAt=18,RampAt=32,RideScale=.70f;
        const float SnowInterval=1.0f,RampWidth=4.2f,RampHeight=.78f;
        static readonly float[] Potholes={8,24,44,52,64};
        readonly SpriteRenderer[] potholes=new SpriteRenderer[Potholes.Length];
        readonly SpriteRenderer[] potholeLips=new SpriteRenderer[Potholes.Length];
        readonly Sprite[] potholeLipArt=new Sprite[Potholes.Length];
        static readonly float[] HoleWidths={1.8f,1.25f,2.35f,1.48f,2.05f},HoleDepths={.17f,.11f,.23f,.14f,.19f},MudPositions={MudAt,39f,59f},MudWidths={3.06f,1.84f,2.45f};
        readonly SpriteRenderer[] puddles=new SpriteRenderer[MudPositions.Length];
        public int RoadObstacleVariants=>potholes.Length+puddles.Length;
        sealed class Strip { public SpriteRenderer a,b; public float offset,ratio; }
        sealed class Control { public SpriteRenderer sprite,shadow,art; public Vector3 rest,artRest; public float pulse; public int modes; public Action action; }
        Control pendingControl;float pendingControlTime;
        public int ButtonPressEvents{get;private set;}
        sealed class Sticker { public int art; public Vector3 position; }
        const int StickerCapacity=24;
        sealed class State { public int paint=-1,wheel,sticker,upgrade,character,look; public BrightPlayPaint mask,dirt; public int seeded; public float snowExposure;public int dirtContacts; public readonly List<Sticker> stickers=new List<Sticker>(StickerCapacity); public readonly int[] outfit=new int[FleetWardrobeArt.Slots]; }
        readonly SpriteRenderer[] stickerLayers=new SpriteRenderer[StickerCapacity];
        SpriteMask decalMask;
        public bool StickerClippingActive=>decalMask&&decalMask.sprite==fleet.PaintMask&&decalMask.isCustomRangeActive&&stickerLayers[0].maskInteraction==SpriteMaskInteraction.VisibleInsideMask;
        SpriteRenderer workshopBackdrop,garageTrayBackground,showroomNameplate,stickerGhost,homeShadow,hornShadow;
        readonly SpriteRenderer[] garageTabs=new SpriteRenderer[3];
        sealed class GarageCell { public int category,index;public SpriteRenderer hit,art; }
        readonly List<GarageCell> garageCells=new List<GarageCell>(40);
        Texture2D garageTileTexture,garagePanelTexture,garageColorTexture;Sprite garageTile,garagePanel,garageColor;
        readonly List<Sprite> garageTabArt=new List<Sprite>(3);
        int garageCategory,stickerDrag=-1;
        bool paletteDrag;
        public int PaintOptionCount=>Palette.Length;
        public int VisibleGarageChoices { get {int n=0;foreach(var c in garageCells)if(c.hit.enabled)n++;return n;} }
        public int GarageCategory=>garageCategory;
        public bool GarageWorkshopVisible=>workshopBackdrop&&workshopBackdrop.enabled&&workshopBackdrop.gameObject.activeInHierarchy;
        public bool SelectGarageCategory(int category){if(!ready||Mode!=Stage.Garage||category<0||category>=3)return false;garageCategory=category;RefreshGarageTray();return true;}
        FleetDriveEffects driveEffects;
        public int SmokeCount=>driveEffects?.SmokeCount??0;
        public int SplashCount=>driveEffects?.SplashCount??0;
        public int SmokeEmissions=>driveEffects?.SmokeEmissions??0;
        public int MudSplashEvents=>driveEffects?.MudEvents??0;
        public int PotholeSplashEvents=>driveEffects?.PotholeEvents??0;
        public float HeadlightAlpha=>driveEffects?.HeadlightAlpha??0;
        public float BrakeLightAlpha=>driveEffects?.BrakeLightAlpha??0;
        public float MusicTargetGain=>FleetAudio.StageGain(Mode);
        public int StickerOptionCount=>decals?.Length??0;
        public int PlacedStickerCount=>ready?states[fleet.SelectedIndex].stickers.Count:0;
        public Vector3 StickerLocalPosition(int i)=>states[fleet.SelectedIndex].stickers[i].position;
        readonly List<Control> controls=new List<Control>(64);
        const string SaveKey="AhzaKids.Fleet.Customization.v1";
        const int SaveLimit=65536;
        bool saveDirty;
        float saveDelay;
        [Serializable] sealed class SavedSticker { public int art; public float x,y; }
        [Serializable] sealed class SavedVehicle {
            public string id;public int paint=-1,wheel,sticker,upgrade,character,look;
            public int[] outfit;public SavedSticker[] stickers;
        }
        [Serializable] sealed class SavedGarage { public int schema,shopVersion,coins,kittenOwned,musangOwned;public float coinProgress;public SavedVehicle[] vehicles; }
        public string CaptureCustomization()
        {
            if(!ready)return "";
            var data=new SavedGarage{schema=1,shopVersion=4,coins=coins,kittenOwned=ownedLooks[0],musangOwned=ownedLooks[1],coinProgress=coinProgress,vehicles=new SavedVehicle[states.Length]};
            for(int i=0;i<states.Length;i++){
                var st=states[i];var v=new SavedVehicle{id=fleet.VehicleIdAt(i),paint=st.paint,wheel=st.wheel,sticker=st.sticker,upgrade=st.upgrade,character=st.character,look=st.look,outfit=(int[])st.outfit.Clone(),stickers=new SavedSticker[st.stickers.Count]};
                for(int k=0;k<v.stickers.Length;k++){var t=st.stickers[k];v.stickers[k]=new SavedSticker{art=t.art,x=t.position.x,y=t.position.y};}
                data.vehicles[i]=v;
            }
            return JsonUtility.ToJson(data);
        }
        static bool Finite(float x)=>!float.IsNaN(x)&&!float.IsInfinity(x);
        // Validate the entire bounded snapshot before applying any data. Unknown/corrupt versions
        // leave the current garage usable. Vehicle IDs, not mutable array order, own each outfit.
        public bool RestoreCustomization(string json)
        {
            if(!ready||Mode!=Stage.Select||string.IsNullOrEmpty(json)||json.Length>SaveLimit)return false;
            SavedGarage data;
            try{data=JsonUtility.FromJson<SavedGarage>(json);}catch(ArgumentException){return false;}
            if(data==null||data.schema!=1||data.vehicles==null||data.vehicles.Length>states.Length)return false;
            if(data.shopVersion<0||data.shopVersion>4)return false;
            int ownedLimit=data.shopVersion==1?7:data.shopVersion==2?15:data.shopVersion==3?63:(1<<FleetLookArt.Count)-1;
            if(data.shopVersion>0&&(data.coins<0||data.coins>999||!Finite(data.coinProgress)||data.coinProgress<0||data.coinProgress>=CoinInterval||data.kittenOwned<1||data.kittenOwned>ownedLimit||(data.kittenOwned&1)==0||data.musangOwned<1||data.musangOwned>ownedLimit||(data.musangOwned&1)==0))return false;
            var indices=new int[data.vehicles.Length];var seen=new bool[states.Length];
            for(int i=0;i<data.vehicles.Length;i++){
                var v=data.vehicles[i];if(v==null||string.IsNullOrEmpty(v.id))return false;
                int index=-1;for(int k=0;k<states.Length;k++)if(fleet.VehicleIdAt(k)==v.id){index=k;break;}
                if(index<0||seen[index]||v.paint< -1||v.paint>=Palette.Length||v.wheel<0||v.wheel>=WheelOptionCount||v.sticker<0||v.sticker>StickerOptionCount||v.upgrade<0||v.upgrade>2||v.character<0||v.character>1||v.outfit==null||(v.outfit.Length!=6&&v.outfit.Length!=WardrobeSlotCount)||v.stickers==null||v.stickers.Length>StickerCapacity)return false;
                if(v.look<0||v.look>=FleetLookArt.Count||data.shopVersion>0&&(((v.character==0?data.kittenOwned:data.musangOwned)&(1<<v.look))==0))return false;
                foreach(int n in v.outfit)if(n<0||n>FleetWardrobeArt.Variants)return false;
                foreach(var t in v.stickers)if(t==null||t.art<1||t.art>StickerOptionCount||!Finite(t.x)||!Finite(t.y)||Mathf.Abs(t.x)>5.5f||Mathf.Abs(t.y)>3f)return false;
                indices[i]=index;seen[index]=true;
            }
            if(data.shopVersion>0){coins=data.coins;ownedLooks[0]=data.kittenOwned;ownedLooks[1]=data.musangOwned;coinProgress=data.coinProgress;}
            else{coins=12;ownedLooks[0]=ownedLooks[1]=1;coinProgress=0;}
            for(int i=0;i<data.vehicles.Length;i++){
                var v=data.vehicles[i];var st=states[indices[i]];
                st.paint=v.paint;st.wheel=v.wheel;st.sticker=v.sticker==1?0:v.sticker;
                st.character=v.character;st.look=data.shopVersion>0?v.look:0;
                st.upgrade=0; // legacy rocket and spoiler are retired; preserve snapshot schema
                Array.Clear(st.outfit,0,st.outfit.Length);Array.Copy(v.outfit,st.outfit,v.outfit.Length);st.stickers.Clear();
                foreach(var t in v.stickers)if(t.art!=1)st.stickers.Add(new Sticker{art=t.art,position=new Vector3(t.x,t.y,0)});
            }
            ApplySavedPaint();FitDriverAndAccessories();return true;
        }
        void ApplySavedPaint(){int paint=states[fleet.SelectedIndex].paint;if(paint<0)fleet.ClearPaint();else fleet.SetPaint(Palette[paint]);}
        void MarkCustomizationChanged(){if(Application.isPlaying){saveDirty=true;saveDelay=.75f;}}
        void SaveCustomization()
        {
            if(!Application.isPlaying||!ready||!saveDirty)return;
            try{PlayerPrefs.SetString(SaveKey,CaptureCustomization());PlayerPrefs.Save();saveDirty=false;}
            catch(Exception e){saveDelay=5f;Debug.LogWarning("Local garage save deferred: "+e.GetType().Name,this);}
        }
        readonly Strip[] strips=new Strip[3];
        readonly Strip[] incomingStrips=new Strip[3];
        FleetSceneryMotion incomingScenery;
        static readonly int[] RouteOrder={1,0,3,2,4,5,6};
        const float RegionDistance=Period*3,TransitionDistance=36f;
        int routeIndex;float regionDistance,routeBlend;bool routeTransition;
        public int ActiveRegion=>RouteOrder[routeIndex];
        public int IncomingRegion=>RouteOrder[(routeIndex+1)%RouteOrder.Length];
        public float RouteBlend=>routeBlend;
        public float RegionDistanceTravelled=>regionDistance;
        public int RouteRegionCount=>RouteOrder.Length;
        public const float PedalCompression=.18f,PedalTopNarrowing=.14f;
        Material pedalMaterial,farDepthMaterial,middleDepthMaterial,premiumNightMaterial;
        SpriteRenderer garageNavShadow;
        const int WeatherCapacity=144;
        readonly SpriteRenderer[] weather=new SpriteRenderer[WeatherCapacity];
        Sprite weatherDot;Texture2D weatherTexture;float weatherClock;
        struct WeatherDrop { public float x,y,depth,phase,speed,drift,size,opacity;public uint rng; }
        readonly WeatherDrop[] weatherDrops=new WeatherDrop[WeatherCapacity];
        public int WeatherParticleCount{get{int count=0;foreach(var p in weather)if(p&&p.enabled)count++;return count;}}
        public bool LayerDepthActive=>farDepthMaterial&&middleDepthMaterial;
        MaterialPropertyBlock pedalProperties;
        static readonly int PressId=Shader.PropertyToID("_Press");
        State[] states;
        FleetVehicleView fleet;
        Transform outdoor,garage,map;
        Sprite[][] worlds;
        SpriteRenderer gasPedal,brakePedal,gasFace,brakeFace,gasShadow,brakeShadow,wheelButton,worldButton,stageHeading,carLabel;
        public float GasShadowAlpha=>gasShadow?gasShadow.color.a:0;
        public float BrakeShadowAlpha=>brakeShadow?brakeShadow.color.a:0;
        public float GasPadTravel=>gasFace?PedalCompression*pedalGasVisual:0;
        public float BrakePadTravel=>brakeFace?PedalCompression*pedalBrakeVisual:0;
        public bool PedalHousingStable=>gasPedal&&brakePedal&&gasPedal.transform.localScale==gasScale&&brakePedal.transform.localScale==brakeScale;
        public bool PedalFacesVisible=>gasFace&&brakeFace&&gasFace.enabled&&brakeFace.enabled;
        public bool AlloyPedalArt=>gasPedal&&brakePedal&&gasFace&&brakeFace&&gasPedal.sprite.name=="joy-alloy-gas-open-base"&&brakePedal.sprite.name=="joy-alloy-brake-open-base"&&gasFace.sprite.name=="alloy-gas-face"&&brakeFace.sprite.name=="alloy-brake-face";
        public bool PedalHingesStable=>HingeStable(gasFace)&&HingeStable(brakeFace);
        static bool HingeStable(SpriteRenderer face)=>face&&face.transform.localPosition==Vector3.zero&&face.transform.localScale==Vector3.one;
        Sprite[] stageTitles,carTitles;
        FleetDriverMotion driver;
        FleetStandingWardrobe wardrobePreview;
        SpriteRenderer wardrobeRoom;
        FleetLookArt lookArt;
        SpriteRenderer shopStop,shopSign,shopGuidePlate,selectNext,dealerExit,garageWashShortcut,washWorkshopShortcut,previousCarControl,nextCarControl;
        TextMesh shopStopText,coinText,shopTitle;
        Material boutiqueMaterial;
        TextMesh reverseCaption;
        float reverseHold;bool reversing,allowReverse;
        double routeTravel,routeHighWater;
        public bool Reversing=>ready&&Mode==Stage.Ride&&reversing;
        public float SignedSpeed=>reversing?-speed:speed;
        public bool DriverCabinMasked=>driver!=null&&driver.CabinMasked;
        public bool BoutiqueVisible=>shopSign&&shopSign.enabled&&shopSign.gameObject.activeInHierarchy;
        readonly SpriteRenderer[] lookCards=new SpriteRenderer[FleetLookArt.Count];
        readonly int[] rackIds=new int[FleetLookArt.Count];
        SpriteRenderer rackAction,rackLeft,rackRight;
        Sprite rackGreen,rackAmber;
        TextMesh rackName,rackActionText;
        int rackCount,rackFocus=-1,rackTap=-1,rackTextFocus=-1;
        float rackPosition,rackVelocity,rackStartX,rackLastX,rackLastMotion,openingTime;
        bool rackPointer,rackMoved,rackSnap;
        const float RackCenter=3.48f,RackStep=.48f,RackRadius=3.38f,RackDragScale=.72f,RackVisible=2.65f;
        int RackIndex(int index)=>((index%rackCount)+rackCount)%rackCount;
        int RackFocusedId=>rackCount>0?rackIds[RackIndex(Mathf.RoundToInt(rackPosition))]:-1;
        bool RackEligible(int i)=>i!=FleetLookArt.Winter||OwnsLook(CharacterChoice,i)||(Mode==Stage.Shop&&WinterStock);
        float RackDistance(int slot)=>Mathf.Repeat(slot-rackPosition+rackCount*.5f,rackCount)-rackCount*.5f;
        void ResetRackPointer(){rackPointer=rackMoved=false;rackTap=-1;rackVelocity=0;rackSnap=false;}
        readonly int[] ownedLooks={1,1};
        int coins=12;float coinProgress;bool shopStopping,shopWasNearby;
        SpriteRenderer invitationPanel,invitationIllustration,invitationNo,invitationYes,invitationClickFace;
        TextMesh invitationClickText;
        float invitationClickTime;
        Color invitationClickInk;
        const float InvitationClickSeconds=.16f;
        TextMesh invitationTitle,invitationSubtitle,invitationNoText,invitationYesText;
        readonly Sprite[] invitationIcons=new Sprite[4];
        int invitationKind=-1,encounterRegion=-1,encounterKind=-1,lookPage;
        float encounterAt;
        public string InvitationId=>invitationKind>=0?PlaceId[invitationKind]:"";
        public int LookCatalogPage=>lookPage;
        static readonly string[] InvitationTitles={"Cuci mobil?","Mampir ke toko baju?","Mampir ke bengkel?","Lihat mobil baru?"};
        static readonly string[] InvitationSubtitles={"Bikin mobil bersih dan mengilap!","Coba pakaian yang kamu suka!","Yuk, rawat dan hias mobil!","Pilih mobil favoritmu!"};
        const float CoinInterval=24f,ShopAt=58f,ShopApproach=12f,ShopExitReach=8f;
        const float ReverseDelay=.70f,MaxReverseSpeed=4.2f;
        // Stop kind identifies the activity; its route position identifies a visit.
        // Keep the original city coordinates. All biomes have a boutique and two washes.
        // No stops are placed in transition zones or the mountain jump safety approach.
        readonly struct RouteStop {
            public readonly int Kind; public readonly float At;
            public RouteStop(int kind,float at){Kind=kind;At=at;}
        }
        static readonly RouteStop[][] RouteStops={
            new[]{new RouteStop(0,18),new RouteStop(1,58),new RouteStop(2,98),new RouteStop(3,138),new RouteStop(0,169)},
            new[]{new RouteStop(0,18),new RouteStop(1,ShopAt),new RouteStop(2,98),new RouteStop(3,138),new RouteStop(0,169)},
            new[]{new RouteStop(0,18),new RouteStop(1,66),new RouteStop(0,153)},
            new[]{new RouteStop(0,16),new RouteStop(1,52),new RouteStop(0,156)},
            new[]{new RouteStop(0,18),new RouteStop(1,66),new RouteStop(0,151)},
            new[]{new RouteStop(0,18),new RouteStop(1,66),new RouteStop(0,151)},
            new[]{new RouteStop(0,18),new RouteStop(1,66),new RouteStop(0,151)}
        };
        static readonly string[] BoutiqueNames={"Baju desa","Butik kota","Baju pantai","Baju gunung","Baju musim dingin","Baju hujan","Baju petualang"};
        const int PlaceKindCount=4;
        public static int DestinationCount(int region,int kind){
            if(region<0||region>=RouteStops.Length||kind<0||kind>=PlaceKindCount)return 0;
            int count=0;foreach(var stop in RouteStops[region])if(stop.Kind==kind)count++;return count;
        }
        public string RegionalBoutiqueName=>BoutiqueNames[ActiveRegion];
        string PlaceLabel(int kind)=>kind==1?RegionalBoutiqueName:PlaceName[kind];
        static readonly string[] PlaceId={"wash","boutique","workshop","dealer"};
        static readonly string[] PlaceName={"Cuci mobil","Toko baju","Bengkel","Dealer mobil"};
        static readonly Stage[] PlaceStage={Stage.Wash,Stage.Shop,Stage.Garage,Stage.Select};
        readonly SpriteRenderer[] placeSigns=new SpriteRenderer[4];
        readonly SpriteRenderer[] placeBeacons=new SpriteRenderer[4],serviceInteriors=new SpriteRenderer[4];
        Texture2D beaconTexture;Sprite beaconArt;
        SpriteRenderer canyonHintPlate;TextMesh canyonHint;
        readonly Sprite[] candyActions=new Sprite[12];
        Material terrainMaterial;MaterialPropertyBlock terrainProperties;
        FleetCanyonArt canyonArt;
        readonly TextMesh[] mapActivityLabels=new TextMesh[5];
         bool canyonAttempt,canyonForward,canyonRewarded;
        float canyonMessageTime;
        float canyonFallTime=-1,canyonFallMean,canyonFallVelocity,canyonFallPitch,canyonFallHorizontal,canyonFallAngular;
        bool canyonClimbing;
        public bool CanyonFalling=>canyonFallTime>=0;
        public bool CanyonClimbing=>canyonClimbing;
        public int CanyonClimbEvents{get;private set;}
        float nextCanyonFieldSample;int canyonFieldSample;
        public int CanyonRetries{get;private set;}
        public int CanyonClears{get;private set;}
        public bool CanyonVisible=>ready&&Mode==Stage.Ride&&ActiveRegion==3&&Mathf.Abs(rideX+FleetCanyonCourse.Center-regionDistance)<FleetCanyonCourse.Width*.5f+8.2f;
        public bool TexturedTerrainActive=>terrainMaterial&&terrainMaterial.shader&&terrainMaterial.shader.name=="AhzaKids/ContinuousTerrain";
        public float CanyonRoadHeight(float routeX)=>FleetCanyonCourse.Surface(routeX);
        public bool CanyonArtworkActive=>canyonArt!=null&&canyonArt.Root.activeSelf;
        public float CanyonFramingLift=>FleetCanyonCourse.FrameLift(ActiveRegion,regionDistance);
        public int VisibleDestinationBeacons{get{int n=0;foreach(var b in placeBeacons)if(b&&b.enabled&&b.gameObject.activeInHierarchy)n++;return n;}}
        public string ServiceInteriorId{get{for(int i=0;i<serviceInteriors.Length;i++)if(serviceInteriors[i]&&serviceInteriors[i].enabled&&serviceInteriors[i].gameObject.activeInHierarchy)return PlaceId[i];return "";}}
        readonly Sprite[] serviceArt=new Sprite[3];
        int pendingPlace=-1,pendingRegion=-1,activeVisit=-1,announcedPlace=-1;
        float pendingStopAt;
        bool IsRegionalRide=>ready&&Mode==Stage.Ride;
        bool FindStop(int kind,bool nearby,out RouteStop result){
            result=default(RouteStop);float best=float.PositiveInfinity;bool found=false;
            foreach(var stop in RouteStops[ActiveRegion]){
                if(kind>=0&&stop.Kind!=kind)continue;
                float delta=stop.At-regionDistance;
                if(nearby&&(delta>ShopApproach||delta< -ShopExitReach))continue;
                float score=Mathf.Abs(delta);
                if(score>=best)continue;
                best=score;result=stop;found=true;
            }
            return found;
        }
        bool PlaceNear(int i)=>IsRegionalRide&&i>=0&&i<PlaceKindCount&&FindStop(i,true,out _);
        int NearbyPlace=>IsRegionalRide&&FindStop(-1,true,out var stop)?stop.Kind:-1;
        int GuidePlace{get{
            if(!IsRegionalRide)return -1;
            var stops=RouteStops[ActiveRegion];
            if(reversing){for(int i=stops.Length-1;i>=0;i--)if(stops[i].At<=regionDistance)return stops[i].Kind;}
            else foreach(var stop in stops)if(stop.At>=regionDistance)return stop.Kind;
            return -1;
        }}
        public string NearbyPlaceId=>NearbyPlace>=0?PlaceId[NearbyPlace]:"";
        public string ActiveVisitId=>activeVisit>=0?PlaceId[activeVisit]:"";
        public bool RequestNearbyPlaceStop()=>RequestPlaceStop(NearbyPlace);
        static readonly int[] LookPrices={0,4,6,6,4,5,2,3,3,3,3,2};
        static readonly string[,] LookNames={{"Santai","Bunga","Stylish","Musim dingin","Mint ceria","Jaket peach","Biru laut","Jaket lemon","Pink manis","Jaket jingga","Ungu ceria","Jaket toska"},{"Santai","Petualang","Sporty","Musim dingin","Hijau ceria","Jaket aqua","Biru langit","Jaket madu","Pink ceria","Jaket koral","Ungu ceria","Jaket laut"}};
        public bool WinterStock=>ActiveRegion==3||ActiveRegion==4||ActiveRegion==5;
        // Legacy inspection API remains callable; the player has no pages.
        public const int LookPageSize=4;
        public int LookPageCount=>(FleetLookArt.Count+LookPageSize-1)/LookPageSize;
        public int VisibleLookCount { get { if(!Dressing)return 0;int count=0;foreach(var sr in lookCards)if(sr&&sr.enabled)count++;return count; } }
        public bool ChangeLookPage(){if(!ready||!Dressing||rackCount==0)return false;ShiftRack(LookPageSize);return true;}
        public int Coins=>coins;
        public int LookChoice=>ready?states[fleet.SelectedIndex].look:0;
        public bool OwnsLook(int character,int look)=>character>=0&&character<2&&look>=0&&look<FleetLookArt.Count&&(ownedLooks[character]&(1<<look))!=0;
        public bool ShopNearby=>PlaceNear(1);
        bool Dressing=>Mode==Stage.Wardrobe||Mode==Stage.Shop;
        public bool StandingWardrobeVisible=>ready&&Dressing&&wardrobePreview.Root.gameObject.activeInHierarchy;

        FleetWardrobeArt wardrobeArt;
        readonly SpriteRenderer[] characterChoices=new SpriteRenderer[2];
        public int CharacterCount=>wardrobeArt?.CharacterCount??0;
        public int CharacterChoice=>ready?states[fleet.SelectedIndex].character:0;
        Sprite wardrobeEntry;

        public int WardrobeSlotCount=>FleetWardrobeArt.Slots;
        public bool CgiCharacterActive=>wardrobeArt!=null&&wardrobeArt.CgiActive;
        public int WardrobeChoice(int slot)=>ready&&slot>=0&&slot<WardrobeSlotCount?states[fleet.SelectedIndex].outfit[slot]:0;
        public bool DriverOutfitMatches=>ready&&driver.OutfitMatches(CharacterChoice,LookChoice)&&wardrobePreview.OutfitMatches(CharacterChoice,LookChoice);
        public int DriverAccessoryCount=>driver?.VisibleAccessories??0;
        FleetSceneryMotion scenery;
        FleetTreeWater treeWater;
        SpriteRenderer fireFlame,fireSmoke;Sprite fireArt;Texture2D fireTexture;
        bool fireExtinguished,fireWasReady;
        const float FireAt=12f;
        public int FireExtinguishedCount{get;private set;}
        public bool FireEncounterVisible=>fireFlame&&fireFlame.enabled&&fireFlame.gameObject.activeInHierarchy;
        bool FireInReach=>FireEncounterVisible&&Mathf.Abs(FireAt-regionDistance)<=7f;
        void CreateFireEncounter(Sprite smokeArt){
            // One small, stylized roadside grass fire, authored as a bounded procedural sprite.
            // No people, damage, scoring, time pressure, or per-frame texture allocation.
            const int w=96,h=112;
            fireTexture=new Texture2D(w,h,TextureFormat.RGBA32,false){name="Roadside flame",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            var px=new Color32[w*h];
            for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                float v=(y+.5f)/h,u=(x+.5f)/w;
                float bend=.10f*Mathf.Sin(v*4.7f)-.025f;
                float width=.42f*Mathf.Pow(Mathf.Max(0,1-v),.73f);
                float outer=width-Mathf.Abs(u-.5f-bend);
                float lobe=.23f*Mathf.Pow(Mathf.Max(0,1-v/.67f),.65f)-Mathf.Abs(u-.25f+.07f*v);
                float right=.20f*Mathf.Pow(Mathf.Max(0,1-v/.77f),.65f)-Mathf.Abs(u-.73f+.13f*v);
                float alpha=Mathf.Clamp01(Mathf.Max(outer,Mathf.Max(lobe,right))*48)*Mathf.SmoothStep(0,1,v*25);
                float core=Mathf.Clamp01((.24f*Mathf.Pow(Mathf.Max(0,1-v/.68f),.8f)-Mathf.Abs(u-.49f+.04f*v))*18);
                Color color=Color.Lerp(new Color(1,.25f+.40f*(1-v),.035f),new Color(1,.95f,.43f),core);
                color.a=alpha;px[y*w+x]=color;
            }
            fireTexture.SetPixels32(px);fireTexture.Apply(false,true);
            fireArt=Sprite.Create(fireTexture,new Rect(0,0,w,h),new Vector2(.5f,0),100,0,SpriteMeshType.FullRect);
            fireFlame=Layer(outdoor,"Roadside fire",fireArt,-16,Vector3.zero,.86f);
            fireSmoke=Layer(outdoor,"Roadside fire smoke",smokeArt,-17,Vector3.zero,1.15f);
            fireFlame.enabled=fireSmoke.enabled=false;
        }
        void UpdateFireEncounter(){
            if(!fireFlame)return;
            float x=rideX+FireAt-regionDistance;
            bool show=Mode==Stage.Ride&&ActiveRegion==0&&fleet.SelectedId=="fire"&&!fireExtinguished&&Mathf.Abs(x)<8.1f;
            fireFlame.enabled=fireSmoke.enabled=show;
            if(!show)return;
            fireFlame.transform.localPosition=new Vector3(x,Ground+.95f,0);
            float pulse=.96f+.045f*Mathf.Sin(motionClock*10f);
            fireFlame.transform.localScale=Vector3.one*(.86f/fireArt.bounds.size.x*pulse);
            fireSmoke.transform.localPosition=new Vector3(x+.15f+.10f*Mathf.Sin(motionClock*2),Ground+2.05f,0);
            fireSmoke.color=new Color(.32f,.29f,.26f,.46f);
        }
        SpriteRenderer gardenHintPlate,gardenHintDrop;
        TextMesh gardenHintText;
        void RefreshGardenHint(){
            if(!gardenHintPlate)return;
            bool fire=FireInReach&&!GardenWaterActive;
            bool readyToExtinguish=fire&&speed<=.35f&&!Airborne&&gasInput<=.1f;
            if(readyToExtinguish&&!fireWasReady&&Application.isPlaying)Debug.Log("AHZA_FIELD_FIRE_READY",this);
            fireWasReady=readyToExtinguish;
            bool show=fire||Mode==Stage.Ride&&fleet.SelectedId=="fire"&&speed<=.35f&&!Airborne&&!GardenWaterActive&&routeBlend<.5f&&scenery.ActiveCount>0;
            string label=fire?(speed>.35f?"Rem lalu sentuh api":"Sentuh api"):"Siram pohon";
            if(gardenHintText.text!=label)SetShopText(gardenHintText,label,2.45f,.28f);
            gardenHintPlate.enabled=false;gardenHintDrop.enabled=show;
            if(gardenHintText.gameObject.activeSelf)gardenHintText.gameObject.SetActive(false);
        }
        public int CharacterTouchEvents{get;private set;}
        public int SceneryTouchEvents{get;private set;}
        public int WateredTreeCount{get;private set;}
        public bool CharacterReacting=>ready&&(Dressing?wardrobePreview.Reacting:driver.Reacting);
        public bool GardenWaterActive=>treeWater!=null&&treeWater.Active;
        public int GardenWaterDrops=>treeWater?.Visible??0;
        float motionClock,honkMotion,bodyPulse,pedalGasVisual,pedalBrakeVisual;
        public float DriverHeadAngle=>driver?.HeadAngle??0;
        public float DriverGripAngle=>driver?.GripAngle??0;
        public bool DriverBlink=>driver!=null&&driver.IsBlinking;
        public bool DriverLaugh=>driver!=null&&driver.IsLaughing;
        public bool DriverGlance=>driver!=null&&driver.IsGlancing;
        public bool AllDrivingExpressionsAvailable=>lookArt!=null&&lookArt.HasDrivingExpressions;
        public bool StandingBlink=>wardrobePreview!=null&&wardrobePreview.IsBlinking;
        public bool CharacterExpressionsAvailable=>lookArt!=null&&lookArt.HasExpressions;
        public int MovingSceneryCount=>scenery?.ActiveCount??0;
        public float SceneryAngle=>scenery?.FirstAngle??0;
        public string VisibleStageTitle=>stageHeading&&stageHeading.enabled?stageHeading.sprite.name:"";
        public string VisibleCarTitle=>carLabel&&carLabel.enabled?carLabel.sprite.name:"";
        Sprite[] destinationCards;
        Vector3 gasScale,brakeScale;
        float gasInput,brakeInput,hornCooldown,enginePitch=.65f;
        int gasFinger=-1,brakeFinger=-1,mousePedal,selectedWorld,hornCount;
        public int SelectedWorld=>selectedWorld;
        public int WorldCount=>destinationCards?.Length??0;
        public float GasInput=>gasInput;
        public float BrakeInput=>brakeInput;
        public float EnginePitch=>enginePitch;
        public int HornCount=>hornCount;
        SpriteRenderer mud,ramp,daySky,nightSky,premiumNightSky,upgrade,spongeHeld,soapButton,rinseButton;
        SpriteRenderer[] worldLighting;
        FleetCleanShine shine;
        float rideClock,nightAmount,rearTravel,frontTravel,bodyTravel,pitch;
        AxleSpring rearSpring,frontSpring;
        float rearGroundPrevious,frontGroundPrevious;
        // Reduced half-car model: two independent sprung endpoints follow the two
        // existing unsprung trajectories. A wheel velocity change is the ONLY inertial
        // excitation of its own spring; touchdown must never reset the other endpoint.
        public struct AxleSpring
        {
            public float Offset{get;private set;}
            public float Velocity{get;private set;}
            float previousWheelVelocity;
            public void Advance(float wheelVelocity,float target,float dt,float scale)
            {
                wheelVelocity=Mathf.Clamp(wheelVelocity,-8f,8f);
                Velocity-=.95f*(wheelVelocity-previousWheelVelocity);
                previousWheelVelocity=wheelVelocity;
                // Damping ratio about 0.85: soft compression, little secondary bounce.
                Velocity+=(40f*(target-Offset)-10.8f*Velocity)*dt;
                Offset+=Velocity*dt;
                float min=-FleetVehicleView.CompressionTravel*scale,max=FleetVehicleView.SuspensionTravel*scale;
                if(Offset<min){Offset=min;Velocity=Mathf.Max(0,Velocity);}
                if(Offset>max){Offset=max;Velocity=Mathf.Min(0,Velocity);}
            }
            public void Support(float lift,float scale)
            {
                if(lift<=0)return;
                Offset=Mathf.Min(Offset+lift,FleetVehicleView.SuspensionTravel*scale);
                Velocity=Mathf.Max(0,Velocity);
            }
        }
        public float FrontSuspensionCompression=>-frontSpring.Offset/RideScale;
        public float RearSuspensionCompression=>-rearSpring.Offset/RideScale;
        bool rearAirborne,frontAirborne;
        float rearVerticalSpeed,frontVerticalSpeed;
        const float LightingPeriod=48f,Gravity=11f;
        public bool Airborne=>rearAirborne||frontAirborne;
        public float MaxSpeed=>fleet!=null&&fleet.SelectedId=="sports"?13f:fleet!=null&&fleet.SelectedId=="monster"?10.5f:11.5f;
        public float NightAmount=>nightAmount;
        public float BodyTravel=>bodyTravel;
        public float FrontTravel=>frontTravel;
        public float RearTravel=>rearTravel;
        public int CleanGlints=>shine?.Active??0;
        public bool PedalsVisible=>gasPedal&&brakePedal&&gasPedal.enabled&&brakePedal.enabled&&gasPedal.bounds.min.y>=-4.5f&&brakePedal.bounds.min.y>=-4.5f&&gasPedal.bounds.max.x<=8f&&brakePedal.bounds.max.x<gasPedal.bounds.min.x;
        Sprite washSponge,washNozzle;
        BrightPlayPaint foam,rearFoam,frontFoam;
        Color32[] foamCells;
        public int WashRunoffCount=>washEffects?.RunoffCount??0;
        public int WashSplashCount=>washEffects?.SplashCount??0;
        public bool NaturalFoamMaterial=>foam!=null&&foam.HasFoamMaterial;
        FleetWashEffects washEffects;
        WashTool washTool;
        bool washWorked;
        // 0 idle, 1 soap, 2 return, 3 rinse, 4 return, 5 shine, 6 finished.
        int autoWashPhase,autoFrame=-1,autoWashResidual;
        float autoWashClock,autoWashSample,autoWashLastX,autoWashLeft,autoWashRight;
        // Original 1536x864 wash interior: floor contact at source y=648 (roller base).
        const float AutoWashFloorY=4.5f-9f*(648f/864f),AutoStartX=5.52f,AutoRepeatX=2.32f;
        const float AutoDock=6.25f,AutoSweep=4f,AutoReturn=.65f;
        readonly Sprite[] autoRollerFrames=new Sprite[8],autoRepairFrames=new Sprite[2];
        SpriteRenderer autoRoller,autoRepair,autoStart,autoContinue,autoGlow,washDrive;
        Sprite autoStartArt,autoRepeatArt;
        TextMesh autoStartText,autoContinueText;
        public int AutoWashPhase=>autoWashPhase;
        public bool AutoWashRunning=>autoWashPhase>0&&autoWashPhase<6;
        public bool AutoWashAvailable=>ready&&Mode==Stage.Wash&&activeVisit==0;
        public int AutoWashRollerFrame=>autoFrame;
        public bool AutoWashRollerVisible=>autoRoller&&autoRoller.enabled;
        public int AutoWashResidual=>autoWashResidual;
        int washCompletions;
        public WashTool SelectedWashTool=>washTool;
        public int WheelFoamPixels=>(rearFoam?.Count??0)+(frontFoam?.Count??0);
        public int FoamPixels=>(foam?.Count??0)+WheelFoamPixels;
        public bool FoamIntegrity=>(foam==null||foam.Integrity())&&(rearFoam==null||rearFoam.Integrity())&&(frontFoam==null||frontFoam.Integrity());
        public int WashParticles=>washEffects?.Active??0;
        public int WashAudioEvents=>washEffects?.EventCount??0;
        public bool RinseStreamActive=>washEffects!=null&&washEffects.StreamActive;
        public int WashAudioClips=>washEffects?.SoundCount??0;
        public int WashCompletions=>washCompletions;
        public bool WashJetVisible=>washEffects!=null&&washEffects.JetVisible;
        BrightPlayFeedback feedback;
        FleetAudio soundscape;
        bool audioPaused,audioUnfocused;
        AudioSource motor,horn,roadImpact,skid;
        AudioClip impactClip,skidClip,landingClip;
        float revEnvelope,previousGas,brakeSmokeClock,impactCooldown,shiftTime,gearAge,rideX=CarX,airDroop,cameraFollowSpeed,cameraLeadVelocity;
        public float CameraLead=>rideX-CarX;
        public int DirtContactEvents=>ready?states[fleet.SelectedIndex].dirtContacts:0;
        public float GearAge=>gearAge;
        public float RideScreenX=>rideX;
        public float AirDroop=>airDroop;
        public bool WashToolHeld=>washing&&spongeHeld&&spongeHeld.enabled;
        const float ShiftGrowlSeconds=1f,LaunchGrowlSeconds=1.15f;
        public float ShiftGrowlRemaining=>shiftTime;
        public int LandingImpactEvents{get;private set;}
        public float LastLandingStrength{get;private set;}
        public int DriverRendererCount=>driver?.RendererCount??0;
        public bool DriverUsesCabinSteering=>driver!=null&&driver.UsesCabinSteering;
        public int DirtCapacity=>ready?states[fleet.SelectedIndex].dirt?.Capacity??0:0;
        public int BodyFoamCapacity=>foam?.Capacity??0;
        public int PaintCapacity=>ready?states[fleet.SelectedIndex].mask?.Capacity??0:0;
        public bool SpongeScrubActive=>washEffects!=null&&washEffects.ScrubActive;
        int gear=0;
        public int EngineGear=>gear;
        public float EngineVolume=>motor?motor.volume:0;
        public int BrakeSmokeEvents=>driveEffects?.BrakeEvents??0;
        public int RoadImpactEvents{get;private set;}
        AudioClip motorClip,hornClip;
        float speed,phase,angle,blinkClock;
        double distance;
        int laps,mudHits,jumps;
        bool ready,attempted,hadTouch,washing;
        string startupStep="configuration",startupFailure;
        public bool StartupReady=>ready&&startupFailure==null;
        int finger=-1;
        Vector3 lastWash;
        public Stage Mode{get;private set;}
        public FleetVehicleView Fleet=>fleet;
        public float Speed=>speed;
        public float Phase=>phase;
        public double Distance=>distance;
        public int Laps=>laps;
        public int MudHits=>mudHits;
        public int Jumps=>jumps;
        public float DirtLoad=>ready?states[fleet.SelectedIndex].dirt?.DirtLoad??0:0;
        public float SnowDirtFraction=>ready?states[fleet.SelectedIndex].dirt?.SnowFraction??0:0;
        public int DirtPixels=>ready?states[fleet.SelectedIndex].dirt?.Count??0:0;
        public bool Dirty=>DirtPixels>0;
        public bool MudIntegrity=>!ready||states[fleet.SelectedIndex].dirt==null||states[fleet.SelectedIndex].dirt.Integrity();
        public int WheelChoice=>ready?states[fleet.SelectedIndex].wheel:0;
        public int WheelOptionCount=>wheelStyles==null?0:wheelStyles.Length+1;
        public int StickerChoice=>ready?states[fleet.SelectedIndex].sticker:0;
        public int UpgradeChoice=>ready?states[fleet.SelectedIndex].upgrade:0;
        public float RoadOffset=>strips[2]?.offset??0;
        public float RoadTileSpacing=>strips[2]==null?0:strips[2].b.transform.localPosition.x-strips[2].a.transform.localPosition.x;
        public float JumpHeight=>Mathf.Max(0,(rearTravel+frontTravel)*.5f);
        public void Configure(Camera c,Sprite bg,Sprite stage,Sprite back,Sprite forward,Sprite[] colors,Sprite[] wheels,Sprite[] stickers,Sprite[] extras)
        {view=c;garageBackground=bg;platform=stage;home=back;next=forward;paintIcons=colors;wheelStyles=wheels;decals=stickers;upgrades=extras;}
        static Sprite Art(string key)=>Resources.Load<Sprite>("AhzaWorld/"+key);
        static Sprite NewArt(string key)=>Resources.Load<Sprite>("AhzaWorldV2/"+key);
        static Sprite SceneArt(string key){var art=NewArt("SceneV4/"+key);return art?art:NewArt(key); }
        static Sprite PremiumTile(string key,string fallback,bool legacy=false)
        {
            var s=NewArt(key);return s&&s.rect.size==new Vector2(1600,900)&&Mathf.Approximately(s.pixelsPerUnit,100)?s:(legacy?Art(fallback):NewArt(fallback));
        }
        bool PremiumFar(int world)=>worlds[world][0].name.StartsWith("premium-",StringComparison.Ordinal);
        static bool Valid(Sprite[] a,int n){if(a==null||a.Length!=n)return false;foreach(var x in a)if(!x)return false;return true;}
        static void Fit(SpriteRenderer sr,float width){sr.transform.localScale=Vector3.one*(width/Mathf.Max(.01f,sr.sprite.bounds.size.x));}
        SpriteRenderer Layer(Transform parent,string name,Sprite art,int order,Vector3 pos,float width)
        {
            var g=new GameObject(name);g.transform.SetParent(parent,false);var sr=g.AddComponent<SpriteRenderer>();
            sr.sprite=art;sr.sortingOrder=order;if(art)Fit(sr,width);g.transform.localPosition=pos;return sr;
        }
        Transform Group(string name){var g=new GameObject(name);g.transform.SetParent(transform,false);return g.transform;}
        static int Bit(Stage s)=>1<<(int)s;
        SpriteRenderer Button(string name,Sprite art,float x,float y,float width,int modes,Action action,bool flip=false)
        {
            var sr=Layer(transform,name,art,310,new Vector3(x,y,0),width);sr.flipX=flip;
            var c=new Control{sprite=sr,modes=modes,action=action,rest=sr.transform.localPosition};controls.Add(c);
            if(name!="Gas pedal"&&name!="Brake pedal")c.shadow=ButtonShadow(sr);return sr;
        }
        public bool Initialize()
        {
            if(attempted)return ready;attempted=true;
            if(!view||!garageBackground||!platform||!home||!next||!Valid(paintIcons,6)||!Valid(wheelStyles,4)||!Valid(decals,2)||!Valid(upgrades,2))return false;
            var extraStickers=new[]{SceneArt("sticker-studio-star"),SceneArt("sticker-studio-cloud"),SceneArt("sticker-studio-bolt-coral"),SceneArt("sticker-studio-rainbow-pastel")};
            if(!Valid(extraStickers,4))return false;
            var expandedStickers=new Sprite[decals.Length+extraStickers.Length];Array.Copy(decals,expandedStickers,decals.Length);Array.Copy(extraStickers,0,expandedStickers,decals.Length,extraStickers.Length);decals=expandedStickers;
            var sky=Art("sky");var far=PremiumTile("premium-meadow-far","far",true);var middle=PremiumTile("premium-meadow-middle","meadow-base");var road=PremiumTile("premium-road","road",true); var mudArt=Art("mud");var rampArt=NewArt("TerrainV13/speed-hump-v17");var go=NewArt("joy-alloy-gas-open-base");var stop=NewArt("joy-alloy-brake-open-base");var gasPad=SceneArt("alloy-gas-face");var brakePad=SceneArt("alloy-brake-face");var pothole=NewArt("drive-pothole");var night=NewArt("drive-night");var beep=SceneArt("horn-centered");var centeredHome=SceneArt("home-centered");
            foreach(var s in new[]{sky,far,middle,road,mudArt,rampArt,go,stop,gasPad,brakePad,beep,pothole,night,centeredHome})if(!s)return false;
            var premiumHole=NewArt("SceneV4/premium-pothole");var premiumMud=NewArt("SceneV4/premium-mud");
            var holeArt=new[]{premiumHole?premiumHole:pothole,premiumHole?premiumHole:NewArt("drive-pothole-ragged"),premiumHole?premiumHole:NewArt("drive-pothole-long")};
            var mudArts=new[]{premiumMud?premiumMud:mudArt,premiumMud?premiumMud:NewArt("drive-mud-splash"),premiumMud?premiumMud:NewArt("drive-mud-stream")};if(!Valid(holeArt,3)||!Valid(mudArts,3))return false;
            view.orthographic=true;view.orthographicSize=4.5f;view.aspect=16f/9;view.transform.position=new Vector3(0,0,-10);
            outdoor=Group("Driving World");garage=Group("Fleet Garage");map=Group("Choose destination");
            worlds=new[]{new[]{far,middle,road},new[]{PremiumTile("premium-city-far","city-far"),PremiumTile("premium-city-middle","city-middle"),road},new[]{PremiumTile("premium-coast-far","coast-far"),PremiumTile("premium-coast-middle","coast-base"),road},new[]{PremiumTile("premium-mountain-far","mountain-far"),PremiumTile("premium-mountain-middle","mountain-middle"),road},new[]{PremiumTile("premium-snow-far","snow-far"),PremiumTile("premium-snow-middle","snow-middle"),road},new[]{PremiumTile("premium-rain-far","rain-far"),PremiumTile("premium-rain-middle","rain-middle"),road},new[]{PremiumTile("premium-desert-far","desert-far"),PremiumTile("premium-desert-middle","desert-middle"),road}};
            foreach(var w in worlds)foreach(var s in w)if(!s)return false;
            var choices=new[]{SceneArt("joy-choose-meadow"),SceneArt("joy-choose-city"),SceneArt("joy-choose-coast"),SceneArt("joy-choose-mountain"),SceneArt("joy-choose-snow"),SceneArt("joy-choose-rain"),SceneArt("joy-choose-desert")};foreach(var s in choices)if(!s)return false;destinationCards=choices;
            var heading=NewArt("joy-destination-heading");if(!heading)return false;
            Layer(map,"Destination sky",sky,-100,Vector3.zero,Tile);
            Layer(map,"Destination heading",heading,300,new Vector3(0,2.67f,0),8.5f);
            daySky=Layer(outdoor,"Sky",sky,-100,Vector3.zero,Tile);
            nightSky=Layer(outdoor,"Langit malam",night,-99,Vector3.zero,Tile);nightSky.color=new Color(1,1,1,0);
            premiumNightSky=Layer(outdoor,"Premium night sky",night,-87,Vector3.zero,Tile);premiumNightSky.enabled=false;
            var tiles=new[]{far,middle,road};var rates=new[]{.18f,.50f,1f};
            for(int i=0;i<3;i++){
                int order=-90+i*10;
                strips[i]=new Strip{a=Layer(outdoor,"Strip "+i+" A",tiles[i],order,Vector3.zero,Tile),b=Layer(outdoor,"Strip "+i+" B",tiles[i],order,new Vector3(Tile,0,0),Tile),ratio=rates[i]};
            }
            scenery=FleetSceneryMotion.Create(strips[1].a,strips[1].b);if(scenery==null)return false;
            for(int i=0;i<3;i++){int order=strips[i].a.sortingOrder+2;incomingStrips[i]=new Strip{a=Layer(outdoor,"Incoming strip "+i+" A",tiles[i],order,Vector3.zero,Tile),b=Layer(outdoor,"Incoming strip "+i+" B",tiles[i],order,new Vector3(Tile,0,0),Tile),ratio=rates[i]};}
            incomingScenery=FleetSceneryMotion.Create(incomingStrips[1].a,incomingStrips[1].b);if(incomingScenery==null)return false;
            InitializeDepth();
            if(!InitializeTerrain())return false;
            canyonArt=FleetCanyonArt.Create(outdoor);if(canyonArt==null)return false;
            ResetRoute(0);
            for(int i=0;i<puddles.Length;i++){puddles[i]=Layer(outdoor,"Mud puddle "+i,mudArts[i],-20,Vector3.zero,MudWidths[i]);var s=puddles[i].transform.localScale;s.y*=i==1?.72f:i==2?1.17f:1f;puddles[i].transform.localScale=s;puddles[i].flipX=i==1;}mud=puddles[0];
            ramp=Layer(outdoor,"Speed hump",rampArt,-19,Vector3.zero,RampWidth);
            ramp.transform.localScale=new Vector3(RampWidth/rampArt.bounds.size.x,RampHeight/rampArt.bounds.size.y,1);
            for(int i=0;i<potholes.Length;i++){potholes[i]=Layer(outdoor,"Jalan berlubang "+i,holeArt[i%3],-21,Vector3.zero,HoleWidths[i]);var s=potholes[i].transform.localScale;s.y*=i%2==0?1f:.68f;potholes[i].transform.localScale=s;potholes[i].flipX=(i%2)==1;}
            // Reuse the exact lower half of each authored hole as its foreground rim.
            // Matching source pivot, scale and flip keep both halves registered during reverse.
            for(int i=0;i<potholes.Length;i++){
                var hole=potholes[i];var src=hole.sprite;var rect=src.rect;
                float h=Mathf.Clamp(Mathf.Ceil(src.pivot.y),1,rect.height);
                var lip=Sprite.Create(src.texture,new Rect(rect.x,rect.y,rect.width,h),new Vector2(src.pivot.x/rect.width,src.pivot.y/h),src.pixelsPerUnit,0,SpriteMeshType.FullRect);
                lip.name="Registered foreground pothole rim "+i;potholeLipArt[i]=lip;
                var front=Layer(outdoor,"Pothole foreground "+i,lip,-1,hole.transform.localPosition,HoleWidths[i]);
                front.transform.localScale=hole.transform.localScale;front.flipX=hole.flipX;potholeLips[i]=front;
            }
            worldLighting=outdoor.GetComponentsInChildren<SpriteRenderer>(true);InitializeWeather();
            Layer(garage,"Garage wall",garageBackground,-100,Vector3.zero,16);
            var workshopArt=NewArt("premium-workshop");if(!workshopArt)workshopArt=NewArt("workshop-garage");if(!workshopArt)return false;
            workshopBackdrop=Layer(garage,"Colorful workshop backdrop",workshopArt,-99,Vector3.zero,16);
            int[] serviceSlots={0,2,3};string[] rooms={"wash-interior","workshop-interior","dealer-interior"};
            for(int i=0;i<serviceSlots.Length;i++){
                var art=NewArt("LookV9/"+rooms[i]);if(!art||art.rect.size!=new Vector2(1536,864))return false;
                var sr=Layer(garage,"Service interior "+PlaceId[serviceSlots[i]],art,-98,Vector3.zero,16);
                sr.enabled=false;serviceInteriors[serviceSlots[i]]=sr;
            }
            // The same continuous material renders ordinary terrain and both canyon banks.
            // No panoramic image can overlap the road, sky or background at the join.
            // The premium floor and registered chassis/tire contact shadows support the vehicle directly.
            fleet=Group("Current vehicle").gameObject.AddComponent<FleetVehicleView>();
            if(!fleet.Initialize())return false;
            // Preserve the four established choices; append six registered wheel designs.
            var cleanedWheels=new[]{fleet.WheelArt("joy-wheel-sport",NewArt("joy-wheel-sport")),fleet.WheelArt("joy-wheel-offroad",NewArt("joy-wheel-offroad")),fleet.WheelArt("joy-wheel-candy",NewArt("joy-wheel-candy")),fleet.WheelArt("joy-wheel-star",NewArt("joy-wheel-star"))};if(!Valid(cleanedWheels,4))return false;wheelStyles=cleanedWheels;
            var extraWheels=new[]{fleet.WheelArt("wheel-studio-turbo",NewArt("wheel-studio-turbo")),fleet.WheelArt("wheel-studio-rally",NewArt("wheel-studio-rally")),fleet.WheelArt("wheel-studio-mesh",NewArt("wheel-studio-mesh")),fleet.WheelArt("wheel-studio-trail",NewArt("wheel-studio-trail")),fleet.WheelArt("wheel-studio-aero",NewArt("wheel-studio-aero")),fleet.WheelArt("wheel-studio-royal",NewArt("wheel-studio-royal"))};
            if(!Valid(extraWheels,6))return false;
            var expandedWheels=new Sprite[wheelStyles.Length+extraWheels.Length];Array.Copy(wheelStyles,expandedWheels,wheelStyles.Length);Array.Copy(extraWheels,0,expandedWheels,wheelStyles.Length,extraWheels.Length);wheelStyles=expandedWheels;
            states=new State[fleet.Count];for(int i=0;i<states.Length;i++)states[i]=new State();
            var candyAtlas=NewArt("TerrainV13/picture-actions-v17");if(!candyAtlas||candyAtlas.texture.width!=960||candyAtlas.texture.height!=384)return false;
            for(int i=0;i<candyActions.Length;i++){candyActions[i]=Sprite.Create(candyAtlas.texture,new Rect((i%4)*240,(2-i/4)*128,240,128),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);candyActions[i].name="V16 candy "+i;}
            wardrobeArt=FleetWardrobeArt.Load();wardrobeEntry=candyActions[4];if(wardrobeArt==null||!wardrobeEntry)return false;
            lookArt=FleetLookArt.Load();if(lookArt==null)return false;
            driver=FleetDriverMotion.Create(fleet.Body.transform,lookArt);wardrobePreview=FleetStandingWardrobe.Create(transform,lookArt);if(driver==null||wardrobePreview==null)return false;
            wardrobePreview.Root.gameObject.SetActive(false);
            var room=NewArt("LookV9/boutique");if(!room)return false;
            wardrobeRoom=Layer(transform,"Standing wardrobe room",room,-100,Vector3.zero,16);wardrobeRoom.enabled=false;

            stageTitles=new[]{NewArt("joy-stage-select"),NewArt("joy-stage-garage"),NewArt("joy-stage-wash")};if(!Valid(stageTitles,3))return false;
            carTitles=new Sprite[fleet.Count];for(int i=0;i<carTitles.Length;i++){carTitles[i]=NewArt("joy-car-"+fleet.VehicleIdAt(i));if(!carTitles[i])return false;}
            stageHeading=Layer(transform,"Judul kegiatan",stageTitles[0],300,new Vector3(0,3.56f,0),6.5f);
            carLabel=Layer(transform,"Nama mobil",carTitles[0],300,new Vector3(0,-2.48f,0),6.5f);
            startupStep="decal SpriteMask";
            var maskObject=new GameObject("Registered paint surface clipping");maskObject.transform.SetParent(fleet.Body.transform,false);decalMask=maskObject.AddComponent<SpriteMask>();if(!decalMask)throw new InvalidOperationException("SpriteMask native class unavailable");decalMask.sprite=fleet.PaintMask;decalMask.alphaCutoff=.5f;decalMask.isCustomRangeActive=true;decalMask.backSortingOrder=10;decalMask.frontSortingOrder=11+StickerCapacity;
            for(int i=0;i<StickerCapacity;i++){stickerLayers[i]=Layer(fleet.Body.transform,"Sticker "+i,null,11+i,Vector3.zero,1);stickerLayers[i].maskInteraction=SpriteMaskInteraction.VisibleInsideMask;stickerLayers[i].enabled=false;}
            startupStep="drive effects and feedback";
            var smokeArt=NewArt("drive-fx-smoke");var beamArt=NewArt("drive-fx-beam");var glowArt=NewArt("drive-fx-glow");var dropArt=NewArt("drive-fx-droplet");
            if(!smokeArt||!beamArt||!glowArt||!dropArt)return false;
            driveEffects=new FleetDriveEffects(outdoor,fleet.Body.transform,smokeArt,beamArt,glowArt,dropArt);
            treeWater=new FleetTreeWater(outdoor,dropArt);CreateFireEncounter(smokeArt);
            upgrade=Layer(fleet.Body.transform,"Selected upgrade",null,10,Vector3.zero,1);
            feedback=new BrightPlayFeedback(transform,fleet.Body.sharedMaterial);
            startupStep="wash assets";
            var sparkle=NewArt("wash-v2-shine");var cells=NewArt("wash-v2-cells");
            washSponge=NewArt("wash-sponge");washNozzle=NewArt("wash-nozzle");var bubble=NewArt("wash-v2-bubble");var jet=NewArt("wash-v2-jet");var drop=NewArt("wash-v2-drop");var soapArt=NewArt("joy-wash-soap");var rinseArt=NewArt("joy-wash-rinse");
            foreach(var s in new[]{washSponge,washNozzle,bubble,jet,drop,soapArt,rinseArt,sparkle,cells})if(!s)return false;
            if(cells.texture.width!=128||cells.texture.height!=128||!cells.texture.isReadable)return false;
            foamCells=cells.texture.GetPixels32();
            shine=new FleetCleanShine(fleet.Body.transform,fleet.Body.sharedMaterial,sparkle);
            washEffects=new FleetWashEffects(transform,fleet.Body.sharedMaterial,bubble,jet,drop);
            spongeHeld=Layer(transform,"Alat cuci di tangan",washSponge,306,Vector3.zero,1.10f);spongeHeld.enabled=false;
            startupStep="vehicle audio";
            motor=gameObject.AddComponent<AudioSource>();motor.playOnAwake=false;motor.loop=true;motor.spatialBlend=0;motor.volume=0;
            horn=gameObject.AddComponent<AudioSource>();horn.playOnAwake=false;horn.spatialBlend=0;horn.volume=.32f;
            motorClip=MakeSound(false);hornClip=MakeSound(true);motor.clip=motorClip;motor.priority=32;horn.priority=48;horn.volume=.58f;
            roadImpact=gameObject.AddComponent<AudioSource>();roadImpact.playOnAwake=false;roadImpact.spatialBlend=0;roadImpact.priority=52;impactClip=MakeRoadSound(false);landingClip=MakeLandingSound();roadImpact.clip=impactClip;
            skid=gameObject.AddComponent<AudioSource>();skid.playOnAwake=false;skid.loop=true;skid.spatialBlend=0;skid.priority=48;skidClip=MakeRoadSound(true);skid.clip=skidClip;
            startupStep="navigation and controls";
            int select=Bit(Stage.Select),work=Bit(Stage.Garage),ride=Bit(Stage.Ride),wash=Bit(Stage.Wash),world=Bit(Stage.WorldSelect),wardrobe=Bit(Stage.Wardrobe),shop=Bit(Stage.Shop),dress=wardrobe|shop;
            var homeControl=Button("Home",centeredHome,-7.05f,3.56f,1.02f,work|ride|wash|world|wardrobe,()=>{if(activeVisit>=0&&Mode!=Stage.Wardrobe)Enter(Stage.Ride);else Enter(Mode==Stage.WorldSelect||Mode==Stage.Wardrobe?Stage.Garage:Stage.Select);});homeShadow=ButtonShadow(homeControl);
            selectNext=Button("Next",next,7.05f,3.56f,1.02f,select,Next);
            var careGarage=candyActions[0];var careWash=candyActions[2];var careHias=candyActions[3];var careDrive=candyActions[1];
            foreach(var s in new[]{careGarage,careWash,careHias,careDrive})if(!s)return false;
            var garageControl=Button("Garasi",careGarage,6.52f,3.56f,2.40f,ride,ReturnToGarage);garageNavShadow=ButtonShadow(garageControl);
            garageWashShortcut=Button("Cuci",careWash,-4.90f,3.56f,2.40f,work,OpenWash);
            washWorkshopShortcut=Button("Hias",careHias,-4.90f,3.56f,2.40f,wash,OpenWorkshop);
            washDrive=Button("Jalan lagi",careDrive,6.52f,3.56f,2.40f,work|wash,Next);
            dealerExit=Button("Keluar dealer",careDrive,6.52f,3.56f,2.40f,0,Next);
            soapButton=Button("Spons",soapArt,-1.45f,-3.46f,2.40f,wash,()=>SetWashTool(WashTool.Sponge));
            rinseButton=Button("Bilas",rinseArt,1.45f,-3.46f,2.40f,wash,()=>SetWashTool(WashTool.Rinse));
            if(!BuildAutomaticWash())return false;
            previousCarControl=Button("Previous car",next,-6.1f,.3f,1.15f,select|work,()=>SelectVehicle((fleet.SelectedIndex+fleet.Count-1)%fleet.Count),true);
            nextCarControl=Button("Next car",next,6.1f,.3f,1.15f,select|work,()=>SelectVehicle((fleet.SelectedIndex+1)%fleet.Count));
            if(!BuildGarageTray(work))return false;
            Button("Hias sopir",wardrobeEntry,4.95f,-1.98f,2.48f,work,OpenWardrobe);
            Button("Selesai",careGarage,6.52f,3.56f,2.40f,wardrobe,()=>Enter(Stage.Garage));
            Button("Keluar toko",careDrive,6.52f,3.56f,2.40f,shop,()=>Enter(Stage.Ride));
            if(wardrobeArt.CharacterCount==2){
                // Two independent identities: kitten girl (stable ID 0), musang boy (stable ID 1).
                // Keep both portraits above the standing pose and left of the stage heading.
                characterChoices[0]=Button("Kitten",wardrobeArt.Portrait(0),-5.65f,3.82f,1.20f,dress,()=>ChooseCharacter(0));
                characterChoices[1]=Button("Musang",wardrobeArt.Portrait(1),-4.05f,3.82f,1.20f,dress,()=>ChooseCharacter(1));
            }
            // Original transparent outfit cells, no catalog card, no pagination panel.
            shopTitle=ShopText(transform,"Boutique heading",new Vector3(0,3.56f,0),"Toko baju",3.6f,.50f,321);
            coinText=ShopText(transform,"Coin balance",new Vector3(RackCenter,2.66f,0),"12 koin",3.5f,.43f,321);
            for(int i=0;i<FleetLookArt.Count;i++){
                lookCards[i]=Layer(transform,"Rotary outfit "+i,lookArt.Standing(0,i),310,Vector3.zero,2.6f);
                lookCards[i].enabled=false;
            }
            rackGreen=NewArt("LookV14/invitation-yes-candy");rackAmber=NewArt("LookV14/invitation-no-candy");
            if(!rackGreen||!rackAmber)return false;
            rackLeft=Button("Rotate rack left",next,.65f,-2.68f,1.05f,dress,()=>ShiftRack(-1),true);
            rackRight=Button("Rotate rack right",next,6.31f,-2.68f,1.05f,dress,()=>ShiftRack(1));
            rackAction=Button("Wear or buy focused outfit",rackGreen,RackCenter,-2.68f,2.90f,dress,()=>{int id=RackFocusedId;if(id>=0)SelectLook(id);});
            rackName=ShopText(transform,"Focused outfit name",new Vector3(RackCenter,-1.86f,0),"",4.8f,.40f,322);
            rackName.fontStyle=FontStyle.Bold;
            rackActionText=ShopText(transform,"Focused outfit action",new Vector3(RackCenter,-2.61f,0),"",2.62f,.35f,323);
            rackActionText.fontStyle=FontStyle.Bold;
            if(!BuildInvitation())return false;
            shopStop=Button("Roadside activity",candyActions[5],-4.75f,3.56f,2.65f,0,()=>{if(Mode!=Stage.Ride||shopStopping)return;if(NearbyPlace>=0)RequestNearbyPlaceStop();else Enter(Stage.WorldSelect);});
            Fit(shopStop,2.40f);
            shopGuidePlate=Layer(transform,"Roadside approach guide",garagePanel,309,new Vector3(-4.75f,3.56f,0),2.65f);
            shopGuidePlate.transform.localScale=shopStop.transform.localScale;shopGuidePlate.enabled=false;
            shopStopText=ShopText(transform,"Shop stop instruction",new Vector3(-4.75f,3.56f,0),"Toko baju",2.35f,.34f,321);
            gardenHintPlate=Layer(transform,"Garden activity hint",garagePanel,299,new Vector3(0,2.38f,0),3.3f);gardenHintPlate.transform.localScale=new Vector3(3.3f/garagePanel.bounds.size.x,.56f/garagePanel.bounds.size.y,1);
            gardenHintDrop=Layer(transform,"Garden water icon",dropArt,300,new Vector3(-1.27f,2.38f,0),.27f);
            gardenHintText=ShopText(transform,"Garden activity text",new Vector3(.18f,2.38f,0),"Siram pohon",2.45f,.28f,321);RefreshGardenHint();
            var storefront=NewArt("LookV9/boutique-exterior");var boutiqueShader=Resources.Load<Shader>("AhzaWorldV2/BoutiqueKey");if(!storefront||!boutiqueShader||!boutiqueShader.isSupported)return false;
            shopSign=Layer(outdoor,"Regional boutique storefront",storefront,-18,new Vector3(0,Ground+2.9f,0),5.4f);
            boutiqueMaterial=new Material(boutiqueShader){name="Boutique luminous storefront"};shopSign.sharedMaterial=boutiqueMaterial;shopSign.enabled=false;placeSigns[1]=shopSign;
            // Raw Figma master is imported once; three registered rectangles share one texture.
            var serviceAtlas=NewArt("LookV9/roadside-services");if(!serviceAtlas||serviceAtlas.texture.width!=1536||serviceAtlas.texture.height!=1024)return false;
            int[] left={0,512,1000},right={512,1000,1536},slots={0,2,3};
            for(int i=0;i<3;i++){
                var sprite=Sprite.Create(serviceAtlas.texture,new Rect(left[i],270,right[i]-left[i],540),new Vector2(.5f,0),100,0,SpriteMeshType.FullRect);
                sprite.name="Roadside "+PlaceId[slots[i]];serviceArt[i]=sprite;
                var sr=Layer(outdoor,sprite.name,sprite,-18,new Vector3(0,Ground+.64f,0),4.75f);
                sr.sharedMaterial=boutiqueMaterial;sr.enabled=false;placeSigns[slots[i]]=sr;
            }
            BuildDestinationBeacons();
            canyonHintPlate=Layer(transform,"Canyon success icon",candyActions[8],299,new Vector3(0,2.45f,0),2.1f);
            canyonHint=ShopText(transform,"Canyon hint",new Vector3(0,2.45f,0),"Tahan GAS untuk melompat",3.65f,.29f,321);
            canyonHintPlate.enabled=false;canyonHint.gameObject.SetActive(false);
            brakePedal=Button("Brake pedal",stop,4.12f,-3.13f,2.16f,ride,()=>{});
            reverseCaption=ShopText(transform,"Brake reverse state",new Vector3(4.12f,-1.88f,0),"Mundur",1.45f,.26f,321);reverseCaption.gameObject.SetActive(false);
            gasPedal=Button("Gas pedal",go,6.56f,-3.13f,2.16f,ride,()=>{});
            gasScale=gasPedal.transform.localScale;brakeScale=brakePedal.transform.localScale;
            gasFace=Layer(gasPedal.transform,"Gas hinged pad",gasPad,311,Vector3.zero,gasPad.bounds.size.x);
            brakeFace=Layer(brakePedal.transform,"Brake hinged pad",brakePad,311,Vector3.zero,brakePad.bounds.size.x);
            gasShadow=Layer(gasPedal.transform,"Gas cast shadow",gasPad,309,new Vector3(.04f,-.08f,0),gasPad.bounds.size.x);
            brakeShadow=Layer(brakePedal.transform,"Brake cast shadow",brakePad,309,new Vector3(.04f,-.08f,0),brakePad.bounds.size.x);
            var pedalShader=Resources.Load<Shader>("AhzaWorldV2/PedalPerspective");if(!pedalShader||!pedalShader.isSupported)return false;
            pedalMaterial=new Material(pedalShader){name="Pedal perspective runtime"};pedalProperties=new MaterialPropertyBlock();gasFace.sharedMaterial=brakeFace.sharedMaterial=pedalMaterial;
            var hornControl=Button("Horn",beep,-6.69f,-3.42f,1.22f,ride,Honk);hornShadow=ButtonShadow(hornControl);
            for(int i=0;i<choices.Length;i++){int choice=i;float x=i<4?(i-1.5f)*3.55f:(i-5)*3.55f;float y=i<4?.88f:-1.70f;Button("Destination "+i,choices[i],x,y,3.28f,world,()=>ChooseWorld(choice));}
            // One-tap activity routes are always available on the existing destination screen.
            // Keep all seven world cards and the original roadside exploration path.
            for(int i=0;i<5;i++){
                int activity=i;float x=(i-2)*3.05f;string label=i<4?PlaceName[i]:"Lompat jurang";
                var shortcut=Button("Map activity "+i,candyActions[new[]{2,4,3,6,7}[i]],x,-3.65f,2.40f,world,()=>OpenMapActivity(activity));
                mapActivityLabels[i]=ShopText(map,"Map activity label "+i,new Vector3(x,-3.65f,0),label,2.50f,.38f,321);mapActivityLabels[i].gameObject.SetActive(false);
            }
            worldButton=Button("Change destination",choices[0],0,3.55f,1.5f,ride,()=>Enter(Stage.WorldSelect));
            startupStep="music";
            if(Application.isPlaying){soundscape=new FleetAudio(transform);UpdateAudioSuspension();}
            startupStep="initial screen and saved customization";
            ready=true;if(Application.isPlaying&&PlayerPrefs.HasKey(SaveKey))RestoreCustomization(PlayerPrefs.GetString(SaveKey));Enter(Stage.Select);
            if(!SelectScreenReady())throw new InvalidOperationException("Initial selection screen incomplete");
            startupStep="ready";return true;
        }
        SpriteRenderer ButtonShadow(SpriteRenderer source)
        {foreach(var c in controls)if(c.sprite==source&&c.shadow)return c.shadow;var shadow=Layer(source.transform,source.name+" depth shadow",source.sprite,source.sortingOrder-1,Vector3.zero,source.sprite.bounds.size.x);shadow.color=new Color(.08f,.16f,.22f,.32f);shadow.flipX=source.flipX;return shadow;}
        bool BuildGarageTray(int work)
        {
            // Generate a small set of reusable material sprites once, not per frame.
            const int n=96;garageTileTexture=new Texture2D(n,n,TextureFormat.RGBA32,false){name="Garage circular swatch",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            var pixels=new Color32[n*n];for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                float u=(x-47.5f)/46.5f,v=(y-47.5f)/46.5f,r=Mathf.Sqrt(u*u+v*v);
                float bevel=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.73f,.99f,r));
                byte shade=(byte)Mathf.RoundToInt(255*Mathf.Clamp01(.78f+.15f*v+.10f*bevel+.05f*Mathf.Max(0,v)));
                pixels[y*n+x]=new Color32(shade,shade,shade,(byte)Mathf.RoundToInt(255*Mathf.Clamp01((1-r)*46.5f)));}
            garageTileTexture.SetPixels32(pixels);garageTileTexture.Apply(false,true);garageTile=Sprite.Create(garageTileTexture,new Rect(0,0,n,n),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);garageTile.name="garage-circle";
            garageColorTexture=new Texture2D(n,n,TextureFormat.RGBA32,false){name="Garage enamel color",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                float u=(x-47.5f)/46.5f,v=(y-47.5f)/46.5f,r=Mathf.Sqrt(u*u+v*v);
                float light=Mathf.Clamp01(.76f+.23f*v+.16f*Mathf.Sqrt(Mathf.Max(0,1-r*r)));
                float glint=.31f*Mathf.Exp(-((u+.32f)*(u+.32f)*7f+(v-.55f)*(v-.55f)*25f));
                byte shade=(byte)Mathf.RoundToInt(255*Mathf.Clamp01(light+glint));
                pixels[y*n+x]=new Color32(shade,shade,shade,(byte)Mathf.RoundToInt(255*Mathf.Clamp01((1-r)*46.5f)));
            }
            garageColorTexture.SetPixels32(pixels);garageColorTexture.Apply(false,true);
            garageColor=Sprite.Create(garageColorTexture,new Rect(0,0,n,n),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);garageColor.name="garage-enamel";
            const int pw=560,ph=80;garagePanelTexture=new Texture2D(pw,ph,TextureFormat.RGBA32,false){name="Garage inset tray",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            var pp=new Color32[pw*ph];for(int y=0;y<ph;y++)for(int x=0;x<pw;x++){
                float dx=Mathf.Max(0,Mathf.Abs(x-(pw-1)*.5f)-(pw*.5f-12)),dy=Mathf.Max(0,Mathf.Abs(y-(ph-1)*.5f)-(ph*.5f-12));
                float edge=11.5f-Mathf.Sqrt(dx*dx+dy*dy),a=Mathf.Clamp01(edge),v=y/(float)(ph-1);
                float rim=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1,5,edge));
                float light=.78f+.23f*v+.18f*rim*(.35f+.65f*v);
                float sheen=.07f*Mathf.Exp(-Mathf.Pow((v-.92f)*13f,2));
                pp[y*pw+x]=new Color32((byte)(32*light+48*rim),(byte)(65*light+45*rim),(byte)(80*light+43*rim),(byte)Mathf.RoundToInt(255*a*(.96f+sheen*.04f)));
            }
            garagePanelTexture.SetPixels32(pp);garagePanelTexture.Apply(false,true);garagePanel=Sprite.Create(garagePanelTexture,new Rect(0,0,pw,ph),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);garagePanel.name="garage-tray";
            garageTrayBackground=Layer(transform,"Garage selection tray",garagePanel,301,new Vector3(0,-3.37f,0),13.8f);
            garageTrayBackground.color=Color.white;
            showroomNameplate=Layer(transform,"Showroom vehicle nameplate",garagePanel,299,new Vector3(0,-2.48f,0),5.9f);
            showroomNameplate.color=new Color(1,1,1,.93f);showroomNameplate.enabled=false;
            string[] tabs={"joy-workshop-tab-color","joy-workshop-tab-wheel","joy-workshop-tab-sticker"};
            for(int i=0;i<3;i++){int c=i;var art=candyActions[i==0?11:i==1?10:9];garageTabs[i]=Button("Garage category "+i,art,-4.95f+i*3.30f,-1.98f,2.48f,work,()=>SelectGarageCategory(c));}
            for(int i=0;i<Palette.Length;i++)AddGarageCell(0,i,garageColor,(i%9-4)*1.32f,i<9?-2.89f:-3.80f,.79f,Palette[i]);
            for(int i=0;i<WheelOptionCount;i++)AddGarageCell(1,i,i==0?fleet.DefaultWheel:wheelStyles[i-1],(i-5)*1.16f,-3.37f,1.00f,Color.white);
            // Keep stable sticker IDs for old saves. The rejected original yellow bolt is not offered.
            for(int i=2;i<=StickerOptionCount;i++)AddGarageCell(2,i,decals[i-1],(i-4)*2.12f,-3.37f,1.23f,Color.white);
            stickerGhost=Layer(transform,"Held sticker preview",null,330,Vector3.zero,1);stickerGhost.enabled=false;
            return true;
        }
        Sprite PolishGarageTab(Sprite source)
        {
            // Preserve the admitted Indonesian lettering and silhouette; add directional material depth.
            var rect=source.rect;int w=(int)rect.width,h=(int)rect.height;
            var rt=RenderTexture.GetTemporary(source.texture.width,source.texture.height,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default);
            var previous=RenderTexture.active;Texture2D tex=null;
            try{
                Graphics.Blit(source.texture,rt);RenderTexture.active=rt;
                tex=new Texture2D(w,h,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear,name=source.name+" enamel"};
                tex.ReadPixels(rect,0,0);var px=tex.GetPixels32();
                for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                    int i=y*w+x;var c=px[i];if(c.a==0)continue;
                    int high=Mathf.Max(c.r,Mathf.Max(c.g,c.b)),low=Mathf.Min(c.r,Mathf.Min(c.g,c.b));
                    if(high-low<35&&low>180)continue; // white label
                    float v=y/(float)Mathf.Max(1,h-1),light=.77f+.27f*v+.11f*Mathf.Exp(-Mathf.Pow((v-.91f)*13f,2));
                    px[i]=new Color32((byte)Mathf.Min(255,c.r*light),(byte)Mathf.Min(255,c.g*light),(byte)Mathf.Min(255,c.b*light),c.a);
                }
                tex.SetPixels32(px);tex.Apply(false,true);
                var result=Sprite.Create(tex,new Rect(0,0,w,h),new Vector2(source.pivot.x/w,source.pivot.y/h),source.pixelsPerUnit,0,SpriteMeshType.FullRect);
                result.name=source.name;garageTabArt.Add(result);return result;
            }catch{BrightPlayPaint.Release(tex);return source;}
            finally{RenderTexture.active=previous;RenderTexture.ReleaseTemporary(rt);}
        }
        void AddGarageCell(int category,int index,Sprite sprite,float x,float y,float size,Color tint)
        {
            int cat=category,id=index;
            var hit=Button("Garage option "+category+" "+index,garageTile,x,y,size,0,()=>{if(cat==0)Paint(id);else if(cat==1)SelectWheel(id);else SelectSticker(id);});
            var art=Layer(transform,"Garage option artwork "+category+" "+index,sprite,312,new Vector3(x,y,0),size*.79f);
            FitWardrobeIcon(art,size*.79f,size*.79f);art.color=tint;foreach(var c in controls)if(c.sprite==hit){c.art=art;c.artRest=art.transform.localPosition;break;}garageCells.Add(new GarageCell{category=category,index=index,hit=hit,art=art});
        }
        public bool GarageControlsDisjoint{get{if(Mode!=Stage.Garage)return false;for(int i=0;i<controls.Count;i++){var a=controls[i].sprite;if(!a.enabled)continue;var p=a.bounds;if(p.min.x< -8||p.max.x>8||p.min.y< -4.5f||p.max.y>4.5f)return false;for(int j=i+1;j<controls.Count;j++){var q=controls[j].sprite;if(!q.enabled)continue;var z=q.bounds;if(Mathf.Min(p.max.x,z.max.x)-Mathf.Max(p.min.x,z.min.x)>.015f&&Mathf.Min(p.max.y,z.max.y)-Mathf.Max(p.min.y,z.min.y)>.015f)return false;}}return true;}}
        void RefreshGarageTray()
        {
            if(!ready||garageTrayBackground==null)return;
            bool visible=Mode==Stage.Garage;garageTrayBackground.enabled=false;
            if(workshopBackdrop)workshopBackdrop.enabled=visible||Mode==Stage.Select||Mode==Stage.Wash;
            for(int i=0;i<serviceInteriors.Length;i++)if(serviceInteriors[i])serviceInteriors[i].enabled=activeVisit==i&&Mode==PlaceStage[i];
            if(showroomNameplate)showroomNameplate.enabled=false;
            for(int i=0;i<garageTabs.Length;i++){garageTabs[i].enabled=visible;garageTabs[i].color=i==garageCategory?Color.white:new Color(1,1,1,.86f);}
            var s=states[fleet.SelectedIndex];
            foreach(var c in garageCells){
                bool show=visible&&c.category==garageCategory;c.hit.enabled=c.art.enabled=show;
                if(c.category==1&&c.index==0){c.art.sprite=fleet.DefaultWheel;FitWardrobeIcon(c.art,.79f,.79f);}
                bool selected=c.category==0?c.index==s.paint:c.category==1?c.index==s.wheel:c.index==s.sticker;
                c.hit.color=selected?new Color32(255,229,132,255):new Color32(255,237,196,210);
            }
        }
        void ActivateControl(SpriteRenderer sr){foreach(var c in controls)if(c.sprite==sr){c.pulse=.17f;ButtonPressEvents++;break;}feedback?.PlayClick();}
        void AnimateControls(float dt){foreach(var c in controls){if(!c.shadow)continue;c.pulse=Mathf.Max(0,c.pulse-dt);float travel=c.sprite.enabled?Mathf.SmoothStep(0,1,Mathf.Min(c.pulse/.055f,(.17f-c.pulse)/.025f)):0;Vector3 drop=new Vector3(.018f,-.072f,0)*travel;c.sprite.transform.localPosition=c.rest+drop;if(c.art)c.art.transform.localPosition=c.artRest+drop;c.shadow.enabled=c.sprite.enabled;c.shadow.sprite=c.sprite.sprite;c.shadow.flipX=c.sprite.flipX;c.shadow.transform.localPosition=c.sprite.transform.InverseTransformVector(new Vector3(.018f,-.072f,0)-drop);c.shadow.color=new Color(.08f,.16f,.22f,.32f*(1-.65f*travel));}}
        public bool SelectScreenReady(){
            if(!ready||Mode!=Stage.Select||!garage.gameObject.activeSelf||outdoor.gameObject.activeSelf||map.gameObject.activeSelf||!fleet.gameObject.activeSelf||!stageHeading.enabled||!carLabel.enabled)return false;
            int count=0;foreach(var c in controls)if(c.sprite.enabled&&c.sprite.gameObject.activeInHierarchy&&c.sprite.sprite)count++;
            return count==3;
        }
        void Start(){
            try{
                if(!Initialize())throw new InvalidOperationException("Asset or component registration failed");
                Debug.Log("AHZA_FIELD_READY "+Application.version,this);
            }catch(Exception ex){
                ready=false;startupFailure=startupStep+": "+ex.GetType().Name;
                // Never expose a partially constructed scene with no usable navigation.
                if(view){view.cullingMask=0;view.clearFlags=CameraClearFlags.SolidColor;view.backgroundColor=new Color(.08f,.16f,.23f);}
                Debug.LogError("AHZA_FIELD_START_FAILED "+startupStep+" "+ex,this);
            }
        }
        void OnGUI(){
            if(startupFailure==null)return;
            float w=Mathf.Min(Screen.width*.86f,640),h=140;
            var area=new Rect((Screen.width-w)*.5f,(Screen.height-h)*.5f,w,h);
            GUI.Box(area,"Ahza Kids — gagal memulai");
            GUI.Label(new Rect(area.x+16,area.y+32,w-32,52),startupFailure);
            GUI.Label(new Rect(area.x+16,area.y+92,w-32,36),"Tutup dan buka kembali aplikasi.");
        }
        static AudioClip MakeSound(bool isHorn)
        {
            const int rate=22050;int count=isHorn?5512:rate;var a=new float[count];
            for(int i=0;i<count;i++){float t=i/(float)rate;if(isHorn){float u=i/(float)(count-1);float e=Mathf.Min(1,u*15)*Mathf.Min(1,(1-u)*7);a[i]=.45f*e*(.7f*Mathf.Sin(2*Mathf.PI*392*t)+.3f*Mathf.Sin(2*Mathf.PI*523*t));}
                else {float p=2*Mathf.PI*48*t;float pulse=Mathf.Sin(p)+.58f*Mathf.Sin(2*p)+.34f*Mathf.Sin(3*p)+.24f*Mathf.Sin(5*p)+.12f*Mathf.Sin(7*p);float modulation=.86f+.14f*Mathf.Cos(2*Mathf.PI*4*t);a[i]=.44f*(float)Math.Tanh(pulse)*modulation;}}
            var c=AudioClip.Create(isHorn?"Friendly horn":"Soft engine loop",count,1,rate,false);c.SetData(a,0);return c;
        }
        void FitDriverAndAccessories()
        {
            var s=states[fleet.SelectedIndex];
            driver.Fit(fleet.Seat-fleet.BodyRestPosition,fleet.DriverWidth,fleet.DriverAperture,fleet.CgiMaterialsActive);
            RefreshWardrobe();
            carLabel.sprite=carTitles[fleet.SelectedIndex];
            var selectedWheel=s.wheel==0?fleet.DefaultWheel:wheelStyles[s.wheel-1];fleet.SetWheelStyle(selectedWheel);
            decalMask.sprite=fleet.PaintMask;RefreshStickers();
            upgrade.enabled=false;RefreshGarageTray();
            foreach(var st in states)st.dirt?.SetVisible(st==s);
            fleet.SetWheelDirt(s.dirt?.DirtLoad??0,s.dirt?.SnowFraction??0);
        }
        public bool SelectVehicle(int i)
        {
            if(!ready||(Mode!=Stage.Select&&Mode!=Stage.Garage)||!fleet.Select(i))return false;
            ApplySavedPaint();FitDriverAndAccessories();bodyPulse=.42f;if(Mode==Stage.Select){openingTime=0;fleet.transform.localPosition=new Vector3(0,-.88f,0);fleet.SetWheelAngle(0);driver.React();feedback.Emit(fleet.Body.bounds.center,new Color32(255,224,125,255),2,false);soundscape?.Play(FleetAudio.Effect.Dress);}if(Application.isPlaying)Debug.Log("AHZA_FIELD_VEHICLE "+fleet.SelectedId,this);return true;
        }
        public void Paint(int color){if(ready&&Mode==Stage.Garage&&color>=0&&color<Palette.Length){states[fleet.SelectedIndex].paint=color;fleet.SetPaint(Palette[color]);MarkCustomizationChanged();if(activeVisit==2&&Application.isPlaying)Debug.Log("AHZA_FIELD_WORKSHOP_PAINT "+color,this);bodyPulse=.42f;feedback.Emit(fleet.Body.bounds.center,Palette[color],0);RefreshGarageTray();}}
        public void CycleWheel()=>SelectWheel((WheelChoice+1)%Mathf.Max(1,WheelOptionCount));
        public bool SelectWheel(int choice){if(!ready||Mode!=Stage.Garage||choice<0||choice>=WheelOptionCount)return false;var s=states[fleet.SelectedIndex];s.wheel=choice;MarkCustomizationChanged();FitDriverAndAccessories();if(activeVisit==2&&Application.isPlaying)Debug.Log("AHZA_FIELD_WORKSHOP_WHEEL "+choice,this);bodyPulse=.35f;soundscape?.Play(FleetAudio.Effect.Wheel);return true;}
        public void CycleSticker()=>SelectSticker(StickerChoice<2||StickerChoice>=StickerOptionCount?2:StickerChoice+1);
        public bool SelectSticker(int choice)
        {
            if(!ready||Mode!=Stage.Garage||choice<2||choice>StickerOptionCount)return false;
            states[fleet.SelectedIndex].sticker=choice;MarkCustomizationChanged();RefreshStickers();RefreshGarageTray();return true;
        }
        void RefreshStickers()
        {
            var s=states[fleet.SelectedIndex];
            for(int i=0;i<StickerCapacity;i++){
                var layer=stickerLayers[i];layer.enabled=i<s.stickers.Count;
                if(layer.enabled){var st=s.stickers[i];layer.sprite=decals[st.art-1];Fit(layer,.85f);layer.transform.localPosition=st.position;}
            }
        }
        bool StickerSurface(Vector3 world)
        {
            EnsureMask();var mask=states[fleet.SelectedIndex].mask;
            if(mask.Contains(world))return true;
            // Permit partially overlapping stickers; the registered paint mask clips all overhang.
            for(int i=0;i<8;i++){float angle=i*Mathf.PI/4;if(mask.Contains(world+new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),0)*.28f))return true;}
            return false;
        }
        public bool PlaceSticker(Vector3 world)
        {
            if(!ready||Mode!=Stage.Garage||!StickerSurface(world))return false;
            var s=states[fleet.SelectedIndex];if(s.stickers.Count>=StickerCapacity)return false;
            if(s.sticker<2)s.sticker=2;
            Vector3 pos=fleet.Body.transform.InverseTransformPoint(world);pos.z=0;
            s.stickers.Add(new Sticker{art=s.sticker,position=pos});MarkCustomizationChanged();RefreshStickers();feedback.Emit(world,Color.white,2);return true;
        }
        public bool MoveSticker(int i,Vector3 world)
        {
            if(!ready||Mode!=Stage.Garage||i<0||i>=PlacedStickerCount||!StickerSurface(world))return false;
            var pos=fleet.Body.transform.InverseTransformPoint(world);pos.z=0;var st=states[fleet.SelectedIndex].stickers[i];if((st.position-pos).sqrMagnitude<.000001f)return true;st.position=pos;MarkCustomizationChanged();RefreshStickers();return true;
        }
        public bool RemoveSticker(int i)
        {
            if(!ready||Mode!=Stage.Garage||i<0||i>=PlacedStickerCount)return false;
            states[fleet.SelectedIndex].stickers.RemoveAt(i);MarkCustomizationChanged();RefreshStickers();return true;
        }
        public bool UndoSticker()=>RemoveSticker(PlacedStickerCount-1);
        public void CycleUpgrade(){ /* retired legacy action; retained for source compatibility */ }
        TextMesh ShopText(Transform parent,string name,Vector3 pos,string value,float width,float height,int order){
            var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.localPosition=pos;
            var tm=go.AddComponent<TextMesh>();tm.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");tm.fontSize=64;tm.characterSize=.10f;tm.anchor=TextAnchor.MiddleCenter;tm.alignment=TextAlignment.Center;tm.color=new Color(1,.98f,.86f);
            var mr=go.GetComponent<MeshRenderer>();mr.sharedMaterial=tm.font.material;mr.sortingOrder=order;SetShopText(tm,value,width,height);return tm;
        }
        static void SetShopText(TextMesh tm,string value,float width,float height){
            if(!tm)return;
            tm.text=value;tm.transform.localScale=Vector3.one;
            var size=tm.GetComponent<MeshRenderer>().bounds.size;
            tm.transform.localScale=Vector3.one*Mathf.Min(width/Mathf.Max(.01f,size.x),height/Mathf.Max(.01f,size.y));
        }
        bool BuildInvitation(){
            var panel=NewArt("LookV14/invitation-panel");var atlas=NewArt("LookV14/invitation-icons");
            if(!panel||!atlas||panel.texture.width!=1536||panel.texture.height!=864||atlas.texture.width!=1536||atlas.texture.height!=1024)return false;
            for(int i=0;i<4;i++)invitationIcons[i]=Sprite.Create(atlas.texture,new Rect((i%2)*768,(1-i/2)*512,768,512),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
            invitationPanel=Layer(transform,"CGI roadside invitation",panel,380,new Vector3(0,1.10f,0),8.2f);
            invitationIllustration=Layer(transform,"Roadside invitation illustration",invitationIcons[0],381,new Vector3(-2.14f,1.30f,0),2.10f);
            invitationTitle=ShopText(transform,"Invitation title",new Vector3(.98f,1.83f,0),"",4.25f,.40f,383);
            invitationSubtitle=ShopText(transform,"Invitation subtitle",new Vector3(.98f,1.25f,0),"",4.15f,.27f,383);
            invitationTitle.color=new Color(.08f,.25f,.29f);invitationSubtitle.color=new Color(.15f,.36f,.40f);
            // Authored 2x RGBA candy faces from the editable V14 Figma geometry.
            var noArt=NewArt("LookV14/invitation-no-candy");var yesArt=NewArt("LookV14/invitation-yes-candy");
            if(!noArt||!yesArt||noArt.texture.width!=440||noArt.texture.height!=152||yesArt.texture.width!=440||yesArt.texture.height!=152)return false;
            invitationNo=Layer(transform,"Invitation no",noArt,382,new Vector3(-.14f,.46f,0),2f);
            invitationYes=Layer(transform,"Invitation yes",yesArt,382,new Vector3(2f,.46f,0),2f);
            invitationNoText=ShopText(transform,"Invitation decline label",invitationNo.transform.localPosition+Vector3.up*.05f,"Tidak, lanjut",1.82f,.29f,383);
            invitationYesText=ShopText(transform,"Invitation accept label",invitationYes.transform.localPosition+Vector3.up*.05f,"Ya, masuk",1.82f,.29f,383);
            invitationNoText.fontStyle=invitationYesText.fontStyle=FontStyle.Bold;
            SetShopText(invitationNoText,"Tidak, lanjut",1.82f,.29f);SetShopText(invitationYesText,"Ya, masuk",1.82f,.29f);
            invitationNoText.color=new Color32(113,58,19,255);invitationYesText.color=new Color32(36,82,27,255);
            // One non-interactive, pooled press echo; navigation commits on touch-down.
            invitationClickFace=Layer(transform,"Invitation tactile feedback",noArt,384,Vector3.zero,2f);
            invitationClickText=ShopText(transform,"Invitation tactile label",Vector3.zero,"",1.82f,.29f,385);
            invitationClickText.fontStyle=FontStyle.Bold;
            ClearInvitationClick();SetInvitationVisible(false);return true;
        }
        void SetInvitationVisible(bool visible){
            if(!invitationPanel)return;
            if(visible)ClearInvitationClick();
            invitationPanel.enabled=false;invitationIllustration.enabled=invitationNo.enabled=invitationYes.enabled=visible;
            invitationTitle.gameObject.SetActive(visible);invitationSubtitle.gameObject.SetActive(visible);invitationNoText.gameObject.SetActive(visible);invitationYesText.gameObject.SetActive(visible);
            if(!visible)invitationKind=-1;
        }
        void ClearInvitationClick(){
            invitationClickTime=0;
            if(invitationClickFace)invitationClickFace.enabled=false;
            if(invitationClickText)invitationClickText.gameObject.SetActive(false);
        }
        void PlayInvitationClick(bool yes){
            var face=yes?invitationYes:invitationNo;var label=yes?invitationYesText:invitationNoText;
            invitationClickFace.sprite=face.sprite;invitationClickFace.transform.localPosition=face.transform.localPosition-Vector3.up*.045f;
            var s=face.transform.localScale;invitationClickFace.transform.localScale=new Vector3(s.x*.96f,s.y*.82f,s.z);
            invitationClickFace.color=Color.white;invitationClickFace.enabled=true;
            invitationClickInk=label.color;invitationClickText.color=invitationClickInk;
            invitationClickText.text=label.text;invitationClickText.transform.localScale=label.transform.localScale*.96f;
            invitationClickText.transform.localPosition=invitationClickFace.transform.localPosition+Vector3.up*.025f;
            invitationClickText.gameObject.SetActive(true);invitationClickTime=InvitationClickSeconds;
        }
        void AdvanceInvitationClick(float dt){
            if(invitationClickTime<=0)return;
            invitationClickTime=Mathf.Max(0,invitationClickTime-dt);
            if(invitationClickTime<=0){ClearInvitationClick();return;}
            float alpha=Mathf.Clamp01(invitationClickTime/.085f);
            invitationClickFace.color=new Color(1,1,1,alpha);
            var ink=invitationClickInk;ink.a=alpha;invitationClickText.color=ink;
        }
        void RememberEncounter(RouteStop stop){encounterRegion=ActiveRegion;encounterKind=stop.Kind;encounterAt=stop.At;}
        void UpdateInvitation(){
            if(!invitationPanel||!IsRegionalRide||shopStopping){SetInvitationVisible(false);return;}
            if(!FindStop(-1,true,out var stop)){encounterRegion=encounterKind=-1;SetInvitationVisible(false);return;}
            // Optional stops must yield to a reachable rescue or a water action already in progress.
            // Forget only a displaced, unanswered offer; a declined encounter stays suppressed.
            if(FireInReach||GardenWaterActive){
                if(invitationKind>=0)encounterRegion=encounterKind=-1;
                SetInvitationVisible(false);return;
            }
            bool same=encounterRegion==ActiveRegion&&encounterKind==stop.Kind&&Mathf.Approximately(encounterAt,stop.At);
            if(same)return;
            if(speed<=.1f||CanyonFalling||CanyonClimbing){SetInvitationVisible(false);return;}
            RememberEncounter(stop);invitationKind=stop.Kind;
            invitationIllustration.sprite=invitationIcons[stop.Kind];
            SetShopText(invitationTitle,InvitationTitles[stop.Kind],4.25f,.40f);
            SetShopText(invitationSubtitle,InvitationSubtitles[stop.Kind],4.15f,.27f);
            SetInvitationVisible(true);
            if(Application.isPlaying)Debug.Log("AHZA_FIELD_INVITE "+PlaceId[stop.Kind],this);
        }
        public bool RespondToInvitation(bool yes){
            if(invitationKind<0||!IsRegionalRide)return false;
            int kind=invitationKind;SetInvitationVisible(false);feedback.PlayClick();ButtonPressEvents++;
            if(Application.isPlaying)Debug.Log("AHZA_FIELD_INVITE_CHOICE "+PlaceId[kind]+" "+(yes?"yes":"no"),this);
            bool accepted=!yes||RequestPlaceStop(kind);
            if(accepted)PlayInvitationClick(yes);
            return accepted;
        }
        public void OpenWardrobe(){if(ready&&Mode==Stage.Garage)Enter(Stage.Wardrobe);}
        public bool RequestShopStop()=>RequestPlaceStop(1);
        bool RequestPlaceStop(int place){
            if(!IsRegionalRide||place<0||place>=PlaceKindCount||shopStopping||!FindStop(place,true,out var stop))return false;
            RememberEncounter(stop);SetInvitationVisible(false);pendingPlace=place;pendingRegion=ActiveRegion;pendingStopAt=stop.At;shopStopping=true;ResetPedals();
            if(speed<=.035f&&!Airborne)BeginPlaceVisit(place);
            return true;
        }
        void BeginPlaceVisit(int place){
            // Keep exact route coordinates and fleet customization; no new world or cloned vehicle.
            activeVisit=place==1?-1:place;
            if(Application.isPlaying)Debug.Log("AHZA_FIELD_PLACE_ENTER "+PlaceId[place],this);
            Enter(PlaceStage[place]);
            if(Application.isPlaying&&place!=1&&ServiceInteriorId==PlaceId[place])Debug.Log("AHZA_FIELD_INTERIOR "+ServiceInteriorId,this);
        }
        public bool SelectLook(int choice){
            if(!ready||!Dressing||choice<0||choice>=FleetLookArt.Count)return false;
            var st=states[fleet.SelectedIndex];
            if(!OwnsLook(st.character,choice)){
                if(Mode!=Stage.Shop||coins<LookPrices[choice]||choice==FleetLookArt.Winter&&!WinterStock)return false;
                coins-=LookPrices[choice];ownedLooks[st.character]|=1<<choice;
            }
            st.look=choice;MarkCustomizationChanged();RefreshWardrobe();wardrobePreview.React();soundscape?.Play(FleetAudio.Effect.Dress);
            if(Application.isPlaying)Debug.Log("AHZA_FIELD_LOOK "+st.character+" "+choice+" "+coins,this);
            return true;
        }
        void RefreshShop(){
            bool show=Dressing;
            if(!rackAction)return;
            if(shopTitle){shopTitle.gameObject.SetActive(Mode==Stage.Shop);SetShopText(shopTitle,RegionalBoutiqueName,5.5f,.5f);}
            coinText.gameObject.SetActive(show);SetShopText(coinText,coins+" koin",3.5f,.43f);
            rackName.gameObject.SetActive(show);rackActionText.gameObject.SetActive(show);
            rackLeft.enabled=rackRight.enabled=rackAction.enabled=show;
            foreach(var sr in lookCards)if(sr)sr.enabled=false;
            if(show){
                int previous=rackFocus>=0?rackFocus:LookChoice,oldCount=rackCount;
                rackCount=0;int focused=0;
                for(int i=0;i<FleetLookArt.Count;i++)if(RackEligible(i)){
                    if(i==previous)focused=rackCount;
                    rackIds[rackCount++]=i;lookCards[i].sprite=lookArt.Standing(CharacterChoice,i);
                }
                if(rackCount!=oldCount||rackFocus<0||!RackEligible(previous)){rackPosition=focused;ResetRackPointer();}
                rackTextFocus=-1;LayoutRack();
            }
            AnimateControls(0);UpdateShopStop();
        }
        void LayoutRack(){
            if(!Dressing||rackCount==0)return;
            for(int slot=0;slot<rackCount;slot++){
                int id=rackIds[slot];var sr=lookCards[id];float d=RackDistance(slot),a=d*RackStep,depth=Mathf.Cos(a);
                bool visible=Mathf.Abs(d)<RackVisible;sr.enabled=visible;if(!visible)continue;
                float front=Mathf.Clamp01((depth-.25f)/.75f);
                float fade=Mathf.Clamp01((RackVisible-Mathf.Abs(d))/.46f);
                Fit(sr,Mathf.Lerp(1.80f,3.65f,front));
                sr.transform.localPosition=new Vector3(RackCenter+RackRadius*Mathf.Sin(a),.20f+.74f*(1-front),0);
                sr.sortingOrder=310+Mathf.RoundToInt(front*55);
                sr.color=new Color(1,1,1,fade*Mathf.Lerp(.64f,1,front)*(Mode==Stage.Wardrobe&&!OwnsLook(CharacterChoice,id)?.62f:1));
            }
            int focus=RackFocusedId;rackFocus=focus;lookPage=focus/LookPageSize;
            if(focus==rackTextFocus)return;rackTextFocus=focus;
            bool owned=OwnsLook(CharacterChoice,focus),equipped=focus==LookChoice;
            rackName.color=new Color(1,.98f,.86f);SetShopText(rackName,LookNames[CharacterChoice,focus],4.8f,.40f);
            rackAction.sprite=owned?rackGreen:rackAmber;
            string label=equipped?"Dipakai":owned?"Pakai":Mode==Stage.Shop?(coins>=LookPrices[focus]?"Beli "+LookPrices[focus]+" koin":"Butuh "+LookPrices[focus]+" koin"):"Di toko";
            rackActionText.color=owned?new Color32(36,82,27,255):new Color32(113,58,19,255);
            SetShopText(rackActionText,label,2.62f,.35f);
            rackAction.sortingOrder=370;rackName.GetComponent<MeshRenderer>().sortingOrder=371;rackActionText.GetComponent<MeshRenderer>().sortingOrder=372;
        }
        void ShiftRack(int delta){
            if(rackCount==0)return;
            ResetRackPointer();rackPosition=Mathf.Repeat(Mathf.Round(rackPosition)+delta,rackCount);LayoutRack();feedback.PlayClick();
        }
        bool BeginRack(Vector3 p){
            if(!Dressing||p.x<.12f||p.x>7.42f||p.y< -1.65f||p.y>2.40f||rackCount==0)return false;
            rackVelocity=0;rackSnap=false;rackPointer=true;rackMoved=false;rackStartX=rackLastX=p.x;rackLastMotion=Time.unscaledTime;rackTap=-1;
            int top=-1;for(int i=0;i<lookCards.Length;i++){var sr=lookCards[i];if(sr.enabled&&sr.bounds.Contains(p)&&sr.sortingOrder>top){top=sr.sortingOrder;rackTap=i;}}
            return true;
        }
        void MoveRack(Vector3 p){
            float dx=p.x-rackLastX;
            if(!rackMoved&&Mathf.Abs(p.x-rackStartX)>.12f){rackMoved=true;dx=p.x-rackStartX;}
            rackLastX=p.x;
            if(!rackMoved||Mathf.Abs(dx)<.0001f)return;
            float dt=Mathf.Max(.012f,Time.unscaledTime-rackLastMotion);rackLastMotion=Time.unscaledTime;
            float slots=-dx*RackDragScale;rackPosition=Mathf.Repeat(rackPosition+slots,rackCount);
            rackVelocity=Mathf.Lerp(rackVelocity,Mathf.Clamp(slots/dt,-5f,5f),.55f);LayoutRack();
        }
        void EndRack(){
            if(!rackPointer)return;
            rackPointer=false;
            if(!rackMoved){
                for(int i=0;i<rackCount;i++)if(rackIds[i]==rackTap){rackPosition=i;feedback.PlayClick();break;}
                rackVelocity=0;
            }else if(Time.unscaledTime-rackLastMotion>.12f)rackVelocity=0;
            rackSnap=true;rackTap=-1;LayoutRack();
        }
        void AdvanceRack(float dt){
            if(!Dressing||rackPointer||!rackSnap||rackCount==0)return;
            if(Mathf.Abs(rackVelocity)>.10f){rackPosition=Mathf.Repeat(rackPosition+rackVelocity*dt,rackCount);rackVelocity*=Mathf.Exp(-6f*dt);}
            else{
                float target=Mathf.Round(rackPosition),delta=target-rackPosition;
                if(Mathf.Abs(delta)<.005f){rackPosition=Mathf.Repeat(target,rackCount);rackSnap=false;rackVelocity=0;}
                else rackPosition=Mathf.Repeat(rackPosition+delta*(1-Mathf.Exp(-14f*dt)),rackCount);
            }
            LayoutRack();
        }
        void BuildDestinationBeacons(){
            // One small shared radial texture, four bounded renderers; no per-frame allocations or realtime lights.
            const int n=128;beaconTexture=new Texture2D(n,n,TextureFormat.RGBA32,false){name="Destination radial rays",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            var pixels=new Color32[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                float dx=(x+.5f)/n*2-1,dy=(y+.5f)/n*2-1,r=Mathf.Sqrt(dx*dx+dy*dy);
                float theta=Mathf.Atan2(dy,dx),falloff=1-Mathf.SmoothStep(.12f,1f,r);
                float spokes=Mathf.Pow(.5f+.5f*Mathf.Cos(theta*12f),7f);
                float halo=falloff*falloff*.72f,rays=falloff*spokes*.63f;
                float a=Mathf.Clamp01(halo+rays)*Mathf.SmoothStep(0,1,Mathf.Clamp01((dy+.45f)/.45f));
                pixels[y*n+x]=new Color32(255,255,255,(byte)Mathf.RoundToInt(a*255));
            }
            beaconTexture.SetPixels32(pixels);beaconTexture.Apply(false,true);
            beaconArt=Sprite.Create(beaconTexture,new Rect(0,0,n,n),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
            beaconArt.name="Soft destination beacon";
            for(int i=0;i<placeBeacons.Length;i++){var b=Layer(outdoor,"Destination beacon "+PlaceId[i],beaconArt,-19,Vector3.zero,7.4f);b.enabled=false;placeBeacons[i]=b;}
        }
        void UpdateShopStop(){
            if(!shopStop)return;
            bool nearby=ShopNearby;
            if(nearby&&!shopWasNearby&&Application.isPlaying)Debug.Log("AHZA_FIELD_SHOP_NEARBY",this);
            shopWasNearby=nearby;
            int place=NearbyPlace;
            if(place!=announcedPlace&&place>=0&&Application.isPlaying)Debug.Log("AHZA_FIELD_PLACE_NEARBY "+PlaceId[place],this);
            announcedPlace=place;UpdateInvitation();
            bool show=Mode==Stage.Ride;
            shopStop.enabled=show&&place>=0;shopGuidePlate.enabled=false;shopStopText.gameObject.SetActive(false);
            if(place>=0){int icon=place==0?2:place==1?4:place==2?3:6;shopStop.sprite=candyActions[icon];}
            for(int i=0;i<placeSigns.Length;i++){
                var sign=placeSigns[i];if(!sign)continue;
                bool exists=FindStop(i,false,out var stop);
                float x=exists?rideX+stop.At-regionDistance:30f;
                sign.transform.localPosition=new Vector3(x,Ground+(i==1?2.9f:.64f),0);
                sign.enabled=show&&exists&&Mathf.Abs(x)<11f;
                float light=1f-.10f*nightAmount;sign.color=new Color(light,light,light,1);
                var beacon=placeBeacons[i];if(beacon){
                    bool becameVisible=sign.enabled&&!beacon.enabled;
                    beacon.enabled=sign.enabled;
                    if(becameVisible&&Application.isPlaying)Debug.Log("AHZA_FIELD_BEACON "+PlaceId[i],this);
                    if(beacon.enabled){
                        // The source sign remains unchanged. Radiance follows the actual building roof.
                        var roof=sign.bounds;Vector3 center=outdoor.InverseTransformPoint(new Vector3(roof.center.x,roof.max.y-.45f,roof.center.z));
                        beacon.transform.localPosition=center;
                        float pulse=.5f+.5f*Mathf.Sin(motionClock*1.65f+i*.7f);
                        var tint=i==0?new Color(.61f,.96f,1):i==1?new Color(1,.73f,.94f):i==2?new Color(1,.85f,.48f):new Color(1,.94f,.62f);
                        tint.a=Mathf.Lerp(.64f,.84f,pulse);beacon.color=tint;
                    }
                }
            }
            if(reverseCaption&&reverseCaption.gameObject.activeSelf!=(Mode==Stage.Ride&&reversing))reverseCaption.gameObject.SetActive(Mode==Stage.Ride&&reversing);
        }
        public bool ChooseCharacter(int choice)
        {
            if(!ready||!Dressing||choice<0||choice>=CharacterCount)return false;
            var st=states[fleet.SelectedIndex];st.character=choice;if(!OwnsLook(choice,st.look))st.look=0;MarkCustomizationChanged();RefreshWardrobe();
            wardrobePreview.React();soundscape?.Play(FleetAudio.Effect.Dress);if(Application.isPlaying)Debug.Log("AHZA_FIELD_CHARACTER "+choice,this);return true;
        }
        // Legacy saved slot values are retained for backwards-compatible snapshots;
        // they no longer produce overlays or control the visible character.
        public bool SetWardrobe(int slot,int choice){
            if(!ready||!Dressing||slot<0||slot>=WardrobeSlotCount||choice<0||choice>FleetWardrobeArt.Variants)return false;
            states[fleet.SelectedIndex].outfit[slot]=choice;MarkCustomizationChanged();return true;
        }
        void RefreshWardrobe()
        {
            var state=states[fleet.SelectedIndex];wardrobeArt.SelectCharacter(state.character);
            driver.SetLook(state.character,state.look);wardrobePreview.SetLook(state.character,state.look);
            for(int i=0;i<characterChoices.Length;i++)if(characterChoices[i])characterChoices[i].color=new Color(1,1,1,i==wardrobeArt.Character?1:.62f);
            RefreshShop();
        }
        static void FitWardrobeIcon(SpriteRenderer sr,float w,float h)
        {
            var size=sr.sprite.bounds.size;sr.transform.localScale=Vector3.one*Mathf.Min(w/Mathf.Max(.01f,size.x),h/Mathf.Max(.01f,size.y));
        }
        public void ReturnToGarage(){if(ready&&Mode==Stage.Ride)Enter(Dirty?Stage.Wash:Stage.Garage);}
        public void OpenWash(){if(ready&&Mode==Stage.Garage)Enter(Stage.Wash);}
        public void OpenWorkshop(){if(ready&&Mode==Stage.Wash)Enter(Stage.Garage);}
        public void Next(){if(!ready)return;if(Mode==Stage.Wardrobe){Enter(Stage.Garage);return;}if(Mode==Stage.Shop||activeVisit>=0&&(Mode==Stage.Wash||Mode==Stage.Garage||Mode==Stage.Select)){Enter(Stage.Ride);return;}if(Mode==Stage.WorldSelect){ChooseWorld(selectedWorld);return;}Enter(Mode==Stage.Select?Stage.Garage:Mode==Stage.Garage?Stage.WorldSelect:Mode==Stage.Ride?Stage.Wash:Stage.Ride);}
        public bool ChooseWorld(int i)
        {
            if(!ready||Mode!=Stage.WorldSelect||i<0||i>=WorldCount)return false;
            StartRoute(i,0);return true;
        }
        void StartRoute(int world,float start)
        {
            selectedWorld=world;worldButton.sprite=destinationCards[world];Fit(worldButton,1.5f);
            ResetRoute(world);phase=Mathf.Repeat(start,Period);AdvanceRoute(start);
            foreach(var strip in strips)strip.offset=Mathf.Repeat(start*strip.ratio,Tile);
            // Map travel is not earned driving distance; retain customization and actual balance.
            Enter(Stage.Ride);
        }
        public bool OpenMapActivity(int activity)
        {
            if(!ready||Mode!=Stage.WorldSelect||activity<0||activity>PlaceKindCount)return false;
            if(activity==PlaceKindCount){
                StartRoute(3,FleetCanyonCourse.Checkpoint);
                if(Application.isPlaying)Debug.Log("AHZA_FIELD_MAP_CANYON",this);
                return true;
            }
            // Prefer the current biome's closest wash or boutique. Workshop/dealer
            // intentionally exist only in the village and city.
            int region=ActiveRegion;
            if(DestinationCount(region,activity)==0)region=1;
            var stops=RouteStops[region];float at=-1,best=float.PositiveInfinity;
            foreach(var stop in stops)if(stop.Kind==activity){
                float score=Mathf.Abs(stop.At-(region==ActiveRegion?regionDistance:0f));
                if(score<best){best=score;at=stop.At;}
            }
            if(at<0)return false;
            StartRoute(region,Mathf.Max(0,at-4f));
            if(!RequestPlaceStop(activity))return false;
            if(Application.isPlaying)Debug.Log("AHZA_FIELD_MAP_ACTIVITY "+PlaceId[activity],this);
            return true;
        }
        public void Enter(Stage stage)
        {
            if(!ready||(int)stage<0||(int)stage>6)return;
            if(stage==Stage.Ride||stage==Stage.WorldSelect)activeVisit=-1;
            pendingPlace=pendingRegion=-1;announcedPlace=-1;lookPage=0;rackFocus=-1;ResetRackPointer();openingTime=0;SetInvitationVisible(false);
            pendingControl=null;treeWater?.Cancel();scenery?.ClearReactions();incomingScenery?.ClearReactions();wardrobePreview?.Reset();
            ResetAutomaticWash();
            if(foam!=null){foam.SetVisible(false);foam.Dispose();foam=null;}DisposeWheelFoam();
            washEffects.Clear();shine.Clear();driveEffects.Clear();stickerDrag=-1;paletteDrag=false;shopStopping=false;washWorked=false;
            canyonFallTime=-1;canyonClimbing=false;shopWasNearby=false;reversing=false;reverseHold=0;allowReverse=false;Mode=stage;garageCategory=0;if(stickerGhost)stickerGhost.enabled=false;soundscape?.SetStage(stage);ResetPedals();speed=0;rearAirborne=frontAirborne=false;rearVerticalSpeed=frontVerticalSpeed=0;rearTravel=frontTravel=bodyTravel=pitch=0;rearSpring=frontSpring=default(AxleSpring);rearGroundPrevious=frontGroundPrevious=0;enginePitch=.65f;hornCooldown=0;honkMotion=bodyPulse=0;washing=false;finger=-1;spongeHeld.enabled=false;feedback.Clear();if(motor.isPlaying)motor.Stop();if(horn.isPlaying)horn.Stop();StopRoadAudio();
            bool ride=stage==Stage.Ride,selectWorld=stage==Stage.WorldSelect;outdoor.gameObject.SetActive(ride);garage.gameObject.SetActive(!ride&&!selectWorld&&!Dressing);wardrobeRoom.enabled=Dressing;map.gameObject.SetActive(selectWorld);fleet.gameObject.SetActive(!selectWorld&&!Dressing);wardrobePreview.Root.gameObject.SetActive(Dressing);
            rideX=CarX;airDroop=cameraFollowSpeed=cameraLeadVelocity=0;fleet.transform.localPosition=ride?new Vector3(rideX,Ground,0):new Vector3(0,stage==Stage.Wash&&activeVisit==0?AutoWashFloorY:-.88f,0);
            fleet.transform.localScale=Vector3.one*(ride?RideScale:.92f);
            fleet.transform.localRotation=Quaternion.identity;fleet.SetSuspension(0,0,0,0);fleet.SetWheelAngle(0);
            FitDriverAndAccessories();foreach(var b in controls){b.pulse=0;b.sprite.enabled=(b.modes&Bit(stage))!=0;}
            if(activeVisit==0&&stage==Stage.Wash)washWorkshopShortcut.enabled=false;
            if(activeVisit==2&&stage==Stage.Garage){garageWashShortcut.enabled=false;previousCarControl.enabled=nextCarControl.enabled=false;}
            if(activeVisit==3&&stage==Stage.Select){selectNext.enabled=false;dealerExit.enabled=true;}
            RefreshGarageTray();RefreshShop();AnimateControls(0);
            gasFace.enabled=brakeFace.enabled=gasShadow.enabled=brakeShadow.enabled=ride;
            if(homeShadow)homeShadow.enabled=stage!=Stage.Select&&stage!=Stage.Shop;if(hornShadow)hornShadow.enabled=ride;if(garageNavShadow)garageNavShadow.enabled=ride;
            stageHeading.enabled=stage==Stage.Select||stage==Stage.Garage||stage==Stage.Wash||stage==Stage.Wardrobe;
            if(stageHeading.enabled){stageHeading.sprite=stage==Stage.Wardrobe?wardrobeEntry:stageTitles[stage==Stage.Select?0:stage==Stage.Garage?1:2];Fit(stageHeading,stage==Stage.Wardrobe?3.9f:6.5f);}
            carLabel.enabled=stage==Stage.Select;
            if(carLabel.enabled)Fit(carLabel,5.0f);
            if(stage==Stage.Wash){EnsureDirt();var s=states[fleet.SelectedIndex];s.dirt.BeginWash();foam=new BrightPlayPaint(fleet.Body,fleet.PaintMask,36,s.dirt,foamCells);var rear=fleet.RearWheel.GetComponent<SpriteRenderer>();var front=fleet.FrontWheel.GetComponent<SpriteRenderer>();rearFoam=new BrightPlayPaint(rear,rear.sprite,2,null,foamCells,true);frontFoam=new BrightPlayPaint(front,front.sprite,2,null,foamCells,true);SetWashTool(WashTool.Sponge);}
            if(ride){EnsureDirt();UpdateWorld();ApplyLighting();UpdateWeather(0);
                float r=fleet.WheelRadius*RideScale;
                rearTravel=WheelTrack(phase+fleet.RearAxleX*RideScale,r);frontTravel=WheelTrack(phase+fleet.FrontAxleX*RideScale,r);
                rearGroundPrevious=rearTravel;frontGroundPrevious=frontTravel;
                bodyTravel=(rearTravel+frontTravel)*.5f;
                pitch=FleetVehicleView.AxleBodyPitch((fleet.FrontAxleX-fleet.RearAxleX)*RideScale,frontTravel-rearTravel,0);
                fleet.SetAxleSuspension(rearTravel/RideScale,frontTravel/RideScale,0,0,rearTravel/RideScale,frontTravel/RideScale);}
            if(stage==Stage.Select&&activeVisit!=3){openingTime=1.05f;fleet.transform.localPosition=new Vector3(-1.10f,-.88f,0);driver.React();if(Application.isPlaying)soundscape?.Play(FleetAudio.Effect.Dress);}
            RefreshGardenHint();UpdateCanyonVisual();RefreshAutomaticWashUI();AnimateControls(0);
            if(Application.isPlaying){Debug.Log("AHZA_FIELD_STAGE "+stage,this);
                // Read-only selection target derived from the real registered driver and camera.
                if(stage==Stage.Select){
                    Vector3 target=view.WorldToViewportPoint(driver.Root.position);
                    Debug.Log("AHZA_FIELD_DRIVER_TARGET "+Mathf.RoundToInt((target.x-.5f)*16000)+" "+Mathf.RoundToInt((target.y-.5f)*9000),this);
                }
                if(stage==Stage.Shop){Debug.Log("AHZA_FIELD_SHOP_BALANCE "+coins,this);Debug.Log("AHZA_FIELD_SHOP_LAYOUT "+CharacterChoice+" "+VisibleLookCount,this);}if(stage==Stage.Wardrobe)Debug.Log("AHZA_FIELD_WARDROBE_BALANCE "+coins,this);}
        }
        void EnsureMask()
        {
            var s=states[fleet.SelectedIndex];if(s.mask==null)s.mask=new BrightPlayPaint(fleet.Body,fleet.PaintMask);
        }
        void EnsureDirt()
        {
            var s=states[fleet.SelectedIndex];if(s.dirt!=null)return;
            EnsureMask();s.dirt=new BrightPlayPaint(fleet.Body,fleet.PaintMask,35,null,null,true,fleet.CareSurfaces);s.dirt.PrepareDirt(1f,true);
        }
        void DepositContact(Vector3 point,bool splash)
        {
            if(speed<.35f||ClimateSnow>.5f)return;
            EnsureDirt();var s=states[fleet.SelectedIndex];
            // In snow country the surface is snow-covered: precipitation alone adds snow.
            // Road-contact mud resumes on non-snow road; physical impact/splash FX remain independent.
            float strength=Mathf.Lerp(.35f,1f,Mathf.Clamp01(speed/MaxSpeed));
            if(!splash)strength*=Mathf.Lerp(.75f,1f,ClimateRain);
            s.dirt.DepositAt(point,splash,strength);s.dirtContacts++;
            s.seeded=Mathf.Max(s.seeded,s.dirt.Count);
        }
        public void SetPedals(float gas,float brake)
        {
            if(!ready||Mode!=Stage.Ride)return;
            float g=float.IsNaN(gas)?0:Mathf.Clamp01(gas),br=float.IsNaN(brake)?0:Mathf.Clamp01(brake);if((g>.1f&&gasInput<=.1f)||(br>.1f&&brakeInput<=.1f)){ButtonPressEvents++;feedback?.PlayClick();}gasInput=g;brakeInput=br;allowReverse=true;if(br<=.1f||g>.1f)reverseHold=0;
            // Visual spring response is separate from physical pedal intent.
        }
        public void SetRunning(bool value){SetPedals(value?1:0,value?0:1);allowReverse=false;reverseHold=0;} // legacy explicit forward/stop command
        // A flat registered quad stays fixed. Inverse UV projection changes only pixels above the hinge.
        // Cast shadow is a separate silhouette, never baked into either contact plate or lower lever.
        void PosePedal(SpriteRenderer face,float travel)
        {
            if(!face)return;travel=Mathf.Clamp01(travel);
            face.color=Color.Lerp(Color.white,new Color(.93f,.95f,.98f,1),travel);
            if(pedalProperties!=null){pedalProperties.Clear();pedalProperties.SetFloat(PressId,travel);face.SetPropertyBlock(pedalProperties);}
            var shadow=face==gasFace?gasShadow:brakeShadow;
            if(shadow){
                float gap=1-Mathf.SmoothStep(0,1,Mathf.Clamp01(travel/.85f));
                shadow.color=new Color(0,0,0,.28f*gap);
                shadow.transform.localPosition=new Vector3(.04f*gap,-.08f*gap,0);
                shadow.enabled=face.enabled&&gap>0;
            }
        }
        public void ResetPedals(){gasFinger=brakeFinger=-1;mousePedal=0;reverseHold=0;allowReverse=false;gasInput=brakeInput=pedalGasVisual=pedalBrakeVisual=0;PosePedal(gasFace,0);PosePedal(brakeFace,0);}
        public void Honk(){if(!ready||Mode!=Stage.Ride||hornCooldown>0)return;hornCooldown=.25f;honkMotion=.36f;hornCount++;if(Application.isPlaying){horn.pitch=fleet.SelectedId=="fire"||fleet.SelectedId=="garbage"?.78f:1f;horn.Stop();horn.PlayOneShot(hornClip);}feedback.Emit(fleet.HornWorldPosition,new Color32(255,228,120,255),1,false);}
        static float Relative(float at,float now)=>Mathf.Repeat(at-now+Period*.5f,Period)-Period*.5f;
        static bool Crosses(float before,float advance,float at){float d=Mathf.Repeat(advance>=0?at-before:before-at,Period);return d>0&&d<=Mathf.Abs(advance);}
        void BindRegion(Strip[] target,FleetSceneryMotion trees,int world)
        {for(int i=0;i<3;i++)target[i].a.sprite=target[i].b.sprite=worlds[world][i];trees.Select(world);}
        void ResetRoute(int world)
        {
            encounterRegion=encounterKind=-1;SetInvitationVisible(false);routeIndex=Array.IndexOf(RouteOrder,world);regionDistance=routeBlend=0;routeTransition=false;routeTravel=routeHighWater=0;fireExtinguished=false;
            canyonAttempt=canyonForward=canyonRewarded=canyonClimbing=false;canyonFallTime=-1;canyonMessageTime=0;
            BindRegion(strips,scenery,world);incomingScenery.Select(-1);
            foreach(var strip in incomingStrips)strip.a.enabled=strip.b.enabled=false;
        }
        void AdvanceRoute(float step)
        {
            regionDistance+=step;
            if(regionDistance>=RegionDistance||regionDistance<0){
                if(regionDistance>=RegionDistance){regionDistance-=RegionDistance;routeIndex=(routeIndex+1)%RouteOrder.Length;}
                else{regionDistance+=RegionDistance;routeIndex=(routeIndex+RouteOrder.Length-1)%RouteOrder.Length;}
                routeBlend=0;routeTransition=false;fireExtinguished=false;
                BindRegion(strips,scenery,ActiveRegion);worldButton.sprite=destinationCards[ActiveRegion];Fit(worldButton,1.5f);incomingScenery.Select(-1);
                foreach(var strip in incomingStrips)strip.a.enabled=strip.b.enabled=false;
            }
            if(regionDistance>=RegionDistance-TransitionDistance){
                if(!routeTransition){routeTransition=true;BindRegion(incomingStrips,incomingScenery,IncomingRegion);foreach(var strip in incomingStrips)strip.a.enabled=strip.b.enabled=true;}
                routeBlend=Mathf.SmoothStep(0,1,(regionDistance-(RegionDistance-TransitionDistance))/TransitionDistance);
            }else if(routeTransition){
                routeTransition=false;routeBlend=0;incomingScenery.Select(-1);
                foreach(var strip in incomingStrips)strip.a.enabled=strip.b.enabled=false;
            }
        }
        static void TintStrip(Strip strip,Color color){strip.a.color=strip.b.color=color;}
        void UpdateWorld()
        {
            // Presentation-only vertical framing reveals the real cliff faces. All
            // physics and route coordinates remain unchanged; HUD stays fixed.
            float framing=CanyonFramingLift;
            outdoor.localPosition=new Vector3(0,framing,0);
            fleet.transform.localPosition=new Vector3(rideX,Ground+framing,0);
            canyonArt?.Update(ActiveRegion==3,regionDistance,rideX,Ground);
            foreach(var strip in strips){
                strip.a.transform.localPosition=new Vector3(-strip.offset,0,0);
                strip.b.transform.localPosition=new Vector3(Tile-strip.offset,0,0);
            }
            for(int i=0;i<3;i++){incomingStrips[i].a.transform.localPosition=strips[i].a.transform.localPosition;incomingStrips[i].b.transform.localPosition=strips[i].b.transform.localPosition;}
            for(int i=0;i<puddles.Length;i++){puddles[i].transform.localPosition=new Vector3(rideX+Relative(MudPositions[i],phase),Ground+.10f,0);puddles[i].enabled=ObstacleAllowed(MudPositions[i],MudWidths[i]*.5f);}
            ramp.transform.localPosition=new Vector3(rideX+Relative(RampAt,phase),Ground+RampHeight*.5f,0);ramp.enabled=ObstacleAllowed(RampAt,RampWidth*.5f);
            for(int i=0;i<potholes.Length;i++){
                var pos=new Vector3(rideX+Relative(Potholes[i],phase),Ground+.025f,0);
                potholes[i].transform.localPosition=potholeLips[i].transform.localPosition=pos;
                potholes[i].enabled=potholeLips[i].enabled=ObstacleAllowed(Potholes[i],HoleWidths[i]*.5f);
            }
            UpdateTerrain();UpdateCanyonVisual();UpdateFireEncounter();
        }
        // Analytic surface and launch profile: sample at each axle, not at the vehicle center.
        static readonly float[] HumpProfile={0,.252f,.379f,.524f,.670f,.801f,.908f,.981f,1,.981f,.913f,.806f,.675f,.529f,.383f,.252f,0};
        static float RampSurface(float x)
        {
            float half=RampWidth*.5f;
            if(x< -half||x>half)return 0;
            float t=(x+half)/RampWidth;
            // Measured silhouette of the Figma raster (top y, 17 equal intervals).
            float u=t*16f;int i=Mathf.Min(15,Mathf.FloorToInt(u));
            return RampHeight*Mathf.Lerp(HumpProfile[i],HumpProfile[i+1],u-i);
        }
        // Account for circular tire footprint, rather than waiting for the axle center to reach a slope.
        bool CanyonAt(float x)=>ActiveRegion==3&&FleetCanyonCourse.Contains(x);
        bool ObstacleAllowed(float position,float halfWidth)=>ActiveRegion!=3||FleetCanyonCourse.ObstacleAllowed(RouteCoordinate(position),halfWidth);
        public bool CanyonOrdinaryObstacleAllowed(float routeX,float halfWidth)=>FleetCanyonCourse.ObstacleAllowed(routeX,halfWidth);
        float RouteCoordinate(float position)=>regionDistance+Relative(position,phase);
        bool TrackSupported(float position)=>!CanyonAt(RouteCoordinate(position))||FleetCanyonCourse.Supported(RouteCoordinate(position));
        float WheelTrack(float position,float radius)
        {
            float x=RouteCoordinate(position);
            if(CanyonAt(x))return FleetCanyonCourse.WheelHeight(x,radius);
            return NormalWheelTrack(position,radius);
        }
        void UpdateCanyonVisual(){
            bool ride=Mode==Stage.Ride&&ActiveRegion==3;
            if(!canyonHint)return;
            // The existing gas pedal conveys the action; no repeated instruction or retry banner.
            bool success=ride&&canyonRewarded&&canyonMessageTime>0;
            canyonHintPlate.enabled=success;canyonHint.gameObject.SetActive(false);
            if(success){float scale=2.1f*(1+.04f*Mathf.Sin(canyonMessageTime*8f));Fit(canyonHintPlate,scale);}

        }
        // Falling is a bounded continuation of the actual axle pose, not an instant teleport.
        void BeginCanyonFall(float span)
        {
            canyonClimbing=false;canyonFallTime=0;
            canyonFallMean=(rearTravel+frontTravel)*.5f;
            canyonFallPitch=Mathf.Asin(Mathf.Clamp((frontTravel-rearTravel)/span,-.95f,.95f))*Mathf.Rad2Deg;
            canyonFallVelocity=Mathf.Min(-.8f,(rearVerticalSpeed+frontVerticalSpeed)*.5f);
            canyonFallHorizontal=SignedSpeed;
            canyonFallAngular=Mathf.Clamp((frontVerticalSpeed-rearVerticalSpeed)/Mathf.Max(.1f,span)*Mathf.Rad2Deg,-100f,100f);
            rearAirborne=frontAirborne=true;driver.React();
            if(Application.isPlaying)Debug.Log("AHZA_FIELD_CANYON_FALL",this);
        }
        void AdvanceCanyonFall(float dt)
        {
            canyonFallTime+=dt;canyonFallMean+=canyonFallVelocity*dt-.5f*Gravity*dt*dt;canyonFallVelocity-=Gravity*dt;
            float span=(fleet.FrontAxleX-fleet.RearAxleX)*RideScale;
            // Preserve momentum during the failed flight; no horizontal freeze or prescribed angle.
            float step=canyonFallHorizontal*dt;
            float r=fleet.WheelRadius*RideScale,mid=(fleet.FrontAxleX+fleet.RearAxleX)*RideScale*.5f;
            float half=FleetCanyonCourse.ProjectedHalfSpan(span,frontTravel-rearTravel);
            float limited=FleetCanyonCourse.ClampCliffStep(regionDistance+mid-half,rearTravel,r,step);
            limited=FleetCanyonCourse.ClampCliffStep(regionDistance+mid+half,frontTravel,r,limited);
            if(Mathf.Abs(limited-step)>.00001f)canyonFallHorizontal=0;
            step=limited;phase=Mathf.Repeat(phase+step,Period);AdvanceRoute(step);
            routeTravel+=step;
            foreach(var strip in strips)strip.offset=Mathf.Repeat(strip.offset+step*strip.ratio,Tile);
            canyonFallAngular=Mathf.MoveTowards(canyonFallAngular,-90f,dt*100f);
            canyonFallPitch=Mathf.Clamp(canyonFallPitch+canyonFallAngular*dt,-75f,65f);
            float fallPitch=canyonFallPitch;
            float delta=span*Mathf.Sin(fallPitch*Mathf.Deg2Rad);
            rearTravel=canyonFallMean-delta*.5f;frontTravel=canyonFallMean+delta*.5f;
            rearVerticalSpeed=frontVerticalSpeed=canyonFallVelocity;
            rearSpring.Advance(canyonFallVelocity,0,dt,RideScale);frontSpring.Advance(canyonFallVelocity,0,dt,RideScale);
            bodyTravel=canyonFallMean+(rearSpring.Offset+frontSpring.Offset)*.5f;pitch=fallPitch;
            fleet.SetAxleSuspension(rearTravel/RideScale,frontTravel/RideScale,rearSpring.Offset/RideScale,frontSpring.Offset/RideScale,-6f/RideScale,-6f/RideScale);
            motor.volume=Mathf.MoveTowards(motor.volume,.06f,dt*4f);skid.volume=Mathf.MoveTowards(skid.volume,0,dt*6f);
            UpdateWorld();
            if(canyonFallMean<-7.5f||canyonFallTime>=1.10f)RetryCanyon();
        }
        void RetryCanyon(){
            int beforeCoins=coins;
            CanyonRetries++;canyonAttempt=canyonForward=false;canyonMessageTime=2.4f;
            float rewind=regionDistance-FleetCanyonCourse.Checkpoint;
            float oldPhase=phase;phase=Mathf.Repeat(phase-rewind,Period);
            int wraps=Mathf.FloorToInt((oldPhase-rewind)/Period);laps=Mathf.Max(0,laps+wraps);
            // Rewind only route/camera position; earned distance high-water and customization survive.
            AdvanceRoute(-rewind);routeTravel-=rewind;
            float lead=rideX-CarX;
            foreach(var strip in strips)strip.offset=Mathf.Repeat(strip.offset+(-rewind+lead)*strip.ratio,Tile);
            Enter(Stage.Ride);
            if(Application.isPlaying)Debug.Log("AHZA_FIELD_CANYON_RETRY "+CanyonRetries+" "+Mathf.RoundToInt(regionDistance*1000)+" "+beforeCoins+" "+coins,this);
        }
        float NormalWheelTrack(float position,float radius)
        {
            float x=Relative(position,RampAt),half=RampWidth*.5f;
            if(ObstacleAllowed(RampAt,half)&&x>=-half-radius&&x<=half+radius){
                float height=RampSurface(x);
                for(int i=-8;i<=8;i++){
                    float dx=radius*i/8f;
                    float support=RampSurface(x+dx)+Mathf.Sqrt(Mathf.Max(0,radius*radius-dx*dx))-radius;
                    height=Mathf.Max(height,support);
                }
                return height;
            }
            for(int i=0;i<Potholes.Length;i++){float d=Mathf.Abs(Relative(position,Potholes[i])),halfHole=HoleWidths[i]*.5f;if(ObstacleAllowed(Potholes[i],halfHole)&&d<halfHole){float c=Mathf.Cos(d/halfHole*Mathf.PI*.5f);return -HoleDepths[i]*c*c;}}
            return 0;
        }
        // The track is geometry only. Each axle integrates gravity in elapsed time after takeoff.
        // Braking changes horizontal velocity but cannot pause the vertical trajectory.
        float AdvanceAxle(float position,float radius,float dt,bool launch,float takeoffSpeed,ref float height,ref float verticalSpeed,ref bool airborne)
        {
            float ground=WheelTrack(position,radius),route=RouteCoordinate(position);
            bool canyon=CanyonAt(route),supported=TrackSupported(position);
            if(launch&&!airborne){airborne=true;if(canyon)height=Mathf.Max(height,FleetCanyonCourse.RampRise);else if(supported)height=Mathf.Max(height,ground);verticalSpeed=takeoffSpeed*(canyon?FleetCanyonCourse.LaunchSlope:.36f);}
            if(!supported&&!airborne){airborne=true;verticalSpeed=0;}
            if(!airborne){height=ground;verticalSpeed=0;return ground;}
            float previousHeight=height;
            height+=verticalSpeed*dt-.5f*Gravity*dt*dt;
            verticalSpeed-=Gravity*dt;
            // Canyon contact is descending from above the actual road only. No corner
            // capture, upward snap or support on the vertical cliff face.
            bool strict=ActiveRegion==3&&canyonAttempt;
            if(supported&&height<=ground&&verticalSpeed<=0&&(!strict||previousHeight>=ground)){height=ground;verticalSpeed=0;airborne=false;}
            else if(supported&&!strict&&!canyon)height=Mathf.Max(height,ground);
            return ground;
        }
        bool InitializeTerrain(){
            var shader=Resources.Load<Shader>("AhzaWorldV2/ContinuousTerrain");
            var atlas=Resources.Load<Texture2D>("AhzaWorldV2/TerrainV13/material-atlas");
            var roadMaster=Resources.Load<Sprite>("AhzaWorldV2/TerrainV13/canyon-road-cliff-cap");
            if(!shader||!shader.isSupported||!atlas||atlas.width!=768||atlas.height!=512||!roadMaster||roadMaster.texture.width!=1536||roadMaster.texture.height!=1024)return false;
            terrainMaterial=new Material(shader){name="Continuous CGI road / verge / canyon"};
            terrainMaterial.SetTexture("_TerrainAtlas",atlas);
            terrainMaterial.SetTexture("_RoadMaster",roadMaster.texture);
            terrainMaterial.SetVector("_Course",new Vector4(FleetCanyonCourse.RampStart,FleetCanyonCourse.Lip,FleetCanyonCourse.Landing,FleetCanyonCourse.RampRise));
            terrainProperties=new MaterialPropertyBlock();
            strips[2].a.sharedMaterial=strips[2].b.sharedMaterial=incomingStrips[2].a.sharedMaterial=incomingStrips[2].b.sharedMaterial=terrainMaterial;
            foreach(var sr in new[]{strips[2].a,strips[2].b,incomingStrips[2].a,incomingStrips[2].b}){
                var scale=sr.transform.localScale;scale.y*=1.35f;sr.transform.localScale=scale;
            }
            return true;
        }
        void UpdateTerrain(){
            if(!terrainMaterial)return;
            // A shared world-coordinate sample is identical on the two tile edges,
            // independent of parallax, camera lead, reverse, or sprite UV registration.
            float origin=regionDistance-outdoor.TransformPoint(new Vector3(rideX,0,0)).x;
            float ground=outdoor.TransformPoint(new Vector3(0,Ground,0)).y;
            void Bind(Strip strip,int region,float offset){
                terrainProperties.Clear();
                terrainProperties.SetFloat("_Region",region);
                terrainProperties.SetFloat("_RouteOrigin",offset);
                terrainProperties.SetFloat("_GroundY",ground);
                strip.a.SetPropertyBlock(terrainProperties);strip.b.SetPropertyBlock(terrainProperties);
            }
            Bind(strips[2],ActiveRegion,origin);
            Bind(incomingStrips[2],IncomingRegion,origin-RegionDistance);

        }
        void InitializeDepth()
        {
            var shader=Resources.Load<Shader>("AhzaWorldV2/SceneryDepth");if(!shader||!shader.isSupported)return;
            farDepthMaterial=new Material(shader){name="Far scenery optical softness"};farDepthMaterial.SetFloat("_Radius",4.5f);
            middleDepthMaterial=new Material(shader){name="Middle scenery optical softness"};middleDepthMaterial.SetFloat("_Radius",1.35f);
            premiumNightMaterial=new Material(shader){name="Premium sky-only night blend"};premiumNightMaterial.SetFloat("_Radius",0);premiumNightMaterial.SetFloat("_SkyOverlay",1);premiumNightSky.sharedMaterial=premiumNightMaterial;
            strips[0].a.sharedMaterial=strips[0].b.sharedMaterial=incomingStrips[0].a.sharedMaterial=incomingStrips[0].b.sharedMaterial=farDepthMaterial;
            strips[1].a.sharedMaterial=strips[1].b.sharedMaterial=incomingStrips[1].a.sharedMaterial=incomingStrips[1].b.sharedMaterial=middleDepthMaterial;
        }
        void InitializeWeather()
        {
            const int n=32;weatherTexture=new Texture2D(n,n,TextureFormat.RGBA32,false){name="Weather soft particle",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            var px=new Color32[n*n];for(int y=0;y<n;y++)for(int x=0;x<n;x++){float dx=(x-15.5f)/15.5f,dy=(y-15.5f)/15.5f;float a=1-Mathf.Clamp01(Mathf.Sqrt(dx*dx+dy*dy));px[y*n+x]=new Color32(255,255,255,(byte)Mathf.RoundToInt(255*Mathf.SmoothStep(0,1,a)));}
            weatherTexture.SetPixels32(px);weatherTexture.Apply(false,true);weatherDot=Sprite.Create(weatherTexture,new Rect(0,0,n,n),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);weatherDot.name="Weather particle";
            for(int i=0;i<weather.Length;i++){
                weatherDrops[i].rng=unchecked(0x9e3779b9u*(uint)(i+1)^0x7f4a7c15u);
                ResetWeatherDrop(ref weatherDrops[i],i<WeatherCapacity/2,true);
                weather[i]=Layer(outdoor,"Weather "+i,weatherDot,i%3==0?42:-11,Vector3.zero,.1f);weather[i].enabled=false;
            }
        }
        static Color ClimateSky(int region)=>region==4?new Color(.91f,.95f,1):region==5?new Color(.63f,.72f,.82f):region==6?new Color(1,.90f,.66f):Color.white;
        float ClimateSnow=>(ActiveRegion==4?1-routeBlend:0)+(IncomingRegion==4?routeBlend:0);
        float ClimateRain=>(ActiveRegion==5?1-routeBlend:0)+(IncomingRegion==5?routeBlend:0);
        static float WeatherRandom(ref uint state){
            state^=state<<13;state^=state>>17;state^=state<<5;
            return (state&0x00ffffffu)/16777216f;
        }
        static void ResetWeatherDrop(ref WeatherDrop p,bool flake,bool initial){
            p.x=Mathf.Lerp(-9f,9f,WeatherRandom(ref p.rng));
            p.y=initial?Mathf.Lerp(-5.1f,5.1f,WeatherRandom(ref p.rng)):Mathf.Lerp(4.65f,5.4f,WeatherRandom(ref p.rng));
            p.depth=Mathf.Lerp(.55f,1.35f,WeatherRandom(ref p.rng));
            p.phase=WeatherRandom(ref p.rng)*6.2831853f;
            p.speed=(flake?Mathf.Lerp(.65f,1.75f,WeatherRandom(ref p.rng)):Mathf.Lerp(5.2f,8.8f,WeatherRandom(ref p.rng)))*p.depth;
            p.drift=flake?Mathf.Lerp(-.55f,.18f,WeatherRandom(ref p.rng)):-p.speed*Mathf.Lerp(.16f,.29f,WeatherRandom(ref p.rng));
            p.size=(flake?Mathf.Lerp(.07f,.16f,WeatherRandom(ref p.rng)):Mathf.Lerp(.018f,.038f,WeatherRandom(ref p.rng)))*p.depth;
            p.opacity=Mathf.Lerp(.40f,.88f,WeatherRandom(ref p.rng));
        }
        void UpdateWeather(float dt)
        {
            weatherClock+=dt;
            float snow=ClimateSnow,rain=ClimateRain;
            for(int i=0;i<weather.Length;i++){
                var p=weather[i];if(!p)continue;bool flake=i<WeatherCapacity/2;float strength=flake?snow:rain;
                if(strength<.01f){p.enabled=false;continue;}p.enabled=true;
                ref var drop=ref weatherDrops[i];
                float drift=drop.drift+(flake?.28f*Mathf.Sin(weatherClock*.8f+drop.phase):.10f*Mathf.Sin(weatherClock*1.7f+drop.phase));
                drop.x+=drift*dt;drop.y-=drop.speed*dt;
                if(drop.y< -5.1f)ResetWeatherDrop(ref drop,flake,false);
                if(drop.x< -9f)drop.x+=18f;else if(drop.x>9f)drop.x-=18f;
                p.transform.localPosition=new Vector3(drop.x,drop.y,0);
                float width=drop.size,height=flake?width:Mathf.Clamp(drop.speed*.046f,.19f,.60f);
                p.transform.localScale=new Vector3(width/.32f,height/.32f,1);
                p.transform.localRotation=Quaternion.Euler(0,0,flake?0:Mathf.Atan2(drift,drop.speed)*Mathf.Rad2Deg);
                p.color=new Color(.89f,.96f,1,strength*drop.opacity*(1-.25f*nightAmount));
            }
        }
        void ApplyLighting()
        {
            float t=Mathf.Repeat(rideClock,LightingPeriod);
            nightAmount=Mathf.SmoothStep(0,1,Mathf.Min(Mathf.Clamp01((t-17)/4),Mathf.Clamp01((31-t)/5)));
            nightSky.color=new Color(1,1,1,nightAmount);
            Color tone=Color.Lerp(Color.white,new Color(.49f,.58f,.79f,1),nightAmount);
            foreach(var sr in worldLighting)if(sr!=daySky&&sr!=nightSky)sr.color=tone;
            Color outgoing=tone,incoming=tone;outgoing.a=1-routeBlend;incoming.a=routeBlend;
            daySky.color=Color.Lerp(ClimateSky(ActiveRegion),ClimateSky(IncomingRegion),routeBlend);
            // An opaque far plate must remain opaque beneath a second opaque plate during source-over crossfade.
            bool fromPremium=PremiumFar(ActiveRegion),toPremium=PremiumFar(IncomingRegion);
            Color farOutgoing=outgoing;if(fromPremium&&toPremium)farOutgoing.a=1;
            TintStrip(strips[0],farOutgoing);TintStrip(incomingStrips[0],incoming);
            TintStrip(strips[1],outgoing);TintStrip(incomingStrips[1],incoming);
            float premiumCoverage=Mathf.Lerp(fromPremium?1f:0f,toPremium?1f:0f,routeBlend);
            premiumNightSky.enabled=premiumNightMaterial&&premiumCoverage*nightAmount>.001f;
            premiumNightSky.color=new Color(1,1,1,premiumCoverage*nightAmount);
            TintStrip(strips[2],tone);TintStrip(incomingStrips[2],incoming);canyonArt?.SetTint(tone);
            scenery.SetTint(outgoing);incomingScenery.SetTint(incoming);
        }
        public void Advance(float dt)
        {
            if(!ready||dt<=0||float.IsNaN(dt)||float.IsInfinity(dt))return;dt=Mathf.Min(.1f,dt);
            AdvanceInvitationClick(dt);AnimateControls(dt);if(pendingControl!=null){pendingControlTime-=dt;if(pendingControlTime<=0){var c=pendingControl;pendingControl=null;if(c.sprite.enabled)c.action();}}
            // Bound physics integration at 60 Hz even on a slower Android render frame.
            int steps=Mode==Stage.Ride?Mathf.Max(1,Mathf.CeilToInt(dt*60f)):1;float step=dt/steps;
            for(int i=0;i<steps;i++)AdvanceStep(step);
        }
        void AdvanceStep(float dt)
        {
            if(saveDirty){saveDelay-=dt;if(saveDelay<=0)SaveCustomization();}
            motionClock=Mathf.Repeat(motionClock+dt,120f);blinkClock=Mathf.Repeat(blinkClock+dt,3.7f);
            fleet.SetServicePhase(Mathf.Repeat(motionClock,1.4f)>=.7f);
            honkMotion=Mathf.Max(0,honkMotion-dt);float reaction=Mathf.Sin(Mathf.PI*honkMotion/.36f);
            driver.Pose(motionClock,dt,Mathf.Clamp01(speed/MaxSpeed),gasInput,reaction,brakeInput,Airborne,blinkClock>3.43f);
            if(Dressing){wardrobePreview.Pose(motionClock,dt,blinkClock>3.43f);AdvanceRack(dt);}
            feedback.Advance(dt);soundscape?.Advance(dt);
            if(Mode==Stage.Wash){AdvanceAutomaticWash(dt);states[fleet.SelectedIndex].dirt?.Flush();foam?.Flush();rearFoam?.Flush();frontFoam?.Flush();washEffects.Advance(dt);shine.Advance(dt);RefreshAutomaticWashUI();}
            if(Mode!=Stage.Ride){
                if(Mode==Stage.Select&&openingTime>0){
                    openingTime=Mathf.Max(0,openingTime-dt);float t=1-openingTime/1.05f;
                    float ease=1-Mathf.Pow(1-t,3);
                    fleet.transform.localPosition=new Vector3(-1.10f*(1-ease),-.88f,0);
                    fleet.SetWheelAngle(-80f*ease);fleet.SetSuspension(0,0,.11f*Mathf.Sin(Mathf.PI*t),0);
                    if(openingTime==0){fleet.SetSuspension(0,0,0,0);feedback.Emit(fleet.HornWorldPosition,new Color32(255,231,145,255),2,false);}
                }else if(bodyPulse>0){bodyPulse=Mathf.Max(0,bodyPulse-dt);float pulseLift=.07f*Mathf.Sin(Mathf.PI*bodyPulse/.42f);fleet.SetSuspension(0,0,pulseLift,0);}
                return;
            }
            float response=1-Mathf.Exp(-32*dt);
            pedalGasVisual=Mathf.Lerp(pedalGasVisual,gasInput,gasInput>pedalGasVisual?response:1-Mathf.Exp(-12*dt));pedalBrakeVisual=Mathf.Lerp(pedalBrakeVisual,brakeInput,brakeInput>pedalBrakeVisual?response:1-Mathf.Exp(-12*dt));
            PosePedal(gasFace,pedalGasVisual);PosePedal(brakeFace,pedalBrakeVisual);
            scenery.Advance(motionClock,dt);incomingScenery.Advance(motionClock,dt);
            hornCooldown=Mathf.Max(0,hornCooldown-dt);
            rideClock=Mathf.Repeat(rideClock+dt,LightingPeriod);
            if(CanyonFalling){AdvanceCanyonFall(dt);return;}
            float priorSpeed=speed,priorSigned=SignedSpeed;
            float traction=rearAirborne&&frontAirborne?0f:1f;
            if(reversing){
                bool back=!shopStopping&&allowReverse&&brakeInput>.1f&&gasInput<=.1f;
                float accel=back?6f*brakeInput:-(shopStopping||gasInput>.1f?16f:8f);
                speed=Mathf.Clamp(speed+(accel*traction-.10f*(1-traction))*dt,0,MaxReverseSpeed);
                if(speed<=.0001f&&!back&&!Airborne){speed=0;reversing=false;reverseHold=0;}
            }else{
                float acceleration=(shopStopping?-16f:brakeInput>0?-16f*brakeInput:gasInput>0?Mathf.Lerp(17f,5.5f,speed/MaxSpeed)*gasInput:-.62f)*traction-.10f*(1-traction);
                speed=Mathf.Clamp(speed+acceleration*dt,0,MaxSpeed);
                bool reverseIntent=!shopStopping&&allowReverse&&gasInput<=.1f&&brakeInput>.1f&&!Airborne&&speed<=.0001f&&priorSpeed<=.0001f;
                reverseHold=reverseIntent?reverseHold+dt:0;
                if(reverseHold>=ReverseDelay){reversing=true;reverseHold=0;speed=Mathf.Min(MaxReverseSpeed,6f*brakeInput*dt);if(Application.isPlaying)Debug.Log("AHZA_FIELD_REVERSE",this);}
            }
            float step=(priorSigned+SignedSpeed)*.5f*dt,old=phase;
            bool cliffImpact=false;
            if(ActiveRegion==3&&canyonAttempt){
                float radiusWall=fleet.WheelRadius*RideScale;
                float spanWall=(fleet.FrontAxleX-fleet.RearAxleX)*RideScale;
                float midWall=(fleet.FrontAxleX+fleet.RearAxleX)*RideScale*.5f;
                float halfWall=FleetCanyonCourse.ProjectedHalfSpan(spanWall,frontTravel-rearTravel);
                float limit=FleetCanyonCourse.ClampCliffStep(regionDistance+midWall-halfWall,rearTravel,radiusWall,step);
                limit=FleetCanyonCourse.ClampCliffStep(regionDistance+midWall+halfWall,frontTravel,radiusWall,limit);
                cliffImpact=Mathf.Abs(limit-step)>.00001f;step=limit;
                if(cliffImpact)speed=0;
            }
            distance+=Mathf.Abs(step);phase+=step;
            if(phase>=Period){phase-=Period;laps++;}else if(phase<0){phase+=Period;laps=Mathf.Max(0,laps-1);}
            AdvanceRoute(step);ApplyLighting();
            routeTravel+=step;double earned=Math.Max(0,routeTravel-routeHighWater);routeHighWater=Math.Max(routeHighWater,routeTravel);
            coinProgress+=(float)earned;if(coinProgress>=CoinInterval){coinProgress-=CoinInterval;if(coins<999)coins++;MarkCustomizationChanged();}
            if(shopStopping&&speed<=.035f&&!Airborne){
                int place=pendingPlace;
                if(IsRegionalRide&&place>=0&&pendingRegion==ActiveRegion&&Mathf.Abs(pendingStopAt-regionDistance)<=ShopApproach+ShopExitReach){BeginPlaceVisit(place);return;}
                pendingPlace=pendingRegion=-1;shopStopping=false;
            }
            var care=states[fleet.SelectedIndex];
            // Only snowfall can accumulate while parked; dry/wet asphalt never creates dirt by distance.
            float snowfall=ClimateSnow;
            if(snowfall>.01f){
                care.snowExposure+=dt*snowfall;
                if(care.snowExposure>=SnowInterval){
                    care.snowExposure-=SnowInterval;
                    care.dirt.AccumulateRoadDirt(false,1f,.5f,1f);
                    care.seeded=Mathf.Max(care.seeded,care.dirt.Count);
                }
            }else care.snowExposure=0;
            
            canyonMessageTime=Mathf.Max(0,canyonMessageTime-dt);
            float frontOffset=fleet.FrontAxleX*RideScale,rearOffset=fleet.RearAxleX*RideScale;
            // The renderer preserves a rigid wheelbase and contracts its horizontal projection when pitched.
            // Use that same projection for support/crossing throughout the canyon, not the flat rest sockets.
            float canyonSpan=frontOffset-rearOffset,canyonMid=(frontOffset+rearOffset)*.5f;
            bool canyonZone=ActiveRegion==3&&regionDistance>=FleetCanyonCourse.Start-canyonSpan&&regionDistance<=FleetCanyonCourse.End+canyonSpan;
            if(canyonZone){float half=FleetCanyonCourse.ProjectedHalfSpan(canyonSpan,frontTravel-rearTravel);rearOffset=canyonMid-half;frontOffset=canyonMid+half;}
            float frontRoute=regionDistance+frontOffset,rearRoute=regionDistance+rearOffset;
            bool frontCanyon=canyonZone&&step>0&&!frontAirborne&&frontRoute>FleetCanyonCourse.Lip&&frontRoute<FleetCanyonCourse.Landing&&frontRoute-step<=FleetCanyonCourse.Lip+.08f;
            bool rearCanyon=canyonZone&&step>0&&!rearAirborne&&rearRoute>FleetCanyonCourse.Lip&&rearRoute<FleetCanyonCourse.Landing&&rearRoute-step<=FleetCanyonCourse.Lip+.08f;
            bool frontLaunch=frontCanyon&&priorSpeed>0||ObstacleAllowed(RampAt,RampWidth*.5f)&&Mathf.Abs(step)>0&&priorSpeed>5f&&Crosses(old+frontOffset,step,RampAt-Mathf.Sign(step)*RampWidth*.18f);
            bool rearLaunch=rearCanyon&&priorSpeed>0||ObstacleAllowed(RampAt,RampWidth*.5f)&&Mathf.Abs(step)>0&&priorSpeed>5f&&Crosses(old+rearOffset,step,RampAt-Mathf.Sign(step)*RampWidth*.18f);
            if(frontCanyon){canyonAttempt=canyonForward=true;if(Application.isPlaying)Debug.Log("AHZA_FIELD_CANYON_LAUNCH",this);}
            if(ActiveRegion==3&&(!TrackSupported(phase+frontOffset)||!TrackSupported(phase+rearOffset)))canyonAttempt=true;
            if(frontLaunch){jumps++;driver.React();feedback.Emit(fleet.FrontWheel.position,new Color32(255,233,161,255),3,false);soundscape?.Play(FleetAudio.Effect.Jump);}
            angle=Mathf.Repeat(angle-step/(fleet.WheelRadius*RideScale)*Mathf.Rad2Deg,360);fleet.SetWheelAngle(angle);
            float effort=Mathf.Clamp01(speed/MaxSpeed);
            float radius=fleet.WheelRadius*RideScale;
            bool wasRearAirborne=rearAirborne,wasFrontAirborne=frontAirborne;
            float rearFall=rearVerticalSpeed,frontFall=frontVerticalSpeed;
            float rearGround=AdvanceAxle(phase+rearOffset,radius,dt,rearLaunch,priorSpeed,ref rearTravel,ref rearVerticalSpeed,ref rearAirborne);
            float frontGround=AdvanceAxle(phase+frontOffset,radius,dt,frontLaunch,priorSpeed,ref frontTravel,ref frontVerticalSpeed,ref frontAirborne);
            if(ActiveRegion==3&&canyonAttempt){
                // Insufficient flight or a physical wall impact fails; never hoist either axle.
                if(cliffImpact||frontTravel<FleetCanyonCourse.DropThreshold||rearTravel<FleetCanyonCourse.DropThreshold){BeginCanyonFall(canyonSpan);AdvanceCanyonFall(dt);return;}
                if(canyonForward&&!rearAirborne&&!frontAirborne&&rearRoute>=FleetCanyonCourse.Landing&&frontRoute>=FleetCanyonCourse.Landing){
                    canyonAttempt=canyonForward=canyonClimbing=false;CanyonClears++;
                    if(!canyonRewarded){int beforeCoins=coins;canyonRewarded=true;coins=Mathf.Min(999,coins+FleetCanyonCourse.Reward);MarkCustomizationChanged();canyonMessageTime=2.4f;
                        driver.React();feedback.Emit(fleet.Body.bounds.center,new Color32(255,222,79,255),3,false);feedback.PlayClick();
                        if(Application.isPlaying)Debug.Log("AHZA_FIELD_CANYON_CLEAR "+coins+" "+(coins-beforeCoins)+" "+Mathf.RoundToInt(regionDistance*1000),this);
                    }
                }else if(!rearAirborne&&!frontAirborne&&frontRoute<FleetCanyonCourse.Lip&&step<0){canyonAttempt=canyonForward=false;}
            }
            // Fixed-count geometry reconciliation after axle integration. Correct both supported tires
            // against their rendered positions; airborne trajectories remain independent.
            if(canyonZone){
                for(int i=0;i<5;i++){
                    float half=FleetCanyonCourse.ProjectedHalfSpan(canyonSpan,frontTravel-rearTravel);
                    rearOffset=canyonMid-half;frontOffset=canyonMid+half;
                    rearRoute=regionDistance+rearOffset;frontRoute=regionDistance+frontOffset;
                    if(!rearAirborne&&CanyonAt(rearRoute)){if(FleetCanyonCourse.Supported(rearRoute))rearTravel=rearGround=FleetCanyonCourse.WheelHeight(rearRoute,radius);else rearAirborne=true;}
                    if(!frontAirborne&&CanyonAt(frontRoute)){if(FleetCanyonCourse.Supported(frontRoute))frontTravel=frontGround=FleetCanyonCourse.WheelHeight(frontRoute,radius);else frontAirborne=true;}
                }
            }
            float landingSpeed=Mathf.Max(wasRearAirborne&&!rearAirborne?Mathf.Max(0,-rearFall+Gravity*dt):0,wasFrontAirborne&&!frontAirborne?Mathf.Max(0,-frontFall+Gravity*dt):0);
            // Touchdown is an audio event, not a second source of mechanical impulse.
            // The wheel's transition from falling velocity to road velocity excites only its own spring.
            if(landingSpeed>.05f)PlayLandingImpact(landingSpeed);
            float rearWheelVelocity=rearAirborne?rearVerticalSpeed:(rearGround-rearGroundPrevious)/dt;
            float frontWheelVelocity=frontAirborne?frontVerticalSpeed:(frontGround-frontGroundPrevious)/dt;
            rearGroundPrevious=rearGround;frontGroundPrevious=frontGround;
            float transfer=Mathf.Clamp((SignedSpeed-priorSigned)/dt*.0025f,-.04f,.04f);
            rearSpring.Advance(rearWheelVelocity,-transfer,dt,RideScale);
            frontSpring.Advance(frontWheelVelocity,transfer,dt,RideScale);
            float mean=(rearTravel+frontTravel)*.5f,span=canyonZone?canyonSpan:frontOffset-rearOffset;
            bodyTravel=mean+(rearSpring.Offset+frontSpring.Offset)*.5f;
            pitch=FleetVehicleView.AxleBodyPitch(span,frontTravel-rearTravel,frontSpring.Offset-rearSpring.Offset);
            // Keep the established chassis clearance on ramp crests. Apply a bounded
            // common geometric correction only for actual terrain intersection, not touchdown.
            float slope=Mathf.Tan(pitch*Mathf.Deg2Rad),clearance=(.50f+fleet.BodyLift)*RideScale;
            float support=bodyTravel,midOffset=(rearOffset+frontOffset)*.5f;
            for(int i=0;i<=8;i++){
                float offset=Mathf.Lerp(rearOffset,frontOffset,i/8f);
                float x=Relative(phase+offset,RampAt);
                float route=regionDistance+offset;
                if(CanyonAt(route)&&FleetCanyonCourse.Supported(route))support=Mathf.Max(support,FleetCanyonCourse.Surface(route)-clearance-(offset-midOffset)*slope);
                else if(!CanyonAt(route)&&ObstacleAllowed(RampAt,RampWidth*.5f)&&x>=-RampWidth*.5f&&x<=RampWidth*.5f)support=Mathf.Max(support,RampSurface(x)-clearance-(offset-midOffset)*slope);
            }
            float lift=Mathf.Min(support-bodyTravel,FleetVehicleView.SuspensionTravel*RideScale-Mathf.Max(rearSpring.Offset,frontSpring.Offset));
            if(lift>0){rearSpring.Support(lift,RideScale);frontSpring.Support(lift,RideScale);bodyTravel+=lift;}
            // Compatibility telemetry only; never add another global droop at rendering.
            airDroop=Mathf.Max(rearAirborne?Mathf.Max(0,rearSpring.Offset):0,frontAirborne?Mathf.Max(0,frontSpring.Offset):0)/RideScale;
            // One virtual camera origin for scenery and physical track. Velocity lag creates
            // a short launch lead, not a permanent throttle-dependent screen offset.
            cameraFollowSpeed=Mathf.Lerp(cameraFollowSpeed,SignedSpeed,1-Mathf.Exp(-dt/.65f));
            float priorLead=rideX-CarX;
            float targetLead=Mathf.Clamp((speed-cameraFollowSpeed)*.23f,0,.90f);
            float lead=Mathf.SmoothDamp(priorLead,targetLead,ref cameraLeadVelocity,.32f,2.5f,dt);
            // Never scroll backward during launch; no screen shake, vertical bob or zoom.
            lead=step<0?Mathf.Clamp(lead,Mathf.Max(0,priorLead+step),priorLead):Mathf.Clamp(lead,0,Mathf.Min(.90f,priorLead+step));
            rideX=CarX+lead;
            float cameraStep=step-(lead-priorLead);
            foreach(var strip in strips)strip.offset=Mathf.Repeat(strip.offset+cameraStep*strip.ratio,Tile);
            fleet.transform.localPosition=new Vector3(rideX,Ground,0);
            fleet.SetAxleSuspension(rearTravel/RideScale,frontTravel/RideScale,rearSpring.Offset/RideScale,frontSpring.Offset/RideScale,rearGround/RideScale,frontGround/RideScale);
            // Trigger at actual axle contact after gravity and suspension are resolved.
            for(int i=0;i<MudPositions.Length;i++){
                float edge=MudPositions[i]-(step>=0?1:-1)*MudWidths[i]*.5f;
                if(!frontAirborne&&!CanyonAt(frontRoute)&&ObstacleAllowed(MudPositions[i],MudWidths[i]*.5f)&&Crosses(old+frontOffset,step,edge)){var point=fleet.FrontWheel.position-Vector3.up*radius;mudHits++;DepositContact(point,true);driveEffects.Splash(point,speed,true);}
                if(!rearAirborne&&!CanyonAt(rearRoute)&&ObstacleAllowed(MudPositions[i],MudWidths[i]*.5f)&&Crosses(old+rearOffset,step,edge)){var point=fleet.RearWheel.position-Vector3.up*radius;DepositContact(point,true);driveEffects.Splash(point,speed,true);}
            }
            impactCooldown=Mathf.Max(0,impactCooldown-dt);
            for(int i=0;i<Potholes.Length;i++){float edge=Potholes[i]-(step>=0?1:-1)*HoleWidths[i]*.36f;
                if(!frontAirborne&&!CanyonAt(frontRoute)&&ObstacleAllowed(Potholes[i],HoleWidths[i]*.5f)&&Crosses(old+frontOffset,step,edge))PotholeContact(fleet.FrontWheel.position-Vector3.up*radius);
                if(!rearAirborne&&!CanyonAt(rearRoute)&&ObstacleAllowed(Potholes[i],HoleWidths[i]*.5f)&&Crosses(old+rearOffset,step,edge))PotholeContact(fleet.RearWheel.position-Vector3.up*radius);
            }
            float slip=(!reversing?brakeInput:gasInput)*Mathf.Clamp01(priorSpeed/5f)*(traction>0?1:0);
            brakeSmokeClock-=dt;if(slip>.16f&&brakeSmokeClock<=0){brakeSmokeClock=.075f;if(!rearAirborne)driveEffects.BrakeSmoke(fleet.RearWheel.position-Vector3.up*radius,speed,slip);if(!frontAirborne)driveEffects.BrakeSmoke(fleet.FrontWheel.position-Vector3.up*radius,speed,slip*.80f);}
            if(Application.isPlaying){skid.volume=Mathf.MoveTowards(skid.volume,.43f*slip,dt*3.5f);skid.pitch=.85f+.35f*effort;if(slip>.12f&&!skid.isPlaying)skid.Play();else if(skid.volume<=.005f&&skid.isPlaying)skid.Stop();}
            care.dirt.Flush();fleet.SetWheelDirt(care.dirt.DirtLoad,care.dirt.SnowFraction);
            driveEffects.Advance(dt,brakeInput>0?0:gasInput,speed,nightAmount,fleet.SelectedId,brakeInput);
            UpdateWorld();UpdateWeather(dt);UpdateShopStop();
            if(treeWater.Active&&(gasInput>.1f||speed>1.5f||Airborne))treeWater.Cancel();
            if(treeWater.Advance(dt,scenery.BindingVersion,fleet.transform.TransformPoint(fleet.RoofSocket))){
                if(treeWater.Index==-1){
                    if(!fireExtinguished&&FireEncounterVisible){fireExtinguished=true;FireExtinguishedCount++;UpdateFireEncounter();
                        if(Application.isPlaying)Debug.Log("AHZA_FIELD_FIRE_EXTINGUISHED",this);}
                }else{
                    if(scenery.Water(treeWater.Index))WateredTreeCount++;
                    if(Application.isPlaying)Debug.Log("AHZA_FIELD_TREE_WATERED "+WateredTreeCount,this);
                }
                driver.React();feedback.PlayClick();
            }
            RefreshGardenHint();
            float load=reversing?(gasInput>.1f?0:brakeInput):brakeInput>0?0:gasInput;
            if(load>.12f&&previousGas<=.12f)revEnvelope=LaunchGrowlSeconds;
            previousGas=load;revEnvelope=Mathf.Max(0,revEnvelope-dt);
            // Acoustic automatic transmission: speed permits a shift, but every lower
            // gear owns a full audible RPM sweep even after road speed has saturated.
            int nextGear=gear;
            if(speed<=.035f&&load<.05f)nextGear=0;
            else if(gear==0)nextGear=1;
            else if(gear==5&&effort<.76f)nextGear=4;
            else if(gear==4&&effort<.57f)nextGear=3;
            else if(gear==3&&effort<.37f)nextGear=2;
            else if(gear==2&&effort<.16f)nextGear=1;
            else if(gearAge>=ShiftGrowlSeconds&&load>.05f){
                if(gear==1&&effort>.28f)nextGear=2;
                else if(gear==2&&effort>.48f)nextGear=3;
                else if(gear==3&&effort>.68f)nextGear=4;
                else if(gear==4&&effort>.88f)nextGear=5;
            }
            if(nextGear!=gear){gear=nextGear;gearAge=0;}
            else gearAge=Mathf.Min(gearAge+dt,60f);
            if(gear==0){revEnvelope=0;gearAge=0;}
            shiftTime=gear>0&&gear<5?Mathf.Max(0,ShiftGrowlSeconds-gearAge):0;
            float lower=gear==1?0:gear==2?.18f:gear==3?.38f:gear==4?.58f:.78f;
            float upper=gear==1?.30f:gear==2?.50f:gear==3?.70f:gear==4?.90f:1.12f;
            float roadRpm=Mathf.InverseLerp(lower,upper,effort);
            float cycle=Mathf.Clamp01(gearAge/ShiftGrowlSeconds);
            float sweep=Mathf.Lerp(.12f,1f,Mathf.SmoothStep(0,1,cycle));
            float driveLoad=Mathf.Clamp01(load);
            float rpm=gear>0&&gear<5?Mathf.Lerp(roadRpm,sweep,driveLoad):roadRpm*.48f;
            float launch=gear==1?Mathf.Clamp01(revEnvelope/LaunchGrowlSeconds)*driveLoad:0;
            float cut=gear>1&&gear<5?Mathf.Lerp(.70f,1f,Mathf.Clamp01(gearAge/.13f)):1f;
            float desiredEnginePitch=gear==0?.68f:(.80f+1.02f*rpm+.12f*driveLoad+.14f*launch)*cut;
            float goal=gear==0?.12f:gear==5?.17f+.10f*driveLoad:
                Mathf.Clamp((.16f+driveLoad*(.29f+.28f*sweep)+.17f*launch)*cut,0,.84f);
            enginePitch=Mathf.Lerp(enginePitch,desiredEnginePitch,1-Mathf.Exp(-(desiredEnginePitch>enginePitch?16f:24f)*dt));
            motor.pitch=enginePitch;motor.volume=Mathf.MoveTowards(motor.volume,goal,dt*(goal>motor.volume?8f:5f));
            if(Application.isPlaying&&!motor.isPlaying)motor.Play();
        }
        void PotholeContact(Vector3 point){driveEffects.Splash(point,speed,false);if(speed<.35f)return;DepositContact(point,false);RoadImpactEvents++;if(Application.isPlaying&&impactCooldown<=0){roadImpact.clip=impactClip;roadImpact.pitch=.90f+.18f*Mathf.Clamp01(speed/MaxSpeed);roadImpact.volume=.28f+.34f*Mathf.Clamp01(speed/MaxSpeed);roadImpact.Play();impactCooldown=.075f;}}
        void PlayLandingImpact(float verticalSpeed)
        {
            LandingImpactEvents++;LastLandingStrength=Mathf.Clamp01(verticalSpeed/4.5f);
            // One bounded impact voice; the second axle can strengthen but not machine-gun the same landing.
            if(!Application.isPlaying||impactCooldown>.08f)return;
            roadImpact.clip=landingClip;roadImpact.pitch=Mathf.Lerp(1.06f,.86f,LastLandingStrength);
            roadImpact.volume=Mathf.Lerp(.40f,.92f,LastLandingStrength);roadImpact.Play();impactCooldown=.24f;
        }
        static AudioClip MakeLandingSound()
        {
            const int rate=22050,n=7938;var data=new float[n];uint seed=941u;float low=0,mid=0;
            for(int i=0;i<n;i++){
                float t=i/(float)rate;seed=unchecked(seed*1664525u+1013904223u);
                float noise=((seed>>16)&65535)/32767.5f-1;low+=.08f*(noise-low);mid+=.30f*(noise-mid);
                float attack=Mathf.Min(1,t/.003f),end=Mathf.Clamp01((n-1-i)/(rate*.035f));
                float thump=Mathf.Sin(2*Mathf.PI*(95*t-62*t*t))*Mathf.Exp(-t*13);
                float suspension=Mathf.Sin(2*Mathf.PI*(185*t-100*t*t))*Mathf.Exp(-t*22);
                data[i]=attack*end*(.63f*thump+.19f*suspension+.23f*(mid-low)*Mathf.Exp(-t*27));
            }
            var clip=AudioClip.Create("Axle landing impact",n,1,rate,false);clip.SetData(data,0);return clip;
        }
        static AudioClip MakeRoadSound(bool squeal){const int rate=22050;int n=squeal?rate:3969;var data=new float[n];uint seed=117u;float low=0;for(int i=0;i<n;i++){float t=i/(float)rate;seed=unchecked(seed*1664525+1013904223);float noise=((seed>>16)&65535)/32767.5f-1;low+=.12f*(noise-low);float env=Mathf.Min(1,t/.007f)*Mathf.Exp(-t*25);data[i]=squeal?.28f*(.65f*Mathf.Sin(2*Mathf.PI*660*t+.7f*Mathf.Sin(2*Mathf.PI*12*t))+.25f*Mathf.Sin(2*Mathf.PI*1320*t)+.18f*(noise-low)):.58f*env*(.62f*Mathf.Sin(2*Mathf.PI*(105*t-135*t*t))+.30f*low);}
            if(squeal){int fade=220;for(int i=0;i<fade;i++){float a=i/(float)(fade-1);data[i]=Mathf.Lerp(data[n-fade+i],data[i],a);}data[0]=data[n-1];}else data[n-1]=0;
            var c=AudioClip.Create(squeal?"Tire scrub loop":"Tire pothole thump",n,1,rate,false);c.SetData(data,0);return c;}
        bool BuildAutomaticWash()
        {
            var atlas=NewArt("LookV15/automatic-roller-frames");var patch=NewArt("LookV15/automatic-park-repair");
            var candy=NewArt("LookV14/invitation-yes-candy");var repeat=NewArt("LookV14/invitation-no-candy");
            if(!atlas||!patch||!candy||!repeat||repeat.rect.size!=candy.rect.size||atlas.texture.width!=576||atlas.texture.height!=800||patch.texture.width!=480||patch.texture.height!=650)return false;
            autoStartArt=candy;autoRepeatArt=repeat;
            for(int i=0;i<8;i++){
                autoRollerFrames[i]=Sprite.Create(atlas.texture,new Rect(i%4*144,(1-i/4)*400,144,400),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
                autoRollerFrames[i].name="Original CGI spinning roller "+i;
            }
            for(int i=0;i<2;i++){
                autoRepairFrames[i]=Sprite.Create(patch.texture,new Rect(i*240,0,240,650),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
                autoRepairFrames[i].name="Parked roller wall repair "+i;
            }
            autoRepair=Layer(garage,"Automatic wash background repair",autoRepairFrames[0],-97,new Vector3(-AutoDock,1.03125f,0),2.5f);
            autoRoller=Layer(transform,"Automatic wash travelling roller",autoRollerFrames[0],285,new Vector3(-AutoDock,1,0),2.25f);
            autoRoller.transform.localScale=new Vector3(2.25f/autoRoller.sprite.bounds.size.x,6.50f/autoRoller.sprite.bounds.size.y,1);
            autoStart=Button("Automatic wash START",candy,AutoStartX,-3.46f,2.85f,0,()=>StartAutomaticWash());
            autoContinue=Button("Automatic wash Jalan lagi",candy,AutoStartX,-3.46f,2.85f,0,Next);
            autoGlow=Layer(transform,"Automatic wash illuminated candy rim",candy,308,autoStart.transform.localPosition,3.02f);
            autoStartText=ShopText(transform,"Automatic wash start label",autoStart.transform.localPosition,"START",2.65f,.38f,321);
            autoContinueText=ShopText(transform,"Automatic wash continue label",autoContinue.transform.localPosition,"Jalan lagi",2.65f,.36f,321);
            autoStartText.fontStyle=autoContinueText.fontStyle=FontStyle.Bold;
            SetShopText(autoStartText,"START",2.65f,.38f);SetShopText(autoContinueText,"Jalan lagi",2.65f,.36f);
            autoStartText.color=autoContinueText.color=new Color32(36,82,27,255);
            autoStart.enabled=autoContinue.enabled=autoGlow.enabled=autoRepair.enabled=autoRoller.enabled=false;
            autoStartText.gameObject.SetActive(false);autoContinueText.gameObject.SetActive(false);
            return true;
        }
        void ResetAutomaticWash()
        {
            autoWashPhase=0;autoWashClock=autoWashSample=0;autoFrame=-1;
            if(autoRoller)autoRoller.enabled=false;if(autoRepair)autoRepair.enabled=false;
            if(autoGlow)autoGlow.enabled=false;
        }
        void RefreshAutomaticWashUI()
        {
            if(!autoStart)return;
            bool available=AutoWashAvailable,finished=available&&autoWashPhase==6;
            bool layoutChanged=autoStart.enabled!=available||autoContinue.enabled!=finished;
            autoStart.enabled=available;autoContinue.enabled=finished;autoGlow.enabled=available&&AutoWashRunning;
            if(autoStartText.gameObject.activeSelf!=available)autoStartText.gameObject.SetActive(available);
            if(autoContinueText.gameObject.activeSelf!=finished)autoContinueText.gameObject.SetActive(finished);
            if(Mode==Stage.Wash){
                bool manual=!available||autoWashPhase==0;
                layoutChanged|=soapButton.enabled!=manual||rinseButton.enabled!=manual||washDrive.enabled==finished;
                soapButton.enabled=rinseButton.enabled=manual;washDrive.enabled=!finished;
            }
            var face=finished?autoRepeatArt:autoStartArt;
            if(autoStart.sprite!=face){autoStart.sprite=face;layoutChanged=true;}
            Vector3 rest=new Vector3(finished?AutoRepeatX:AutoStartX,-3.46f,0);
            foreach(var b in controls)if(b.sprite==autoStart&&b.rest!=rest){b.rest=rest;autoStart.transform.localPosition=rest;layoutChanged=true;break;}
            // SpriteRenderer.enabled does not hide child shadow renderers. Commit the entire
            // control presentation on the transition, including pointer-down and phase completion.
            if(layoutChanged)AnimateControls(0);
            autoStartText.color=finished?new Color32(113,58,19,255):new Color32(36,82,27,255);
            string label=finished?"Cuci lagi":autoWashPhase==1||autoWashPhase==2?"SIKAT":autoWashPhase==3||autoWashPhase==4?"BILAS":autoWashPhase==5?"BERSIH!":"START";
            if(autoStartText.text!=label)SetShopText(autoStartText,label,2.65f,.38f);
            autoStartText.transform.localPosition=autoStart.transform.localPosition+Vector3.up*.055f;
            autoContinueText.transform.localPosition=autoContinue.transform.localPosition+Vector3.up*.055f;
            autoGlow.transform.localPosition=autoStart.transform.localPosition;
            autoGlow.color=new Color(.84f,1f,.36f,.56f+.16f*Mathf.Sin(autoWashClock*5f));
            autoStart.color=AutoWashRunning?new Color(1f,1f,.87f,1):Color.white;
        }
        public bool StartAutomaticWash()
        {
            if(!AutoWashAvailable||AutoWashRunning||foam==null)return false;
            pendingControl=null;Release();washEffects.Clear();shine.Clear();bodyPulse=0;fleet.SetSuspension(0,0,0,0);
            var body=fleet.Body.bounds;var rear=fleet.RearWheel.GetComponent<SpriteRenderer>().bounds;var front=fleet.FrontWheel.GetComponent<SpriteRenderer>().bounds;
            autoWashLeft=Mathf.Min(-4.9f,Mathf.Min(body.min.x,Mathf.Min(rear.min.x,front.min.x))-.15f);
            autoWashRight=Mathf.Max(4.9f,Mathf.Max(body.max.x,Mathf.Max(rear.max.x,front.max.x))+.15f);
            autoWashLastX=Mathf.Min(-AutoDock,autoWashLeft);autoWashResidual=0;
            SetAutomaticWashPhase(1);PoseAutomaticRoller(-AutoDock,false);
            if(Application.isPlaying)Debug.Log("AHZA_FIELD_AUTOWASH_START "+coins,this);
            RefreshAutomaticWashUI();return true;
        }
        void SetAutomaticWashPhase(int phase)
        {
            autoWashPhase=phase;autoWashClock=autoWashSample=0;autoFrame=-1;
            if(phase==3)autoWashLastX=Mathf.Max(AutoDock,autoWashRight);
            if(phase==2||phase==4||phase>=5)washEffects.StopStream();
            if(phase>=5){autoRoller.enabled=false;autoRepair.enabled=false;}
            if(Application.isPlaying)Debug.Log("AHZA_FIELD_AUTOWASH_PHASE "+phase,this);
        }
        void PoseAutomaticRoller(float x,bool rinse)
        {
            int side=rinse?1:0,frame=Mathf.FloorToInt(autoWashClock*18f)%8;
            if(autoFrame!=frame){autoRoller.sprite=autoRollerFrames[frame];autoFrame=frame;}
            autoRepair.sprite=autoRepairFrames[side];autoRepair.transform.localPosition=new Vector3(rinse?AutoDock:-AutoDock,1.03125f,0);
            autoRepair.enabled=autoRoller.enabled=true;autoRoller.flipX=rinse;
            autoRoller.transform.localPosition=new Vector3(x,1f,0);
        }
        void ApplyAutomaticBand(float x,bool rinse)
        {
            var state=states[fleet.SelectedIndex];
            bool changed=foam.AutomaticBand(autoWashLastX,x,!rinse,rinse?null:state.dirt);
            changed|=rearFoam.AutomaticBand(autoWashLastX,x,!rinse);
            changed|=frontFoam.AutomaticBand(autoWashLastX,x,!rinse);
            if(rinse){
                state.dirt.AutomaticBand(autoWashLastX,x,false);
                fleet.SetWheelDirt(state.dirt.DirtLoad,state.dirt.SnowFraction);
            }
            autoWashLastX=x;
            if(x>=autoWashLeft-.15f&&x<=autoWashRight+.15f){
                var b=fleet.Body.bounds;
                float y=Mathf.Lerp(b.min.y+.28f,b.max.y-.22f,.52f+.23f*Mathf.Sin(autoWashClock*5f));
                var point=new Vector3(x,y,0);
                washEffects.Stroke(point,rinse,changed,1f,rinse?new Vector3(x,3.15f,0):(Vector3?)null);
            }
        }
        void AdvanceAutomaticWash(float dt)
        {
            if(!AutoWashRunning)return;
            autoWashClock+=dt;autoWashSample+=dt;
            bool rinse=autoWashPhase==3||autoWashPhase==4;
            if(autoWashPhase==1||autoWashPhase==3){
                float dock=rinse?AutoDock:-AutoDock,end=rinse?autoWashLeft:autoWashRight;
                float travel=autoWashPhase==1?Mathf.Max(0,autoWashClock-.22f):autoWashClock;
                float u=Mathf.Clamp01(travel/AutoSweep);
                float x=Mathf.Lerp(dock,end,u);PoseAutomaticRoller(x,rinse);
                if(autoWashSample>=1f/15f||u>=1f){autoWashSample=0;ApplyAutomaticBand(x,rinse);}
                if(u>=1f)SetAutomaticWashPhase(rinse?4:2);
                return;
            }
            if(autoWashPhase==2||autoWashPhase==4){
                float u=Mathf.Clamp01(autoWashClock/AutoReturn);
                PoseAutomaticRoller(Mathf.SmoothStep(rinse?autoWashLeft:autoWashRight,rinse?AutoDock:-AutoDock,u),rinse);
                if(u<1)return;
                if(!rinse){SetAutomaticWashPhase(3);PoseAutomaticRoller(AutoDock,true);return;}
                // Verify coverage independently; a corner case must not trap the player.
                autoWashResidual=DirtPixels+FoamPixels;
                if(autoWashResidual!=0&&Application.isPlaying)Debug.LogWarning("AHZA_FIELD_AUTOWASH_RESIDUAL "+autoWashResidual,this);
                var st=states[fleet.SelectedIndex];
                st.dirt.Clear();foam.Clear();rearFoam.Clear();frontFoam.Clear();
                fleet.SetWheelDirt(0,0);SetAutomaticWashPhase(5);
                CelebrateWash(fleet.Body.bounds.center,true);return;
            }
            if(autoWashPhase==5&&autoWashClock>=2.05f){
                SetAutomaticWashPhase(6);
                if(Application.isPlaying)Debug.Log("AHZA_FIELD_AUTOWASH_DONE "+DirtPixels+" "+FoamPixels+" "+washCompletions+" "+coins+" "+autoWashResidual,this);
            }
        }
        public bool SetWashTool(WashTool tool)
        {
            if(!ready||Mode!=Stage.Wash||AutoWashRunning||(int)tool<0||(int)tool>1)return false;
            Release();washTool=tool;bool rinse=tool==WashTool.Rinse;
            soapButton.color=rinse?new Color(.78f,.84f,.84f,1):Color.white;
            rinseButton.color=rinse?Color.white:new Color(.78f,.84f,.84f,1);
            spongeHeld.sprite=rinse?washNozzle:washSponge;Fit(spongeHeld,rinse?1.65f:1.65f);return true;
        }
        bool RemoveDirt(Vector3 from,Vector3 to,bool rinse)
        {
            if(!Dirty)return false;var s=states[fleet.SelectedIndex];
            if(!(rinse?s.dirt.RinseDirt(from,to,foam):s.dirt.Scrub(from,to)))return false;
            if(s.dirt.Count==0||s.dirt.FinishableDirt||(!rinse&&s.dirt.Count<=Mathf.Max(1,s.seeded/50))){s.dirt.Clear();s.seeded=0;s.snowExposure=0;s.dirtContacts=0;}fleet.SetWheelDirt(s.dirt.DirtLoad,s.dirt.SnowFraction);return true;
        }
        void CelebrateWash(Vector3 point,bool automatic=false)
        {
            var state=states[fleet.SelectedIndex];state.snowExposure=0;state.dirtContacts=0;state.seeded=0;
            washCompletions++;washWorked=false;bodyPulse=.42f;
            feedback.Emit(fleet.Body.bounds.center,new Color32(235,255,250,255),3,false);
            washEffects.Complete(point,automatic);shine.Begin(states[fleet.SelectedIndex].dirt,fleet.Body.transform,automatic);
        }
        // Direct scrub remains an accessible alternative and preserves the existing native contract.
        public bool Scrub(Vector3 from,Vector3 to)
        {
            if(!ready||Mode!=Stage.Wash||AutoWashRunning||!RemoveDirt(from,to,false))return false;
            if(!Dirty&&FoamPixels==0)CelebrateWash(to);
            else feedback.Emit(to,new Color32(180,239,255,255),0);return true;
        }
        public bool WashStroke(Vector3 from,Vector3 to)
        {
            if(!ready||Mode!=Stage.Wash||AutoWashRunning||foam==null)return false;
            bool rinse=washTool==WashTool.Rinse;
            bool dirtChanged=rinse&&RemoveDirt(from,to,true);
            bool foamChanged=rinse?foam.Rinse(from,to):foam.FoamStroke(from,to,states[fleet.SelectedIndex].dirt);
            if(rearFoam!=null)foamChanged|=rinse?rearFoam.Rinse(from,to):rearFoam.FoamStroke(from,to);
            if(frontFoam!=null)foamChanged|=rinse?frontFoam.Rinse(from,to):frontFoam.FoamStroke(from,to);
            if(rinse&&(foamChanged||dirtChanged)){ClearTinyFoam(foam);ClearTinyFoam(rearFoam);ClearTinyFoam(frontFoam);}
            if(dirtChanged||foamChanged)washWorked=true;
            if(!dirtChanged&&!foamChanged&&!foam.Contains(to)&&!(rearFoam?.Contains(to)??false)&&!(frontFoam?.Contains(to)??false))return false;
            washEffects.Stroke(to,rinse,foamChanged,Mathf.Clamp01(Vector3.Distance(from,to)*5f));
            // Continuous water audio owns rinse feedback; no repetitive bubble transients.
            if(rinse&&washWorked&&!Dirty&&FoamPixels==0)CelebrateWash(to);
            return dirtChanged||foamChanged;
        }
        static void ClearTinyFoam(BrightPlayPaint layer){if(layer!=null&&layer.Count<=Mathf.Max(1,layer.Capacity/50))layer.Clear();}
        void DisposeWheelFoam(){rearFoam?.Dispose();frontFoam?.Dispose();rearFoam=frontFoam=null;}
        void StopRoadAudio(){if(roadImpact)roadImpact.Stop();if(skid){skid.Stop();skid.volume=0;}revEnvelope=previousGas=brakeSmokeClock=impactCooldown=shiftTime=gearAge=0;gear=0;}
        void PositionWashTool(Vector3 point)
        {
            spongeHeld.transform.position=point+(washTool==WashTool.Rinse?FleetWashEffects.NozzleOffset:Vector3.up*.25f);
        }
        public Vector3 WashPixel(int x,int y)=>states[fleet.SelectedIndex].dirt.WorldPixel(x,y);
        bool WorldPoint(Vector2 screen,out Vector3 p)
        {
            p=Vector3.zero;if(!view.pixelRect.Contains(screen))return false;
            p=view.ScreenToWorldPoint(new Vector3(screen.x,screen.y,-view.transform.position.z));p.z=0;return true;
        }
        bool ControlContains(Control b,Vector3 point){
            if(b.sprite.bounds.Contains(point))return true;
            return false;
        }
        bool Press(Vector2 screen)
        {
            if(!ready||!WorldPoint(screen,out var p))return false;
            if(invitationKind>=0){if(invitationYes.bounds.Contains(p))return RespondToInvitation(true);if(invitationNo.bounds.Contains(p))return RespondToInvitation(false);if(invitationIllustration.bounds.Contains(p))return true;}
            if(Mode==Stage.Garage&&garageCategory==2){foreach(var c in garageCells)if(c.category==2&&c.hit.enabled&&c.hit.bounds.Contains(p)){SelectSticker(c.index);ActivateControl(c.hit);paletteDrag=true;stickerDrag=-1;return true;}}
            // Tool buttons capture the same gesture immediately. Tap selects; drag continues onto the car.
            if(AutoWashAvailable&&autoStart.enabled&&autoStart.bounds.Contains(p)){if(!AutoWashRunning){ActivateControl(autoStart);StartAutomaticWash();}return true;}
            if(Mode==Stage.Wash&&!AutoWashRunning&&((soapButton.enabled&&soapButton.bounds.Contains(p))||(rinseButton.enabled&&rinseButton.bounds.Contains(p)))){
                pendingControl=null;var tool=rinseButton.bounds.Contains(p)?WashTool.Rinse:WashTool.Sponge;
                SetWashTool(tool);ActivateControl(tool==WashTool.Rinse?rinseButton:soapButton);
                washing=true;lastWash=p;spongeHeld.enabled=true;PositionWashTool(p);return true;
            }
            if(Dressing&&rackAction.enabled&&rackAction.bounds.Contains(p)){
                int id=RackFocusedId;ResetRackPointer();rackPosition=Mathf.Repeat(Mathf.Round(rackPosition),rackCount);LayoutRack();ActivateControl(rackAction);if(id>=0)SelectLook(id);return true;
            }
            if(BeginRack(p))return true;
            foreach(var b in controls)if(b.sprite!=gasPedal&&b.sprite!=brakePedal&&b.sprite.enabled&&ControlContains(b,p)){if(pendingControl==null){ActivateControl(b.sprite);pendingControl=b;pendingControlTime=.065f;}return true;}
            if(Dressing&&wardrobePreview.Hit(p)){
                if(wardrobePreview.React()){CharacterTouchEvents++;feedback.PlayClick();if(Application.isPlaying)Debug.Log("AHZA_FIELD_CHARACTER_TOUCH",this);}return true;
            }
            if((Mode==Stage.Select||Mode==Stage.Garage||Mode==Stage.Ride)&&driver.Hit(p)){
                if(driver.React()){CharacterTouchEvents++;feedback.PlayClick();if(Application.isPlaying)Debug.Log("AHZA_FIELD_DRIVER_TOUCH",this);}return true;
            }
            if(Mode==Stage.Select&&(fleet.Body.bounds.Contains(p)||fleet.RearWheel.GetComponent<SpriteRenderer>().bounds.Contains(p)||fleet.FrontWheel.GetComponent<SpriteRenderer>().bounds.Contains(p))){
                openingTime=0;fleet.transform.localPosition=new Vector3(0,-.88f,0);fleet.SetWheelAngle(0);bodyPulse=.42f;driver.React();honkMotion=.36f;
                if(Application.isPlaying){horn.Stop();horn.PlayOneShot(hornClip,.52f);}
                feedback.Emit(p,new Color32(255,224,125,255),3,false);return true;
            }
            if(Mode==Stage.Ride){
                if(FireInReach&&((fireFlame.bounds.Contains(p)&&!fleet.Body.bounds.Contains(p))||
                    (gardenHintPlate.enabled&&gardenHintPlate.bounds.Contains(p)))){
                    if(speed<=.35f&&!Airborne&&gasInput<=.1f&&treeWater.Begin(-1,scenery.BindingVersion,fireFlame.transform)){
                        feedback.PlayClick();if(Application.isPlaying)Debug.Log("AHZA_FIELD_FIRE_WATER_START",this);
                    }
                    return true;
                }
                if(!fleet.Body.bounds.Contains(p)){
                    int place=NearbyPlace;
                    if(place>=0&&placeSigns[place].enabled&&placeSigns[place].bounds.Contains(p)){RequestPlaceStop(place);return true;}
                    bool useIncoming=routeBlend>=.5f;var trees=useIncoming?incomingScenery:scenery;
                    if(trees.TryHit(p,out int index,out Transform target)){
                        if(!useIncoming&&fleet.SelectedId=="fire"&&speed<=.35f&&!Airborne&&gasInput<=.1f){
                            if(treeWater.Begin(index,trees.BindingVersion,target)){SceneryTouchEvents++;feedback.PlayClick();if(Application.isPlaying)Debug.Log("AHZA_FIELD_TREE_WATER_START",this);}return true;
                        }
                        if(trees.React(index)){SceneryTouchEvents++;feedback.PlayClick();if(Application.isPlaying)Debug.Log("AHZA_FIELD_SCENERY_TOUCH",this);}return true;
                    }
                }
            }
            if(Mode==Stage.Wash){if(AutoWashRunning||autoWashPhase==6)return true;washing=true;lastWash=p;spongeHeld.enabled=true;PositionWashTool(p);WashStroke(p,p);return true;}
            if(Mode==Stage.Garage){
                for(int i=PlacedStickerCount-1;i>=0;i--)if(stickerLayers[i].bounds.Contains(p)&&states[fleet.SelectedIndex].mask!=null&&states[fleet.SelectedIndex].mask.Contains(p)){stickerDrag=i;return true;}
                if(garageCategory==2&&StickerChoice>=2&&PlaceSticker(p)){stickerDrag=PlacedStickerCount-1;return true;}
            }
            return false;
        }
        void Move(Vector2 screen)
        {
            if(!WorldPoint(screen,out var p)){if(washing){washing=false;spongeHeld.enabled=false;washEffects.StopStream();}if(stickerGhost)stickerGhost.enabled=false;return;}
            if(rackPointer){MoveRack(p);return;}
            if(Mode==Stage.Garage){
                if(paletteDrag&&stickerDrag<0){stickerGhost.sprite=decals[StickerChoice-1];FitWardrobeIcon(stickerGhost,.90f,.90f);stickerGhost.transform.position=p;stickerGhost.color=new Color(1,1,1,.85f);stickerGhost.enabled=true;}
                else if(stickerDrag>=0)MoveSticker(stickerDrag,p);
                return;
            }
            if(washing){PositionWashTool(p);WashStroke(lastWash,p);lastWash=p;}
        }
        void Release(){if(rackPointer){ResetRackPointer();if(Dressing&&rackCount>0)rackSnap=true;}washing=false;stickerDrag=-1;paletteDrag=false;if(stickerGhost)stickerGhost.enabled=false;if(spongeHeld)spongeHeld.enabled=false;washEffects?.StopStream();}
        void ReleasePointer(Vector2 screen)
        {
            if(rackPointer){if(WorldPoint(screen,out var rackPoint))MoveRack(rackPoint);EndRack();return;}
            if(AutoWashRunning&&!washing)return;
            if(Mode==Stage.Wash&&washing){if(WorldPoint(screen,out var washPoint))WashStroke(lastWash,washPoint);Release();return;}
            if(Mode==Stage.Garage){
                if(paletteDrag&&stickerDrag<0){if(WorldPoint(screen,out var p))PlaceSticker(p);}
                else if(stickerDrag>=0&&WorldPoint(screen,out var p)&&!StickerSurface(p)&&!paletteDrag)RemoveSticker(stickerDrag);
            }
            Release();
        }
        int HitPedal(Vector2 screen){if(!WorldPoint(screen,out var p))return 0;return gasPedal.bounds.Contains(p)?1:brakePedal.bounds.Contains(p)?2:0;}
        void SuspendInteraction()
        {
            if(!ready)return;ResetRackPointer();if(openingTime>0&&Mode==Stage.Select){fleet.transform.localPosition=new Vector3(0,-.88f,0);fleet.SetSuspension(0,0,0,0);}openingTime=0;ClearInvitationClick();pendingControl=null;reversing=false;reverseHold=0;treeWater?.Cancel();scenery?.ClearReactions();incomingScenery?.ClearReactions();driver?.Reset();wardrobePreview?.Reset();ResetPedals();speed=0;finger=-1;Release();washEffects?.Clear();driveEffects?.Clear();feedback?.Clear();
            if(motor&&motor.isPlaying)motor.Stop();if(horn&&horn.isPlaying)horn.Stop();StopRoadAudio();
            ResetAutomaticWash();RefreshAutomaticWashUI();AnimateControls(0);SaveCustomization();
        }
        void OnApplicationFocus(bool focus){audioUnfocused=!focus;if(!focus)SuspendInteraction();UpdateAudioSuspension();}
        void OnApplicationPause(bool paused){audioPaused=paused;if(paused)SuspendInteraction();UpdateAudioSuspension();}
        void OnDisable(){if(ready)SuspendInteraction();soundscape?.Suspend(true);}
        void OnEnable(){UpdateAudioSuspension();}
        void UpdateAudioSuspension(){soundscape?.Suspend(audioPaused||audioUnfocused||!isActiveAndEnabled);}
        void OnApplicationQuit(){SaveCustomization();}
        void Update()
        {
            if(!ready)return;
            // Letterbox rather than crop controls on phones/tablets of different aspect.
            float a=Screen.width/(float)Mathf.Max(1,Screen.height),target=16f/9f;
            view.rect=a>target?new Rect((1-target/a)*.5f,0,target/a,1):new Rect(0,(1-a/target)*.5f,1,a/target);
#if ENABLE_LEGACY_INPUT_MANAGER
            if(Mode==Stage.Ride){
                if(Input.touchCount>0){
                    hadTouch=true;bool gasSeen=false,brakeSeen=false;
                    for(int i=0;i<Input.touchCount&&Mode==Stage.Ride;i++){
                        var t=Input.GetTouch(i);
                        bool ended=t.phase==TouchPhase.Ended||t.phase==TouchPhase.Canceled;
                        if(ended){if(t.fingerId==gasFinger)gasFinger=-1;if(t.fingerId==brakeFinger)brakeFinger=-1;continue;}
                        if(t.phase==TouchPhase.Began){
                            int pedal=HitPedal(t.position);
                            if(pedal==1&&gasFinger<0)gasFinger=t.fingerId;
                            else if(pedal==2&&brakeFinger<0)brakeFinger=t.fingerId;
                            else if(pedal==0)Press(t.position);
                        }
                        if(t.fingerId==gasFinger)gasSeen=true;if(t.fingerId==brakeFinger)brakeSeen=true;
                    }
                    if(!gasSeen)gasFinger=-1;if(!brakeSeen)brakeFinger=-1;
                    if(Mode==Stage.Ride)SetPedals(gasFinger>=0?1:0,brakeFinger>=0?1:0);
                }else if(hadTouch){gasFinger=brakeFinger=-1;mousePedal=0;SetPedals(0,0);if(!Input.GetMouseButton(0))hadTouch=false;}
                else{
                    if(Input.GetMouseButtonDown(0)){mousePedal=HitPedal(Input.mousePosition);if(mousePedal==0)Press(Input.mousePosition);}
                    if(!Input.GetMouseButton(0))mousePedal=0;
                    if(Mode==Stage.Ride)SetPedals(mousePedal==1||Input.GetKey(KeyCode.RightArrow)?1:0,mousePedal==2||Input.GetKey(KeyCode.LeftArrow)?1:0);
                    if(Input.GetKeyDown(KeyCode.Space))Honk();
                }
            }else if(Input.touchCount>0){hadTouch=true;
                for(int i=0;i<Input.touchCount&&Mode!=Stage.Ride;i++){var t=Input.GetTouch(i);if(finger<0&&t.phase==TouchPhase.Began){finger=t.fingerId;Press(t.position);}
                    if(t.fingerId!=finger)continue;if(t.phase==TouchPhase.Moved||t.phase==TouchPhase.Stationary)Move(t.position);
                    if(t.phase==TouchPhase.Ended||t.phase==TouchPhase.Canceled){if(t.phase==TouchPhase.Ended)ReleasePointer(t.position);else Release();finger=-1;}}
            }else if(hadTouch){finger=-1;Release();if(!Input.GetMouseButton(0))hadTouch=false;}
            else {if(Input.GetMouseButtonDown(0))Press(Input.mousePosition);else if(Input.GetMouseButton(0))Move(Input.mousePosition);if(Input.GetMouseButtonUp(0))ReleasePointer(Input.mousePosition);}
#endif
            Advance(Time.deltaTime);
            // Read-only, bounded telemetry for actual FIELD touch qualification. Never drives game state.
            if(Application.isPlaying&&Mode==Stage.Ride&&ActiveRegion==3&&Time.unscaledTime>=nextCanyonFieldSample){
                bool motion=CanyonFalling||CanyonClimbing||regionDistance>=FleetCanyonCourse.RampStart-4&&regionDistance<=FleetCanyonCourse.Landing+5;
                nextCanyonFieldSample=Time.unscaledTime+(motion?.10f:.35f);
                Debug.Log("AHZA_FIELD_CANYON_STATE "+(++canyonFieldSample)+" "+Mathf.RoundToInt(regionDistance*1000)+" "+Mathf.RoundToInt(SignedSpeed*1000)+" "+coins+" "+CanyonRetries+" "+CanyonClears,this);
                if(motion){
                    float radius=fleet.WheelRadius*RideScale;
                    int Error(Transform wheel,bool airborne){
                        float x=regionDistance+wheel.position.x-fleet.transform.position.x;
                        if(airborne||x<=FleetCanyonCourse.RampStart+.15f||x>=FleetCanyonCourse.Lip-.20f)return -1;
                        float bottom=wheel.position.y-fleet.transform.position.y-radius;
                        return Mathf.RoundToInt(1000f*Mathf.Abs(bottom-FleetCanyonCourse.WheelHeight(x,radius)));
                    }
                    Debug.Log("AHZA_FIELD_CANYON_MOTION "+canyonFieldSample+" "+Mathf.RoundToInt(regionDistance*1000)+" "+(CanyonFalling?1:CanyonClimbing?2:0)+" "+Mathf.RoundToInt(pitch*1000)+" "+Mathf.RoundToInt(bodyTravel*1000)+" "+Mathf.RoundToInt(canyonFallTime*1000)+" "+Error(fleet.RearWheel,rearAirborne)+" "+Error(fleet.FrontWheel,frontAirborne)+" "+(rearAirborne?1:0)+" "+(frontAirborne?1:0),this);
                }
            }
        }
        void OnDestroy()
        {
            soundscape?.Dispose();SaveCustomization();BrightPlayPaint.Release(garageTile);BrightPlayPaint.Release(garageTileTexture);BrightPlayPaint.Release(garagePanel);BrightPlayPaint.Release(garagePanelTexture);BrightPlayPaint.Release(garageColor);BrightPlayPaint.Release(garageColorTexture);foreach(var art in garageTabArt){BrightPlayPaint.Release(art.texture);BrightPlayPaint.Release(art);}shine?.Dispose();driveEffects?.Dispose();wardrobeArt?.Dispose();driver?.Dispose();lookArt?.Dispose();foreach(var sprite in serviceArt)BrightPlayPaint.Release(sprite);foreach(var sprite in invitationIcons)BrightPlayPaint.Release(sprite);BrightPlayPaint.Release(boutiqueMaterial);BrightPlayPaint.Release(pedalMaterial);BrightPlayPaint.Release(farDepthMaterial);BrightPlayPaint.Release(middleDepthMaterial);BrightPlayPaint.Release(premiumNightMaterial);BrightPlayPaint.Release(weatherDot);BrightPlayPaint.Release(weatherTexture);foreach(var lip in potholeLipArt)BrightPlayPaint.Release(lip);BrightPlayPaint.Release(fireArt);BrightPlayPaint.Release(fireTexture);BrightPlayPaint.Release(beaconArt);BrightPlayPaint.Release(beaconTexture);BrightPlayPaint.Release(terrainMaterial);foreach(var art in candyActions)BrightPlayPaint.Release(art);canyonArt?.Dispose();
            if(states!=null)foreach(var s in states){s.dirt?.Dispose();s.mask?.Dispose();}
            foreach(var sprite in autoRollerFrames)BrightPlayPaint.Release(sprite);foreach(var sprite in autoRepairFrames)BrightPlayPaint.Release(sprite);
            foam?.Dispose();DisposeWheelFoam();washEffects?.Dispose();BrightPlayPaint.Release(impactClip);BrightPlayPaint.Release(landingClip);BrightPlayPaint.Release(skidClip);feedback?.Dispose();BrightPlayPaint.Release(motorClip);BrightPlayPaint.Release(hornClip);
        }
    }
}
