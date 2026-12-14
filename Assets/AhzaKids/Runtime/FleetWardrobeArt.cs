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
        Sprite kittenStandingBody,foxStandingBody;
        readonly Sprite[,,] anatomical=new Sprite[2,2,4];
        readonly Sprite[,,] anatomicalIcons=new Sprite[2,2,3];
        public bool AnatomicalActive{get;private set;}
        readonly Sprite[,] detail=new Sprite[2,20];
        readonly Sprite[,,] detailIcons=new Sprite[2,6,3],fittedShoes=new Sprite[2,4,3];
        readonly Sprite[,] shoeIcons=new Sprite[2,3];
        static readonly int[] DetailSlots={17,5,8,11,2,14};
        public bool DetailActive{get;private set;}
        Sprite DetailCell(Texture2D t,Rect rect,int ppu,string name){
            var s=Sprite.Create(t,rect,new Vector2(.5f,.5f),ppu,0,SpriteMeshType.FullRect);s.name=name;owned.Add(s);return s;
        }
        void LoadDetail(){
            if(!AnatomicalActive)return;
            const string root="AhzaWorldV2/WardrobeV8/";
            var driver=new[]{Resources.Load<Sprite>(root+"kitten-driver"),Resources.Load<Sprite>(root+"musang-driver")};
            var shoes=new[]{Resources.Load<Sprite>(root+"kitten-shoes"),Resources.Load<Sprite>(root+"musang-shoes")};
            for(int c=0;c<2;c++)if(!Registered(driver[c],1800,1320,300)||!Registered(shoes[c],1920,1920,200))return;
            for(int c=0;c<2;c++){
                var t=driver[c].texture;
                for(int i=0;i<20;i++){
                    int x=i%5*360,y=(3-i/5)*330;
                    detail[c,i]=DetailCell(t,new Rect(x,y,360,330),300,"fitted-driver-"+c+"-"+i);
                }
                for(int slot=1;slot<6;slot++)for(int v=0;v<3;v++){
                    int i=DetailSlots[slot]+v,x=i%5*360,y=(3-i/5)*330;
                    Rect crop=slot==1?new Rect(45,210,240,116):slot==2?new Rect(57,153,210,78):slot==3?new Rect(84,117,171,57):slot==4?new Rect(36,90,252,237):new Rect(108,51,126,72);
                    crop.x+=x;crop.y+=y;detailIcons[c,slot,v]=DetailCell(t,crop,300,"fitted-icon-"+c+"-"+slot+"-"+v);
                }
                t=shoes[c].texture;
                for(int v=0;v<3;v++)for(int lower=0;lower<4;lower++){
                    int x=lower*480,y=(2-v)*640;
                    fittedShoes[c,lower,v]=DetailCell(t,new Rect(x,y,480,640),200,"fitted-shoes-"+c+"-"+lower+"-"+(v+1));
                    if(lower==0)shoeIcons[c,v]=DetailCell(t,new Rect(x+100,y+14,284,100),200,"fitted-shoe-icon-"+c+"-"+v);
                }
            }
            DetailActive=true;
        }
        void LoadAnatomical(){
            if(CharacterCount!=2)return;
            var kitten=Resources.Load<Sprite>("AhzaWorldV2/WardrobeV8/kitten-standing");
            var musang=Resources.Load<Sprite>("AhzaWorldV2/WardrobeV8/musang-standing");
            if(!Registered(kitten,1920,1280,200)||!Registered(musang,1920,1280,200))return;
            for(int c=0;c<2;c++)for(int row=0;row<2;row++)for(int choice=0;choice<=Variants;choice++){
                var texture=(c==0?kitten:musang).texture;
                int x=choice*480,y=(1-row)*640;
                Sprite Cell(Rect rect,string name){var s=Sprite.Create(texture,rect,new Vector2(.5f,.5f),200,0,SpriteMeshType.FullRect);s.name=name;owned.Add(s);return s;}
                anatomical[c,row,choice]=Cell(new Rect(x,y,480,640),"anatomical-"+c+"-"+row+"-"+choice);
                if(choice>0)anatomicalIcons[c,row,choice-1]=Cell(new Rect(x+6,y+(row==0?168:22),468,row==0?232:210),"anatomical-icon-"+c+"-"+row+"-"+choice);
            }
            AnatomicalActive=true;
        }
        public Sprite StandingBody=>Character==1&&foxStandingBody?foxStandingBody:kittenStandingBody;
        public int Character{get;private set;}
        public int CharacterCount=>foxParts!=null?2:1;
        Sprite[] foxParts;readonly Sprite[,] foxSprites=new Sprite[6,3],foxIcons=new Sprite[6,3];
        public void SelectCharacter(int index){Character=index>=0&&index<CharacterCount?index:0;}
        public Sprite Portrait(int index)=>DetailActive?detail[Mathf.Clamp(index,0,1),0]:index==1&&foxParts!=null?foxParts[1]:cgiParts!=null?cgiParts[1]:Resources.Load<Sprite>("AhzaWorldV2/driver-head-happy");
        const string CgiRoot="AhzaWorldV2/CharacterV6/";
        static readonly string[] PartKeys={"driver-torso","driver-head-happy","driver-head-blink","driver-paw"};
        Sprite[] cgiParts;
        Texture2D cgiWardrobeTexture,cgiStandingTexture;
        public bool CgiActive=>cgiParts!=null;
        public Sprite DriverPart(string key)
        {
            int i=System.Array.IndexOf(PartKeys,key);
            if(DetailActive&&(i==1||i==2))return detail[Character,i-1];
            if(Character==1&&foxParts!=null&&i>=0)return foxParts[i];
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
        void LoadFox()
        {
            if(!CgiActive)return;
            const string root="AhzaWorldV2/FoxV7/";
            var parts=Resources.Load<Sprite>(root+"fox-parts");
            var atlas=Resources.Load<Sprite>(root+"fox-wardrobe");
            var full=Resources.Load<Sprite>(root+"standing-wardrobe");
            if(!Registered(parts,600,110,100)||!Registered(atlas,720,440,100)||!Registered(full,960,960,100))return;
            var candidate=new Sprite[4];int[] cells={0,1,2,4};
            for(int i=0;i<candidate.Length;i++)candidate[i]=Make(parts.texture,new Rect(cells[i]*120,0,120,110),"fox-"+PartKeys[i]);
            for(int row=0;row<3;row++)for(int slot=0;slot<6;slot++){
                int x=slot*120,y=(3-row)*110;
                foxSprites[slot,row]=Make(atlas.texture,new Rect(x,y,120,110),"fox-wardrobe-"+slot+"-"+row);
                if(slot==0)continue;
                Rect crop=slot==1?new Rect(15,60,90,50):slot==2?new Rect(20,43,70,36):slot==3?new Rect(25,28,62,30):slot==4?new Rect(13,30,94,80):new Rect(25,12,65,32);
                crop.x+=x;crop.y+=y;foxIcons[slot,row]=Make(atlas.texture,crop,"fox-icon-"+slot+"-"+row);
            }
            foxStandingBody=Make(full.texture,new Rect(0,640,240,320),"fox-standing-body");
            foxParts=candidate;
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
            result.kittenStandingBody=result.Make(full.texture,new Rect(0,640,240,320),"standing-body");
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
            result.LoadFox();result.LoadAnatomical();result.LoadDetail();return result;
        }
        public Sprite Get(int slot,int choice){
            if(slot<0||slot>=6||choice<1||choice>Variants)return null;
            if(DetailActive)return detail[Character,DetailSlots[slot]+choice-1];
            return Character==1&&foxParts!=null?foxSprites[slot,choice-1]:sprites[slot,choice-1];
        }
        public Sprite Shoes(int lower,int choice){
            if(choice<1||choice>Variants)return null;
            return DetailActive?fittedShoes[Character,Mathf.Clamp(lower,0,3),choice-1]:Clothing(7,choice);
        }
        public Sprite Clothing(int slot,int choice){
            if(AnatomicalActive&&(slot==0||slot==6)&&choice>=0&&choice<=Variants)return anatomical[Character,slot==0?0:1,choice];
            int col=slot==0?0:slot==6?1:slot==7?2:-1;return col>=0&&choice>=1&&choice<=Variants?standing[col,choice-1]:null;
        }
        public Sprite Icon(int slot,int choice){
            if(slot<0||slot>=Slots||choice<1||choice>Variants)return null;
            if(AnatomicalActive&&(slot==0||slot==6))return anatomicalIcons[Character,slot==0?0:1,choice-1];
            if(DetailActive){if(slot==7)return shoeIcons[Character,choice-1];if(slot>0&&slot<6)return detailIcons[Character,slot,choice-1];}
            return Character==1&&foxParts!=null&&slot>0&&slot<6?foxIcons[slot,choice-1]:icons[slot,choice-1];
        }
        public Sprite Label(int slot)=>labels[slot];
        public void Dispose(){foreach(var sprite in owned)BrightPlayPaint.Release(sprite);owned.Clear();}
    }
}
