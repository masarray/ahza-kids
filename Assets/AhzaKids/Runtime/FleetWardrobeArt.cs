using UnityEngine;

namespace AhzaKids
{
    // All wardrobe parts share the original 120 x 110 centred registration.
    // Create 24 sprites once from one transparent texture; both rigs share them.
    internal sealed class FleetWardrobeArt : System.IDisposable
    {
        public const int Slots=6,Variants=3;
        readonly Sprite[,] sprites=new Sprite[Slots,4];
        public static FleetWardrobeArt Load()
        {
            var atlas=Resources.Load<Sprite>("AhzaWorldV2/driver-wardrobe-atlas");
            if(!atlas||atlas.texture.width!=720||atlas.texture.height!=440)return null;
            var result=new FleetWardrobeArt();
            for(int row=0;row<4;row++)for(int slot=0;slot<Slots;slot++){
                var sprite=Sprite.Create(atlas.texture,new Rect(slot*120,(3-row)*110,120,110),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
                sprite.name="wardrobe-"+slot+"-"+(row+1);result.sprites[slot,row]=sprite;
            }
            return result;
        }
        public Sprite Get(int slot,int choice)=>slot>=0&&slot<Slots&&choice>=1&&choice<=Variants?sprites[slot,choice-1]:null;
        public Sprite Label(int slot)=>sprites[slot,3];
        public void Dispose(){foreach(var sprite in sprites)BrightPlayPaint.Release(sprite);}
    }
}
