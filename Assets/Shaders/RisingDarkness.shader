Shader "Last Light/Rising Darkness"
{
 SubShader
 {
  Tags { "Queue"="Transparent+9" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
  Pass
  {
   Cull Off
   ZWrite Off
   Blend SrcAlpha OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   float _Density, _Top, _Relief;
   struct V { float4 pos:SV_POSITION; float3 world:TEXCOORD0; };
   V Vert(float3 p:POSITION)
   {
    V o;
    o.world=TransformObjectToWorld(p);
    o.pos=TransformWorldToHClip(o.world);
    return o;
   }
   float hash(float2 p){float3 q=frac(p.xyx*.1031);q+=dot(q,q.yzx+33.33);return frac((q.x+q.y)*q.z);}
   float noise(float2 p)
   {
    float2 a=floor(p),f=frac(p);f=f*f*(3-2*f);
    return lerp(lerp(hash(a),hash(a+float2(1,0)),f.x),lerp(hash(a+float2(0,1)),hash(a+1),f.x),f.y);
   }
   half4 Frag(V i):SV_Target
   {
    float2 p=i.world.xz*.22+float2(.14,-.27)*i.world.y-_Time.y*float2(.07,.12);
    float n=.62*noise(p)+.26*noise(2.4*p)+.12*noise(5*p);
    float a=1-smoothstep(_Top-6,_Top+2,i.world.y+3-6*n);
    half3 tint = lerp(half3(.003,.005,.009), half3(.12,.14,.16), _Relief);
    return half4(tint,_Density*a*(.46+.47*n));
   }
   ENDHLSL
  }
 }
}
