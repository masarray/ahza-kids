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
  _CanyonValleyFade ("Canyon valley alpha transition", Float) = 0
  _CanyonCapFade ("Canyon cap approach transition", Float) = 0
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
   float _Radius, _SkyOverlay, _CanyonValleyFade, _CanyonCapFade;
   fixed4 Premul(float2 uv){fixed4 c=SampleSpriteTexture(uv);c.rgb*=c.a;return c;}
   fixed4 Frag(v2f IN):SV_Target
   {
    float2 d=_MainTex_TexelSize.xy*_Radius;
    fixed4 c=.4*Premul(IN.texcoord)+.15*(Premul(IN.texcoord+float2(d.x,0))+Premul(IN.texcoord-float2(d.x,0))+Premul(IN.texcoord+float2(0,d.y))+Premul(IN.texcoord-float2(0,d.y)));
    c*=lerp(1.0,smoothstep(.46,.68,IN.texcoord.y),_SkyOverlay);
    // Fade only the independent valley raster, preserving the original sky/middle.
    float valley=(1-smoothstep(.76,1.0,IN.texcoord.y))*smoothstep(0,.13,IN.texcoord.x)*(1-smoothstep(.87,1,IN.texcoord.x));
    c*=lerp(1.0,valley,_CanyonValleyFade);
    // Full-rect cap UV is unchanged by SpriteRenderer.flipX. Fade only the
    // remote approach, never the fractured silhouette at the physical lip.
    c*=lerp(1.0,smoothstep(.42,.55,IN.texcoord.x),_CanyonCapFade);
    c.rgb*=IN.color.rgb*IN.color.a;c.a*=IN.color.a;return c;
   }
   ENDCG
  }
 }
}
