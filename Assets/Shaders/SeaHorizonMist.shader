Shader "Last Light/Sea Horizon Mist"
{
    SubShader
    {
        Tags { "Queue"="Transparent+5" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 _MistSettings;
            float _Brightness;
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 local : TEXCOORD0;
                float2 bank : TEXCOORD1;
            };

            Varyings Vert(float3 position : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                float layer = uv.y;
                float outer = .78 - layer * .17;
                float inner = lerp(_MistSettings.x, outer, .46 - layer * .23);
                float rise = max(0, uv.x - 1);
                o.local = position * lerp(inner, outer, saturate(uv.x));
                o.local.y = .85 + rise * (layer < .5 ? 38 + 125 * _MistSettings.y :
                    (layer < 1.5 ? 65 : 28) * _MistSettings.y);
                o.bank = uv;
                o.positionCS = TransformObjectToHClip(o.local);
                return o;
            }

            float Hash(float2 p)
            {
                float3 q = frac(p.xyx * .1031);
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }

            float Noise(float2 p)
            {
                float2 cell = floor(p);
                float2 f = frac(p);
                f = f*f*(3-2*f);
                return lerp(lerp(Hash(cell),Hash(cell+float2(1,0)),f.x),
                    lerp(Hash(cell+float2(0,1)),Hash(cell+1),f.x),f.y);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float layer = i.bank.y;
                float t = _Time.y * _MistSettings.z;
                float2 p = i.local.xz * (.009 + .006 * layer)
                         + i.local.y * float2(.012,-.024)
                         - t * float2(.009 + .006 * layer, .004);
                float cloud = .58 * Noise(p) + .29 * Noise(p*2.15 + 8.3)
                            + .13 * Noise(p*4.6 - .012*t);
                float floorFade = smoothstep(0, .97, i.bank.x);
                float up = max(i.local.y - .85, 0);
                float alpha;
                if (layer < .5)
                {
                    // The solid lower band covers even the diagonal corners from the lantern.
                    float top = 38 + (68 + 53*cloud) * _MistSettings.y;
                    alpha = floorFade * (1 - smoothstep(38, top, up));
                }
                else
                {
                    float top = (layer < 1.5 ? 62 : 27) * _MistSettings.y;
                    float wisps = smoothstep(.16, .82, cloud);
                    alpha = floorFade * _MistSettings.w * (.24 + .86*wisps)
                          * (1 - smoothstep(0, top*(.46 + .54*cloud), up));
                }
                half3 tint = unity_FogColor.rgb * _Brightness * (1 + (cloud-.5)*(.16+.2*layer));
                return half4(tint, saturate(alpha));
            }
            ENDHLSL
        }
    }
}
