Shader "AhzaKids/PedalPerspective"
{
 Properties
 {
  [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
  _Color ("Tint", Color) = (1,1,1,1)
  [MaterialToggle] PixelSnap ("Pixel snap", Float) = 0
  [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
  [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
  [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
  [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
  [PerRendererData] _Press ("Pedal press", Range(0,1)) = 0
 }
 SubShader
 {
  Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="False" "DisableBatching"="True" }
  Cull Off Lighting Off ZWrite Off
  Blend One OneMinusSrcAlpha
  Pass
  {
   CGPROGRAM
   #pragma vertex SpriteVert
   #pragma fragment PedalFrag
   #pragma target 2.0
   #pragma multi_compile _ PIXELSNAP_ON
   #pragma multi_compile _ ETC1_EXTERNAL_ALPHA
   #include "UnitySprites.cginc"
   float _Press;
   fixed4 PedalFrag(v2f IN) : SV_Target
   {
    // Full-rect, unatlased 200x190 sprite. The bottom 43 rows never move or narrow.
    const float hinge=43.0/190.0;
    float travel=saturate(_Press);
    float2 uv=IN.texcoord;
    if(uv.y>hinge)
    {
     // Keep the full silhouette opaque over the housing; compress the interior texture only.
     float height=saturate((uv.y-hinge)/(1.0-hinge));
     uv.y=hinge+(1.0-hinge)*(height+.18*travel*height*(1.0-height));
     uv.x+=.14*travel*height*(uv.x-.5)*4.0*uv.x*(1.0-uv.x);
    }
    if(any(uv<0.0)||any(uv>1.0))return fixed4(0,0,0,0);
    IN.texcoord=uv;
    return SpriteFrag(IN);
   }
   ENDCG
  }
 }
}
