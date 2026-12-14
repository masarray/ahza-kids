Shader "AhzaKids/CanyonPanorama"
{
 Properties {
  [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
  _Color ("Tint", Color) = (1,1,1,1)
  [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
  [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
  [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
  [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
 }
 SubShader {
  Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" }
  Cull Off Lighting Off ZWrite Off
  Blend One OneMinusSrcAlpha
  Pass {
   CGPROGRAM
   #pragma target 2.0
   #pragma vertex SpriteVert
   #pragma fragment Frag
   #pragma multi_compile _ ETC1_EXTERNAL_ALPHA
   #include "UnitySprites.cginc"
   fixed4 Frag(v2f IN):SV_Target {
    fixed4 c=SampleSpriteTexture(IN.texcoord)*IN.color;
    float2 uv=IN.texcoord;
    c.a*=smoothstep(0,.06,uv.x)*smoothstep(0,.06,1-uv.x)*smoothstep(0,.13,1-uv.y);
    c.rgb*=c.a;return c;
   }
   ENDCG
  }
 }
}
