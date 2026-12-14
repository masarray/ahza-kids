Shader "AhzaKids/BoutiqueKey"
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
    fixed4 c=SampleSpriteTexture(IN.texcoord);
    half key=min(c.r,c.b)-c.g;
    half coverage=1-smoothstep(.14,.55,key);
    c.a*=coverage;
    half excess=max(0,key)*smoothstep(.02,.28,key);
    c.rb=max(0,c.rb-excess*.65);
    c*=IN.color;c.rgb*=c.a;return c;
   }
   ENDCG
  }
 }
}
