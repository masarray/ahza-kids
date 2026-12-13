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
 _WheelDirt ("Road dirt", Range(0,1)) = 0
 _WheelSnow ("Snow fraction", Range(0,1)) = 0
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
 float _WheelAngle,_RimRadius,_WheelDirt,_WheelSnow;
 fixed4 Frag(v2f IN):SV_Target {
 float2 p=IN.texcoord-.5;float sn,cs;sincos(_WheelAngle,sn,cs);
 float2 fixedUV=float2(cs*p.x-sn*p.y,sn*p.x+cs*p.y)+.5;
 fixed4 rim=SampleSpriteTexture(IN.texcoord),tire=SampleSpriteTexture(fixedUV);
 float edge=smoothstep(_RimRadius-.006,_RimRadius+.006,length(p));fixed4 c=lerp(rim,tire,edge)*IN.color;
 float2 dirtUV=lerp(IN.texcoord,fixedUV,edge);
 // Nonuniform, wheel-local material deposition: coarse splashes and fine breakup.
 float patch=.50+.20*sin(dirtUV.x*31+dirtUV.y*19+sin(dirtUV.y*43)*1.3)
                 +.17*cos(dirtUV.x*47-dirtUV.y*37+sin(dirtUV.x*29))
                 +.09*sin(dirtUV.x*113+dirtUV.y*83);
 float load=saturate(_WheelDirt/1.45);
 float coverage=smoothstep(.78-load*.64,.85-load*.64,patch);
 float grime=saturate(coverage*(.45+.40*load)*(.82+.18*edge))*smoothstep(0,.075,load);
 // Same RGB bounds as BrightPlayPaint road-wear seed and snow tint.
 float3 mud=lerp(float3(70,39,22),float3(132,80,52),saturate(patch))/255;
 float3 snow=float3(224+mud.r*255/8,234+mud.g*255/8,252)/255;
 c.rgb=lerp(c.rgb,lerp(mud,snow,_WheelSnow),grime);c.rgb*=c.a;return c;
 }
 ENDCG
 }
 }
}