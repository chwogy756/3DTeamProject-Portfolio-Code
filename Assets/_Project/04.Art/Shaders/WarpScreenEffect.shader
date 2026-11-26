Shader "Project/UI/WarpScreenEffect"
{
    Properties
    {
        [PerRendererData] _MainTex ("Background Texture", 2D) = "white" {}
        _ParticlesTex ("Particles Texture", 2D) = "black" {}
        _BlurStrength ("Blur Strength", Range(0, 7)) = 0
        _BackgroundZoom ("Background Zoom", Range(1, 1.25)) = 1
        _Opacity ("Opacity", Range(0, 1)) = 1
        _Blackout ("Blackout", Range(0, 1)) = 0
        _Dissolve ("Dissolve", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_ParticlesTex);
            SAMPLER(sampler_ParticlesTex);
            float4 _MainTex_TexelSize;
            float4 _ParticlesTex_TexelSize;

            CBUFFER_START(UnityPerMaterial)
                float _BlurStrength;
                float _BackgroundZoom;
                float _Opacity;
                float _Blackout;
                float _Dissolve;
            CBUFFER_END

            static const float GaussianWeights[5] = { 0.0625, 0.25, 0.375, 0.25, 0.0625 };

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            float3 SampleBackground(float2 uv)
            {
                float4 sampleColor = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, saturate(uv));
                return sampleColor.rgb * sampleColor.a;
            }

            float3 BlurBackground(float2 uv)
            {
                if (_BlurStrength <= 0.0)
                    return SampleBackground(uv);

                float2 stepUV = _MainTex_TexelSize.xy * (_BlurStrength * 0.5);
                float3 blurred = 0.0;
                [unroll]
                for (int y = 0; y < 5; y++)
                {
                    [unroll]
                    for (int x = 0; x < 5; x++)
                    {
                        float2 offset = float2(x - 2, y - 2) * stepUV;
                        blurred += SampleBackground(uv + offset) * GaussianWeights[x] * GaussianWeights[y];
                    }
                }
                return blurred;
            }

            float Hash(float2 cell)
            {
                return frac(sin(dot(cell, float2(127.1, 311.7))) * 43758.5453);
            }

            float ValueNoise(float2 position)
            {
                float2 cell = floor(position);
                float2 weight = smoothstep(0.0, 1.0, frac(position));
                float bottom = lerp(Hash(cell), Hash(cell + float2(1.0, 0.0)), weight.x);
                float top = lerp(Hash(cell + float2(0.0, 1.0)), Hash(cell + 1.0), weight.x);
                return lerp(bottom, top, weight.y);
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                float alpha = _Opacity * input.color.a;

                // 검정 페이드 완료 이후 검정 화면만 디졸브
                if (_Dissolve > 0.0)
                {
                    float noise = lerp(ValueNoise(uv * float2(26.0, 16.0)), ValueNoise(uv * 90.0), 0.24);
                    float threshold = lerp(-0.045, 1.0, _Dissolve);
                    alpha *= smoothstep(threshold, threshold + 0.045, noise);
                }

                if (_Blackout >= 1.0)
                    return float4(0.0, 0.0, 0.0, alpha);

                float2 particleUV = uv;
                #if UNITY_UV_STARTS_AT_TOP
                if (_ParticlesTex_TexelSize.y < 0.0)
                    particleUV.y = 1.0 - particleUV.y;
                #endif

                float3 particles = SAMPLE_TEXTURE2D(_ParticlesTex, sampler_ParticlesTex, particleUV).rgb;
                // 파티클과 디졸브 좌표를 유지한 배경 중심 확대
                float2 backgroundUV = (uv - 0.5) / _BackgroundZoom + 0.5;
                float3 background = BlurBackground(backgroundUV);
                return float4((background + particles) * input.color.rgb * (1.0 - _Blackout) * alpha, alpha);
            }
            ENDHLSL
        }
    }
}
