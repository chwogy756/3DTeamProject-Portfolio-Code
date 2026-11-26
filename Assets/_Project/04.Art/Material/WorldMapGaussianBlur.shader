Shader "Project/UI/WorldMapGaussianBlur"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _BlurStrength ("Blur Strength", Range(0, 30)) = 30
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "CanUseSpriteAtlas" = "True"
            "PreviewType" = "Plane"
        }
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
            float4 _MainTex_TexelSize;

            CBUFFER_START(UnityPerMaterial)
                float _BlurStrength;
            CBUFFER_END

            static const float GaussianWeights[5] =
            {
                0.0625, 0.25, 0.375, 0.25, 0.0625
            };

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

            float4 SampleSprite(float2 uv)
            {
                float4 sampleColor = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
                return float4(sampleColor.rgb * sampleColor.a, sampleColor.a);
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float radius = clamp(_BlurStrength, 0.0, 30.0);
                float4 blurred = 0.0;
                if (radius == 0.0)
                {
                    blurred = SampleSprite(input.uv);
                }
                else
                {
                    float2 stepUV = _MainTex_TexelSize.xy * (radius * 0.5);
                    [unroll]
                    for (int y = 0; y < 5; y++)
                    {
                        [unroll]
                        for (int x = 0; x < 5; x++)
                        {
                            float2 offset = float2(x - 2, y - 2) * stepUV;
                            blurred += SampleSprite(input.uv + offset) *
                                GaussianWeights[x] * GaussianWeights[y];
                        }
                    }
                }

                return blurred * float4(input.color.rgb * input.color.a, input.color.a);
            }
            ENDHLSL
        }
    }
}
