using System.Collections.Generic;
using UnityEngine;
namespace AhzaKids
{
    internal sealed class FleetWardrobeArt : System.IDisposable
    {
        public const int Slots=8,Variants=3;
        readonly Sprite[,] sprites=new Sprite[6,4],standing=new Sprite[3,3],icons=new Sprite[Slots,3];
        readonly Sprite[] labels=new Sprite[Slots];
        readonly List<Sprite> owned=new List<Sprite>(70);
        public Sprite StandingBody{get;private set;}
        const string CgiRoot="AhzaWorldV2/CharacterV6/";
        static readonly string[] PartKeys={"driver-torso","driver-head-happy","driver-head-blink","driver-paw"};
        Sprite[] cgiParts;
        Texture2D cgiWardrobeTexture,cgiStandingTexture;
        public bool CgiActive=>cgiParts!=null;
        public Sprite DriverPart(string key)
        {
            int i=System.Array.IndexOf(PartKeys,key);
            return cgiParts!=null&&i>=0?cgiParts[i]:Resources.Load<Sprite>("AhzaWorldV2/"+key);
        }
        static bool Registered(Sprite s,int w,int h,int ppu)=>s&&s.rect.size==new Vector2(w,h)&&s.pivot==new Vector2(w*.5f,h*.5f)&&Mathf.Approximately(s.pixelsPerUnit,ppu);
        bool TryCgi(out Sprite atlas,out Sprite full)
        {
            atlas=Resources.Load<Sprite>(CgiRoot+"driver-wardrobe-atlas");
            full=Resources.Load<Sprite>(CgiRoot+"standing-wardrobe-atlas");
            if(!Registered(atlas,1440,880,200)||!Registered(full,1920,1920,200))return false;
            var candidate=new Sprite[PartKeys.Length];
            for(int i=0;i<candidate.Length;i++){
                candidate[i]=Resources.Load<Sprite>(CgiRoot+PartKeys[i]);
                if(!Registered(candidate[i],240,220,200))return false;
            }
            cgiParts=candidate;cgiWardrobeTexture=atlas.texture;cgiStandingTexture=full.texture;return true;
        }
        Sprite Make(Texture2D t,Rect r,string name){
            int scale=t==cgiWardrobeTexture||t==cgiStandingTexture?2:1;
            if(scale==2)r=new Rect(r.x*scale,r.y*scale,r.width*scale,r.height*scale);
            var sp=Sprite.Create(t,r,new Vector2(.5f,.5f),100*scale,0,SpriteMeshType.FullRect);sp.name=name;owned.Add(sp);return sp;
        }
        public static FleetWardrobeArt Load()
        {
            var result=new FleetWardrobeArt();
            if(!result.TryCgi(out var atlas,out var full)){
                atlas=Resources.Load<Sprite>("AhzaWorldV2/driver-wardrobe-atlas");
                full=Resources.Load<Sprite>("AhzaWorldV2/standing-wardrobe-atlas");
                if(!atlas||atlas.texture.width!=720||atlas.texture.height!=440||!full||full.texture.width!=960||full.texture.height!=960)return null;
            }
            for(int row=0;row<4;row++)for(int slot=0;slot<6;slot++){
                int x=slot*120,y=(3-row)*110;
                var sprite=result.Make(atlas.texture,new Rect(x,y,120,110),"wardrobe-"+slot+"-"+(row+1));
                result.sprites[slot,row]=sprite;
                if(row==3)result.labels[slot]=result.Make(atlas.texture,new Rect(x,y,120,35),"wardrobe-label-"+slot);
                else if(slot!=0){
                    Rect crop=slot==1?new Rect(15,60,90,50):slot==2?new Rect(24,43,65,36):slot==3?new Rect(25,28,62,30):slot==4?new Rect(13,30,94,80):new Rect(25,12,65,32);
                    crop.x+=x;crop.y+=y;result.icons[slot,row]=result.Make(atlas.texture,crop,"wardrobe-icon-"+slot+"-"+row);
                }
            }
            result.StandingBody=result.Make(full.texture,new Rect(0,640,240,320),"standing-body");
            result.labels[6]=result.Make(full.texture,new Rect(0,440,240,60),"wardrobe-label-6");
            result.labels[7]=result.Make(full.texture,new Rect(0,120,240,60),"wardrobe-label-7");
            for(int row=0;row<3;row++)for(int col=0;col<3;col++){
                int x=(col+1)*240,y=(2-row)*320,slot=col==0?0:col+5;
                result.standing[col,row]=result.Make(full.texture,new Rect(x,y,240,320),"standing-clothing-"+slot+"-"+(row+1));
                Rect crop=col==0?new Rect(28,80,184,104):col==1?new Rect(69,25,102,78):new Rect(60,8,120,43);
                crop.x+=x;crop.y+=y;result.icons[slot,row]=result.Make(full.texture,crop,"wardrobe-icon-"+slot+"-"+row);
            }
            var labelAtlas=Resources.Load<Sprite>("AhzaWorldV2/joy-wardrobe-labels");if(!labelAtlas||labelAtlas.texture.width!=960||labelAtlas.texture.height!=120){result.Dispose();return null;}
            for(int i=0;i<Slots;i++)result.labels[i]=result.Make(labelAtlas.texture,new Rect((i%4)*240,(1-i/4)*60,240,60),"joy-wardrobe-label-"+i);
            return result;
        }
        public Sprite Get(int slot,int choice)=>slot>=0&&slot<6&&choice>=1&&choice<=Variants?sprites[slot,choice-1]:null;
        public Sprite Clothing(int slot,int choice){int col=slot==0?0:slot==6?1:slot==7?2:-1;return col>=0&&choice>=1&&choice<=Variants?standing[col,choice-1]:null;}
        public Sprite Icon(int slot,int choice)=>slot>=0&&slot<Slots&&choice>=1&&choice<=Variants?icons[slot,choice-1]:null;
        public Sprite Label(int slot)=>labels[slot];
        public void Dispose(){foreach(var sprite in owned)BrightPlayPaint.Release(sprite);owned.Clear();}
    }
}
