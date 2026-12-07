Shader "RöK/World Mesh Lit"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Cull Off
        ZWrite Off

        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Name "WorldMeshLighting2D"

            Tags
            {
                "LightMode" = "Universal2D"
            }

            HLSLPROGRAM

            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag

            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/InputData2D.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/SurfaceData2D.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/CombinedShapeLightShared.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
            CBUFFER_END

            struct appdata
            {
                float3 vertex : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct v2f
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                float4 screenPosition : TEXCOORD1;
            };

            v2f vert(appdata input)
            {
                v2f output;

                output.position =
                    TransformObjectToHClip(input.vertex);

                output.uv = input.uv;
                output.color = input.color * _Color;

                output.screenPosition =
                    ComputeScreenPos(output.position);

                return output;
            }

            half4 frag(v2f input) : SV_Target
            {
                half4 color =
                    SAMPLE_TEXTURE2D(
                        _MainTex,
                        sampler_MainTex,
                        input.uv) *
                    input.color;

                SurfaceData2D surfaceData;
                InputData2D inputData;

                InitializeSurfaceData(
                    color.rgb,
                    color.a,
                    surfaceData);

                InitializeInputData(
                    input.uv,
                    input.screenPosition.xy /
                    input.screenPosition.w,
                    inputData);

                return CombinedShapeLightShared(
                    surfaceData,
                    inputData);
            }

            ENDHLSL
        }
    }

    FallBack Off
}