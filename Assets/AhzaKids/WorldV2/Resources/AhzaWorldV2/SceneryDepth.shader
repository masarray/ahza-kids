Shader "AhzaKids/SceneryDepth"
{
 Properties
 {
  [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
  _Color ("Tint", Color) = (1,1,1,1)
  [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
  [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
  [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
  [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
  _Radius ("Softness in source pixels", Range(0,8)) = 4.5
  _SkyOverlay ("Sky-only vertical fade", Range(0,1)) = 0
  _MountainFootFade ("Feather mountain middle layer foot", Float) = 0
  [PerRendererData] _Region ("Biome", Float) = -1
 }
 SubShader
 {
  Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" }
  Cull Off Lighting Off ZWrite Off
  Blend One OneMinusSrcAlpha
  Pass
  {
   CGPROGRAM
   #pragma target 2.0
   #pragma vertex SpriteVert
   #pragma fragment Frag
   #pragma multi_compile _ ETC1_EXTERNAL_ALPHA
   #include "UnitySprites.cginc"
   float4 _MainTex_TexelSize;
   float _Radius, _SkyOverlay, _MountainFootFade, _Region;
   fixed4 Premul(float2 uv){fixed4 c=SampleSpriteTexture(uv);c.rgb*=c.a;return c;}
   fixed4 Frag(v2f IN):SV_Target
   {
    float2 d=_MainTex_TexelSize.xy*_Radius;
    fixed4 c=.4*Premul(IN.texcoord)+.15*(Premul(IN.texcoord+float2(d.x,0))+Premul(IN.texcoord-float2(d.x,0))+Premul(IN.texcoord+float2(0,d.y))+Premul(IN.texcoord-float2(0,d.y)));
    c*=lerp(1.0,smoothstep(.46,.68,IN.texcoord.y),_SkyOverlay);
    // The ordinary road occludes the lower edge of the mountain middle art.
    // When interrupted, softly reveal the original distant valley rather
    // than exposing the hard horizontal alpha cutoff of that sprite.
    float mountain=1-step(.25,abs(_Region-3));
    c*=lerp(1.0,smoothstep(.185,.28,IN.texcoord.y),_MountainFootFade*mountain);
    c.rgb*=IN.color.rgb*IN.color.a;c.a*=IN.color.a;return c;
   }
   ENDCG
  }
 }
}
