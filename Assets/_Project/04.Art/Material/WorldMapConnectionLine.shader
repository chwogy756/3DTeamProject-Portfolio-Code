Shader "Project/UI/WorldMapConnectionLine"
{
    Properties
    {
        [PerRendererData] _MainTex ("UI Texture", 2D) = "white" {}
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
        }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha

        Pass
        {
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float lineU : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.lineU = input.uv.x;
                output.color = input.color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // 본선 UV 0~1 구간과 화면 한 픽셀 범위의 겹침
                float pixelWidth = max(fwidth(input.lineU), 0.0001);
                float leftCoverage = saturate(input.lineU / pixelWidth + 0.5);
                float rightCoverage = saturate((input.lineU - 1.0) / pixelWidth + 0.5);
                half alpha = input.color.a * (leftCoverage - rightCoverage);
                return half4(input.color.rgb * alpha, alpha);
            }
            ENDHLSL
        }
    }
}
