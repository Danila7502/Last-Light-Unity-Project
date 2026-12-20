Shader "Last Light/Chimney smoke"
{
 SubShader
 {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
  Pass
  {
   Cull Off
   ZWrite Off
   Blend SrcAlpha OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half4 col:COLOR; };
   V Vert(float3 p:POSITION,float2 uv:TEXCOORD0,half4 col:COLOR)
   {
    V o;
    o.pos=TransformObjectToHClip(p);
    o.uv=uv*2-1;
    o.col=col;
    return o;
   }
   half4 Frag(V i):SV_Target
   {
    float2 p=i.uv;
    float t=_Time.y*.7;
    p+=.085*sin(p.yx*6+t)+.04*sin(p.xy*11-t);
    float a=1-smoothstep(.04,.9,length(p));
    return half4(i.col.rgb,i.col.a*a);
   }
   ENDHLSL
  }
 }
}
