Shader "Project/Presentation/EnemyDeathDissolve"
{
    Properties
    {
        [HideInInspector] _DeathDissolveProgress("Death Dissolve Progress", Float) = 0
        [HideInInspector] _DeathSpreadProgress("Death Spread Progress", Float) = 0
        _DeathEmissionIntensity("Death Emission Intensity", Range(0, 8)) = 2
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float _DeathDissolveProgress;
            float _DeathSpreadProgress;
            half _DeathEmissionIntensity;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "Enemy Death Mask"
            Cull Off
            ZTest Equal
            ZWrite Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex MaskVertex
            #pragma fragment MaskFragment
            #pragma multi_compile_instancing

            struct MaskAttributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct MaskVaryings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            MaskVaryings MaskVertex(MaskAttributes input)
            {
                MaskVaryings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.uv = input.uv;
                return output;
            }

            float Hash(float2 cell)
            {
                float3 value = frac(float3(cell.xyx) * 0.1031);
                value += dot(value, value.yzx + 33.33);
                return frac((value.x + value.y) * value.z);
            }

            float ValueNoise(float2 uv)
            {
                float2 cell = floor(uv);
                float2 fraction = frac(uv);
                float2 weight = fraction * fraction * (3.0 - 2.0 * fraction);
                float row0 = lerp(Hash(cell), Hash(cell + float2(1, 0)), weight.x);
                float row1 = lerp(Hash(cell + float2(0, 1)), Hash(cell + float2(1, 1)), weight.x);
                return lerp(row0, row1, weight.y);
            }

            half4 MaskFragment(MaskVaryings input) : SV_Target
            {
                float progress = saturate(_DeathDissolveProgress);
                float fade = pow(progress, 2.5);
                float spreadNoise = lerp(0.04, 0.96, ValueNoise(input.uv * 12.0));
                // 번짐과 컷아웃의 독립 패턴으로 이미 물든 면의 소실과 새 번짐 중첩
                float dissolveNoise = ValueNoise(input.uv * 42.0 + float2(17.1, 31.7));
                float coverage = smoothstep(-0.025, 0.025, saturate(_DeathSpreadProgress) - spreadNoise);
                float opacity = (1.0 - fade) * step(fade, dissolveNoise);
                float spreadEdge = coverage * (1.0 - coverage) * 4.0;
                float dissolveEdge = (1.0 - smoothstep(0.0, 0.06, dissolveNoise - fade))
                    * saturate(fade * 12.0);
                return half4(coverage, opacity, max(spreadEdge, dissolveEdge), 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Enemy Death Composite"
            Cull Off
            ZTest LEqual
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex CompositeVertex
            #pragma fragment CompositeFragment

            TEXTURE2D_X(_EnemyDeathColor);
            TEXTURE2D_X_FLOAT(_EnemyDeathDepth);
            TEXTURE2D_X(_EnemyDeathMask);

            struct CompositeVaryings
            {
                float4 positionCS : SV_POSITION;
            };

            struct CompositeOutput
            {
                half4 color : SV_Target;
                float depth : SV_Depth;
            };

            CompositeVaryings CompositeVertex(uint vertexID : SV_VertexID)
            {
                CompositeVaryings output;
                output.positionCS = GetFullScreenTriangleVertexPosition(vertexID);
                return output;
            }

            CompositeOutput CompositeFragment(CompositeVaryings input)
            {
                uint2 pixel = uint2(input.positionCS.xy);
                half3 mask = LOAD_TEXTURE2D_X(_EnemyDeathMask, pixel).rgb;
                clip(mask.g - 0.001h);

                half3 original = LOAD_TEXTURE2D_X(_EnemyDeathColor, pixel).rgb;
                half3 blueWhite = half3(0.52h, 0.79h, 1.08h);
                half3 edge = half3(0.5h, 0.72h, 0.9h) * mask.b;
                half3 emission = (blueWhite * mask.r + edge) * _DeathEmissionIntensity;
                CompositeOutput output;
                output.color = half4(lerp(original, blueWhite, mask.r) + emission, mask.g);
                // 별도 타깃에서 기록한 표면 깊이로 카메라의 불투명 가림 적용
                output.depth = LOAD_TEXTURE2D_X(_EnemyDeathDepth, pixel).r;
                return output;
            }
            ENDHLSL
        }
    }
}
