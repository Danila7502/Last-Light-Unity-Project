Shader "Last Light/Menu Sea Mist"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+10" "RenderType" = "Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.uv = input.uv;
                return output;
            }

            float Hash(float2 coordinate)
            {
                float3 p = frac(coordinate.xyx * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float Noise(float2 coordinate)
            {
                float2 cell = floor(coordinate);
                float2 t = frac(coordinate);
                t = t * t * (3.0 - 2.0 * t);
                return lerp(lerp(Hash(cell), Hash(cell + float2(1, 0)), t.x),
                    lerp(Hash(cell + float2(0, 1)), Hash(cell + float2(1, 1)), t.x), t.y);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.positionWS.xz * float2(0.032, 0.075)
                    + input.positionWS.y * float2(0.073, -0.127) - _Time.y * float2(0.024, 0.009);
                float mist = 0.62 * Noise(p) + 0.28 * Noise(2.17 * p + 4.8) + 0.10 * Noise(4.28 * p);
                float2 edge = min(input.uv, 1.0 - input.uv);
                float falloff = smoothstep(0.0, 0.15, min(edge.x, edge.y));
                float distanceFade = smoothstep(8.0, 30.0, distance(input.positionWS, GetCameraPositionWS()));
                float sceneDepth = LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(input.positionCS)), _ZBufferParams);
                float layerDepth = -TransformWorldToView(input.positionWS).z;
                float contactFade = smoothstep(0.0, 3.2, sceneDepth - layerDepth);
                float alpha = 0.31 * smoothstep(0.30, 0.76, mist) * falloff * distanceFade * contactFade;
                return half4(0.32, 0.40, 0.47, alpha);
            }
            ENDHLSL
        }
    }
}
