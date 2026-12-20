Shader "Last Light/Watcher"
{
    SubShader
    {
        Tags { "Queue"="Transparent+25" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Varyings { float4 position : SV_POSITION; float2 p : TEXCOORD0; };
            float _Opacity;
            float4 _Pane;
            Varyings Vert(float3 position : POSITION)
            {
                Varyings o;
                o.position = TransformObjectToHClip(position);
                o.p = position.xy;
                return o;
            }
            float Oval(float2 p, float2 size)
            {
                return (length(p / size) - 1) * min(size.x, size.y);
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float edge = _Pane.z > .5 ? length(i.p) : max(abs(i.p.x),abs(i.p.y));
                float mask = 1 - smoothstep(.83, .99, edge);
                float2 p = float2(i.p.x * .58 * _Pane.x - _Pane.y, i.p.y * .58 + .14);
                float breath = sin(_Time.y * 1.65);
                // Narrow, leaning figure and a shorter figure with hunched shoulders.
                float lean = step(.5, _Pane.w) - step(1.5, _Pane.w);
                float broad = step(1.5, _Pane.w);
                p.y += .115*broad - .05*lean;
                p.x *= 1 + .21*lean - .12*broad;
                p.x += .29*lean*p.y - .16*broad*p.y;
                p.x += .048*p.y + .008*sin(12*p.y + _Time.y);
                float2 h = p - float2(.028 + .016*breath,.34 - .065*broad);
                h.x += h.y*(.19 - .54*lean);
                float head = Oval(h,float2(.125 + .018*broad,.177 + .016*lean));
                float neck = Oval(p-float2(.016,.16),float2(.088,.16));
                p.y -= .009*breath;
                float shoulders = Oval(float2(p.x,p.y+.065+1.15*p.x*p.x-.07*broad),float2(.303,.19));
                float coat = Oval(p-float2(0,-.55),float2(.285,.64));
                float d = min(min(head,neck),min(shoulders,coat));
                float a = .78*(1-smoothstep(-.032,.04,d)) + .22*(1-smoothstep(-.08,.14,d));
                float mist = .60 * (1 - smoothstep(-.04,.34,d));
                half3 tint = lerp(half3(.115,.155,.18), half3(.001,.002,.003), a);
                return half4(tint, max(a,mist) * mask * _Opacity);
            }
            ENDHLSL
        }
    }
}
