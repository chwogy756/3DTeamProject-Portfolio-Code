Shader "Project/UI/CombatantRingGlow"
{
    Properties
    {
        [PerRendererData] _MainTex ("Ring Texture", 2D) = "white" {}
        _GlowArcDegrees ("Emission Arc (Degrees)", Range(0, 360)) = 90
        _GlowBoost ("Emission Intensity", Range(0, 8)) = 2
        _GlowRotationDegreesPerSecond ("Emission Rotation (Degrees/Second)", Float) = 90
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "CanUseSpriteAtlas" = "False"
            "PreviewType" = "Plane"
        }
        Blend One One, Zero One
        ZWrite Off
        Cull Off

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
                float _GlowArcDegrees;
                float _GlowBoost;
                float _GlowRotationDegreesPerSecond;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.uv = input.uv;
                return output;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float4 ring = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);

                // Sprite 피벗 기준으로 테두리를 따라 이동하는 발광 구간
                float2 radial = (input.uv - float2(0.5, 0.538)) * _MainTex_TexelSize.zw;
                float glowAngle = radians(_Time.y * _GlowRotationDegreesPerSecond);
                float2 glowDirection = float2(cos(glowAngle), sin(glowAngle));
                float directionAlignment = dot(radial, glowDirection) * rsqrt(max(dot(radial, radial), 1e-6));
                float halfArc = radians(_GlowArcDegrees * 0.5);
                float feather = min(halfArc, radians(12.0));
                float edge = cos(halfArc);
                float innerEdge = max(edge + 1e-6, cos(halfArc - feather));
                float arcMask = smoothstep(edge, innerEdge, directionAlignment);

                if (_GlowArcDegrees >= 360.0)
                    arcMask = 1.0;

                float3 color = ring.rgb * ring.a * (1.0 + arcMask * _GlowBoost);
                return float4(color, 0.0);
            }
            ENDHLSL
        }
    }
}
