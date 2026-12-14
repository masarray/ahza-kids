using System;
using UnityEditor;
using UnityEngine;

namespace AhzaKids.Editor
{
    // Preserve exact Figma source. Remove only border-connected uniform key/background
    // in the editor when the generated source has opaque corners; never process pixels per frame.
    public sealed class RoadsideServicesImporter : AssetPostprocessor
    {
        bool Target=>assetPath.EndsWith("/LookV9/roadside-services.png",StringComparison.Ordinal);
        public override uint GetVersion()=>1;
        void OnPreprocessTexture(){
            if(!Target)return;var i=(TextureImporter)assetImporter;
            i.isReadable=true;i.alphaSource=TextureImporterAlphaSource.FromInput;i.alphaIsTransparency=true;i.mipmapEnabled=false;i.npotScale=TextureImporterNPOTScale.None;
        }
        static int Diff(Color32 a,Color32 b)=>Math.Max(Math.Abs(a.r-b.r),Math.Max(Math.Abs(a.g-b.g),Math.Abs(a.b-b.b)));
        void OnPostprocessTexture(Texture2D texture){
            if(!Target)return;
            int w=texture.width,h=texture.height;if(w!=1536||h!=1024)throw new InvalidOperationException("Roadside atlas must remain 1536x1024");
            var pixels=texture.GetPixels32();var bg=pixels[0];
            if(bg.a>12){
                var seen=new bool[pixels.Length];var queue=new int[pixels.Length];int read=0,write=0;
                void Push(int x,int y){
                    if(x<0||x>=w||y<0||y>=h)return;int p=y*w+x;
                    if(seen[p]||Diff(pixels[p],bg)>18)return;
                    seen[p]=true;queue[write++]=p;
                }
                for(int x=0;x<w;x++){Push(x,0);Push(x,h-1);}
                for(int y=0;y<h;y++){Push(0,y);Push(w-1,y);}
                // Empty drive-through opening (source-coordinate registration), only if background-colored.
                Push(262,415);
                while(read<write){int p=queue[read++],x=p%w,y=p/w;Push(x-1,y);Push(x+1,y);Push(x,y-1);Push(x,y+1);}
                for(int i=0;i<seen.Length;i++)if(seen[i])pixels[i]=new Color32(0,0,0,0);
                texture.SetPixels32(pixels);texture.Apply(false,false);
            }
            ((TextureImporter)assetImporter).isReadable=false;
        }
    }
}
