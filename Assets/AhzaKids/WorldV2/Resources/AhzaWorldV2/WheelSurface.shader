Shader "AhzaKids/WheelSurface" {
 Properties {
 [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
 _Color ("Tint", Color) = (1,1,1,1)
 [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
 [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
 [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
 [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
 _WheelAngle ("Wheel rotation radians", Float) = 0
 _RimRadius ("Rim UV radius", Float) = .3125
 }
 SubShader {
 Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" }
 Cull Off Lighting Off ZWrite Off Blend One OneMinusSrcAlpha
 Pass {
 CGPROGRAM
 #pragma target 2.0
 #pragma vertex SpriteVert
 #pragma fragment Frag
 #pragma multi_compile _ ETC1_EXTERNAL_ALPHA
 #include "UnitySprites.cginc"
 float _WheelAngle,_RimRadius;
 fixed4 Frag(v2f IN):SV_Target {
 float2 p=IN.texcoord-.5;float sn,cs;sincos(_WheelAngle,sn,cs);
 float2 fixedUV=float2(cs*p.x-sn*p.y,sn*p.x+cs*p.y)+.5;
 fixed4 rim=SampleSpriteTexture(IN.texcoord),tire=SampleSpriteTexture(fixedUV);
 float edge=smoothstep(_RimRadius-.006,_RimRadius+.006,length(p));fixed4 c=lerp(rim,tire,edge)*IN.color;c.rgb*=c.a;return c;
 }
 ENDCG
 }
 }
}