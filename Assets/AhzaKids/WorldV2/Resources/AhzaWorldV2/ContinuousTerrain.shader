Shader "AhzaKids/ContinuousTerrain" {
 Properties {
  [PerRendererData] _MainTex ("Sprite carrier", 2D) = "white" {}
  _TerrainAtlas ("CGI material atlas", 2D) = "white" {}
  _Color ("Tint", Color) = (1,1,1,1)
  [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
  [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
  [PerRendererData] _Region ("Biome", Float) = 0
  [PerRendererData] _RouteOrigin ("Route origin", Float) = 0
  [PerRendererData] _GroundY ("Ground baseline", Float) = -2.85
  _Course ("Ramp start, lip, landing, rise", Vector) = (98.4,101.6,107.1,.82)
 }
 SubShader {
  Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" }
  Cull Off Lighting Off ZWrite Off
  Blend One OneMinusSrcAlpha
  Pass {
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex Vert
   #pragma fragment Frag
   #include "UnityCG.cginc"
   #include "UnitySprites.cginc"
   sampler2D _TerrainAtlas;
   float _Region,_RouteOrigin,_GroundY;
   float4 _Course;
   struct TerrainVaryings { float4 vertex:SV_POSITION; float2 world:TEXCOORD0; fixed4 color:COLOR; UNITY_VERTEX_OUTPUT_STEREO };
   TerrainVaryings Vert(appdata_t IN) {
    TerrainVaryings o; UNITY_SETUP_INSTANCE_ID(IN); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    float4 pos=UnityFlipSprite(IN.vertex,_Flip);
    o.vertex=UnityObjectToClipPos(pos); o.world=mul(unity_ObjectToWorld,pos).xy;
    o.color=IN.color*_Color*_RendererColor; return o;
   }
   // Mirror sampling makes the derivatives continuous at every material repeat.
   // Insets prevent bilinear sampling from crossing the six atlas cell borders.
   float2 MirrorUV(float2 p){return 1-abs(frac(p*.5)*2-1);}
   fixed3 MaterialAt(float2 p,float2 cell){
    return tex2D(_TerrainAtlas,(cell+lerp(.025,.975,MirrorUV(p)))/float2(3,2)).rgb;
   }
   fixed4 Frag(TerrainVaryings IN):SV_Target {
    float x=IN.world.x+_RouteOrigin;
    float y=IN.world.y-_GroundY;
    bool mountain=abs(_Region-3)<.25;
    bool gap=mountain&&x>_Course.y&&x<_Course.z;
    float rise=mountain&&x<=_Course.y?_Course.w*smoothstep(_Course.x,_Course.y,x):0;
    // Keep the base deck, road paint and verge at the ordinary mountain height.
    // Only the small, separate launch device follows the axle takeoff profile.
    float h=y;
    float alpha=1;
    fixed3 col;
    if(gap){
     // A true opening in the foreground: reveal the same moving mountain
     // layers, without a blue fill, panorama, horizontal floor or sky splice.
     // Only short exposed cliff faces project inward below the road shoulder.
     float depth=max(0,-.55-y);
     float edge=min(x-_Course.y,_Course.z-x);
     float faceWidth=min(.82,depth*.35);
     if(y>=-.55 || edge>=faceWidth)discard;
     fixed3 cliff=MaterialAt(float2(x*.66,y*.72),float2(2,1));
     float shade=lerp(.54,.80,saturate(1-depth*.58));
     col=cliff*shade;
     alpha=1-smoothstep(max(0,faceWidth-.045),faceWidth,edge);
    }else{
     const float back=1.05,front=-.55;
     float verge=1-smoothstep(back+.17,back+.30,h);
     if(verge<=.001)discard;
     float2 groundCell=abs(_Region-4)<.25?float2(0,0):abs(_Region-6)<.25?float2(1,0):float2(1,1);
     fixed3 grass=MaterialAt(float2(x*.42,h*.65),groundCell);
     grass*=lerp(.83,1.12,saturate((h+1.8)*.46));
     float2 roadCell=abs(_Region-5)<.25?float2(2,0):float2(0,1);
     fixed3 asphalt=MaterialAt(float2(x*.70,h*1.3),roadCell);
     asphalt*=lerp(.90,1.15,saturate((h-front)/(back-front)));
     // Slightly worn, naturally textured paint with a continuous world-space dash cadence.
     float lane=(1-smoothstep(.028,.048,abs(h-.24)))*(1-smoothstep(.78,.84,abs(frac(x/4+.5)-.5)*2));
     float sides=(1-smoothstep(.018,.033,min(abs(h-(back-.075)),abs(h-(front+.075)))));
     float paint=saturate(max(lane,sides))*(.80+.20*asphalt.r);
     asphalt=lerp(asphalt,fixed3(.94,.92,.81),paint);
     float road=smoothstep(front-.025,front+.025,h)*(1-smoothstep(back-.025,back+.025,h));
     col=lerp(grass,asphalt,road);
     // Shadow and exposed rocky banks are part of the same material, not an overlay.
     float shadow=1-smoothstep(0,.14,abs(h-front));
     col*=1-.14*shadow;
     if(mountain){
      float distanceToEdge=x<=_Course.y?_Course.y-x:x-_Course.z;
      float cliff=(1-smoothstep(.10,.85,distanceToEdge))*(1-smoothstep(-.82,-.55,h));
      fixed3 rock=MaterialAt(float2(x*.58,y*.70),float2(2,1));
      col=lerp(col,rock*lerp(.62,1,saturate((y+1.65)*.7)),cliff);
     }
     alpha=verge;
     // Independent launch wedge sits ON the unchanged flat road; grass and
     // lane markings never move vertically with it. Top matches Surface(x).
     if(mountain && x>_Course.x && x<=_Course.y && rise>.001 && y>=0 && y<=rise){
      fixed3 rampGrain=MaterialAt(float2(x*1.05,y*1.7),float2(0,1));
      fixed3 rampFace=lerp(fixed3(.12,.16,.19),fixed3(.32,.39,.43),rampGrain.r);
      float top=1-smoothstep(.035,.065,rise-y);
      float rib=(1-smoothstep(.020,.045,abs(frac((x-_Course.x)*2.4)-.5)))*.12;
      col=lerp(rampFace*(1-rib),fixed3(.82,.86,.84),top);
      alpha=1;
     }
    }
    alpha*=IN.color.a; return fixed4(col*IN.color.rgb*alpha,alpha);
   }
   ENDCG
  }
 }
}
