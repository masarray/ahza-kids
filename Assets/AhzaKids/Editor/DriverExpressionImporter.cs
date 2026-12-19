using System;
using UnityEditor;
using UnityEngine;

namespace AhzaKids.Editor
{
    // Authoring-only matte extraction, coherent 4-frame registration and transparent cell margins.
    // Exact master PNGs stay untouched. Imported GPU textures need no runtime pixel processing.
    public sealed class DriverExpressionImporter : AssetPostprocessor
    {
        const int N=320,W=1280;
        bool Winter=>assetPath.EndsWith("/TerrainV13/winter-kitten-driver.png",StringComparison.Ordinal)||assetPath.EndsWith("/TerrainV13/winter-musang-driver.png",StringComparison.Ordinal);
        int Rows=>Winter?1:3;
        int H=>N*Rows;
        bool Target=>Winter||assetPath.EndsWith("/LookV9/driver-kitten-v11.png",StringComparison.Ordinal)||assetPath.EndsWith("/LookV9/driver-musang-v11.png",StringComparison.Ordinal);
        public override uint GetVersion()=>3;
        void OnPreprocessTexture()
        {
            if(!Target)return;
            var i=(TextureImporter)assetImporter;
            i.isReadable=true;i.alphaSource=TextureImporterAlphaSource.FromInput;i.alphaIsTransparency=true;
            i.mipmapEnabled=false;i.npotScale=TextureImporterNPOTScale.None;
            // The Figma masters have an opaque background; alpha is GENERATED below.
            // Automatic RGB-only import silently discards that new alpha on some targets.
            // Explicit RGBA storage precedes the matte operation on every FIELD platform.
            i.textureCompression=TextureImporterCompression.Uncompressed;
            var defaults=i.GetDefaultPlatformTextureSettings();
            defaults.format=TextureImporterFormat.RGBA32;defaults.textureCompression=TextureImporterCompression.Uncompressed;
            i.SetPlatformTextureSettings(defaults);
            foreach(string platform in new[]{"Standalone","Android","iPhone"}){
                var settings=i.GetPlatformTextureSettings(platform);
                settings.name=platform;settings.overridden=true;settings.format=TextureImporterFormat.RGBA32;
                settings.textureCompression=TextureImporterCompression.Uncompressed;settings.maxTextureSize=2048;
                i.SetPlatformTextureSettings(settings);
            }
        }
        sealed class Cell
        {
            public int x,y,minX=N,minY=N,maxX=-1,maxY=-1,count;
            public byte[] alpha=new byte[N*N];public Color32 bg;public bool transparent;
        }
        static int Difference(Color32 a,Color32 b)=>Math.Max(Math.Abs(a.r-b.r),Math.Max(Math.Abs(a.g-b.g),Math.Abs(a.b-b.b)));
        static Color32 Pixel(Color32[] src,Cell c,int x,int y)=>src[(c.y+y)*W+c.x+x];
        static Cell Extract(Color32[] src,int col,int row,int rows)
        {
            var c=new Cell{x=col*N,y=(rows-1-row)*N};
            c.bg=Pixel(src,c,2,N-3);c.transparent=c.bg.a<12;
            var seen=new bool[N*N];var q=new int[N*N];int first=0,last=0;
            void Push(int x,int y)
            {
                if(x<0||x>=N||y<0||y>=N)return;int p=y*N+x;if(seen[p])return;
                var px=Pixel(src,c,x,y);
                if(c.transparent?px.a>=12:Difference(px,c.bg)>17)return;
                seen[p]=true;q[last++]=p;
            }
            for(int i=0;i<N;i++){Push(i,0);Push(i,N-1);Push(0,i);Push(N-1,i);}
            while(first<last){int p=q[first++],x=p%N,y=p/N;Push(x-1,y);Push(x+1,y);Push(x,y-1);Push(x,y+1);}
            for(int y=0;y<N;y++)for(int x=0;x<N;x++){
                int p=y*N+x;if(seen[p])continue;var px=Pixel(src,c,x,y);
                int alpha=c.transparent?px.a:255;
                if(!c.transparent&&((x>0&&seen[p-1])||(x<N-1&&seen[p+1])||(y>0&&seen[p-N])||(y<N-1&&seen[p+N])))
                    alpha=Mathf.Clamp(Mathf.RoundToInt(255*Mathf.Clamp01((Difference(px,c.bg)-9)/34f)),0,255);
                c.alpha[p]=(byte)alpha;
                if(alpha>24){c.minX=Math.Min(c.minX,x);c.minY=Math.Min(c.minY,y);c.maxX=Math.Max(c.maxX,x);c.maxY=Math.Max(c.maxY,y);c.count++;}
            }
            if(c.count<12000||c.count>90000||c.minX<1||c.minY<1||c.maxX>N-2||c.maxY>N-2)
                throw new InvalidOperationException("Driver expression matte invalid: "+col+"/"+row+" bounds "+c.minX+","+c.minY+".."+c.maxX+","+c.maxY+" count "+c.count);
            return c;
        }
        static float Recover(byte value,byte bg,float a,bool transparent)=>transparent||a>=.99f?value:Mathf.Clamp((value-(1-a)*bg)/Mathf.Max(.08f,a),0,255);
        static byte Byte(float v)=>(byte)Mathf.Clamp(Mathf.RoundToInt(v),0,255);
        void OnPostprocessTexture(Texture2D texture)
        {
            if(!Target)return;
            if(texture.width!=W||texture.height!=H)throw new InvalidOperationException("Unexpected expression master dimensions: "+assetPath);
            var src=texture.GetPixels32();var dst=new Color32[src.Length];
            for(int row=0;row<Rows;row++){
                var cells=new Cell[4];int height=0;
                for(int col=0;col<4;col++){cells[col]=Extract(src,col,row,Rows);height=Math.Max(height,cells[col].maxY-cells[col].minY+1);}
                float scale=255f/height;
                for(int col=0;col<4;col++){
                    var c=cells[col];
                    for(int y=0;y<N;y++)for(int x=0;x<N;x++){
                        float sx=(x-159.5f)/scale+159.5f,sy=(y-15f)/scale+c.minY;
                        if(sx<0||sy<0||sx>=N-1||sy>=N-1)continue;
                        int x0=(int)sx,y0=(int)sy;float u=sx-x0,v=sy-y0,A=0,R=0,G=0,B=0;
                        for(int j=0;j<2;j++)for(int i=0;i<2;i++){
                            int xx=x0+i,yy=y0+j;float alpha=c.alpha[yy*N+xx]/255f;if(alpha<=0)continue;
                            float weight=(i==0?1-u:u)*(j==0?1-v:v)*alpha;
                            var px=Pixel(src,c,xx,yy);A+=weight;
                            R+=weight*Recover(px.r,c.bg.r,alpha,c.transparent);
                            G+=weight*Recover(px.g,c.bg.g,alpha,c.transparent);
                            B+=weight*Recover(px.b,c.bg.b,alpha,c.transparent);
                        }
                        if(A>.006f)dst[(c.y+y)*W+c.x+x]=new Color32(Byte(R/A),Byte(G/A),Byte(B/A),Byte(A*255));
                    }
                }
            }
            if(texture.format!=TextureFormat.RGBA32)
                throw new InvalidOperationException("Driver matte requires real RGBA32 storage: "+texture.format);
            texture.SetPixels32(dst);texture.Apply(false,false);
            var admitted=texture.GetPixels32();
            for(int row=0;row<Rows;row++)for(int col=0;col<4;col++){
                int x=col*N,y=row*N;
                if(admitted[y*W+x].a!=0||admitted[(y+N-1)*W+x+N-1].a!=0)
                    throw new InvalidOperationException("Imported driver matte lost transparent cell corners: "+col+"/"+row);
            }
            // Importer owns the source texture; final compression and readability policy are applied by Unity.
            ((TextureImporter)assetImporter).isReadable=false;
        }
    }
}
