Shader "RöK/Road Surface"
{
    Properties
    {
        _MainTex ("Surface Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        _SurfacePixelsPerUnit ("Pixels Per Unit", Float) = 32
        _RoadSeed ("Road Seed", Float) = 1

        _EdgeErosionEnabled ("Edge Erosion Enabled", Float) = 1
        _EdgeErosionDepthPixels ("Erosion Depth Pixels", Float) = 7
        _EdgeErosionStrength ("Erosion Strength", Range(0,1)) = 0.9
        _HorizontalErosionScale ("Horizontal Erosion Scale", Range(0,1)) = 0.1

        _InnerPinholeChance ("Inner Pinhole Chance", Range(0,0.2)) = 0.015
        _InnerPinholeDepthPixels ("Inner Pinhole Depth Pixels", Float) = 2

        _ShoulderEnabled ("Shoulder Enabled", Float) = 1
        _ShoulderWidthPixels ("Shoulder Width Pixels", Float) = 5
        _ShoulderColor ("Shoulder Color", Color) = (0.025,0.018,0.012,0.65)

        _UpperShoulderStrength ("Upper Shoulder Strength", Range(0,1)) = 0.85
        _LowerShoulderStrength ("Lower Shoulder Strength", Range(0,1)) = 0.15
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
            Name "RoadLighting2D"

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

                float4 _MainTex_TexelSize;
                float4 _Color;

                float _SurfacePixelsPerUnit;
                float _RoadSeed;

                float _EdgeErosionEnabled;
                float _EdgeErosionDepthPixels;
                float _EdgeErosionStrength;
                float _HorizontalErosionScale;

                float _InnerPinholeChance;
                float _InnerPinholeDepthPixels;

                float _ShoulderEnabled;
                float _ShoulderWidthPixels;
                float4 _ShoulderColor;

                float _UpperShoulderStrength;
                float _LowerShoulderStrength;

            CBUFFER_END

            struct appdata
            {
                float3 vertex : POSITION;
                float2 uv : TEXCOORD0;

                // x: distance to road edge
                // y: edge normal Y
                // z: road side
                // w: distance along road
                float4 edgeData : TEXCOORD1;

                float2 junctionData : TEXCOORD2;
            };

            struct v2f
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 edgeData : TEXCOORD1;
                float2 junctionData : TEXCOORD2;
                float4 screenPosition : TEXCOORD3;
            };

            v2f vert(appdata input)
            {
                v2f output;

                output.position =
                    TransformObjectToHClip(input.vertex);

                output.uv = input.uv;
                output.edgeData = input.edgeData;
                output.junctionData = input.junctionData;

                output.screenPosition =
                    ComputeScreenPos(output.position);

                return output;
            }

            float Hash1D(float value, float seed)
            {
                float valueToHash =
                    value * 127.1 + seed * 311.7;

                return frac(
                    sin(valueToHash) * 43758.5453);
            }

            float HashPixel(float2 pixel, float seed)
            {
                float valueToHash =
                    dot(pixel, float2(127.1, 311.7)) +
                    seed * 74.7;

                return frac(
                    sin(valueToHash) * 43758.5453);
            }

            float GetEdgeProfileNoise(
                float roadPixel,
                float sideId,
                float seed)
            {
                float coarsePixel =
                    floor(roadPixel / 3.0);

                float coarse = Hash1D(
                    coarsePixel + sideId * 17.0,
                    seed + 13.0);

                float fine = Hash1D(
                    roadPixel + sideId * 31.0,
                    seed + 47.0);

                return saturate(
                    coarse * 0.65 + fine * 0.35);
            }

            half4 frag(v2f input) : SV_Target
            {
                float pixelsPerUnit =
                    max(1.0, _SurfacePixelsPerUnit);

                float junctionInfluence =
                    saturate(input.junctionData.x);

                float junctionKeep =
                    1.0 - junctionInfluence;

                float edgeDistancePixels =
                    max(0.0, input.edgeData.x * pixelsPerUnit);

                float horizontalness =
                    saturate(abs(input.edgeData.y));

                float verticalness = sqrt(saturate(
                    1.0 - horizontalness * horizontalness));

                float erosionAngleScale = lerp(
                    _HorizontalErosionScale,
                    1.0,
                    verticalness);

                float maximumErosionDepth =
                    _EdgeErosionDepthPixels *
                    erosionAngleScale *
                    junctionKeep;

                float roadPixel =
                    floor(input.edgeData.w * pixelsPerUnit);

                float sideId =
                    input.edgeData.z > 0.0 ? 17.0 : 83.0;

                float edgeNoise = GetEdgeProfileNoise(
                    roadPixel,
                    sideId,
                    _RoadSeed);

                float erosionDepth =
                    maximumErosionDepth *
                    pow(edgeNoise, 1.6) *
                    _EdgeErosionStrength;

                erosionDepth =
                    floor(erosionDepth + 0.5);

                if (_EdgeErosionEnabled > 0.5)
                {
                    clip(
                        edgeDistancePixels -
                        erosionDepth -
                        0.001);

                    float2 worldPixel = floor(
                        input.uv * _MainTex_TexelSize.zw);

                    float pinholeRange =
                        maximumErosionDepth +
                        _InnerPinholeDepthPixels *
                        erosionAngleScale;

                    float pinholeDepthFade =
                        1.0 - saturate(
                            edgeDistancePixels /
                            max(0.001, pinholeRange));

                    float pinholeChance =
                        _InnerPinholeChance *
                        pinholeDepthFade *
                        erosionAngleScale;

                    pinholeChance *= junctionKeep;

                    float currentRandom =
                        HashPixel(worldPixel, _RoadSeed);

                    float leftRandom = HashPixel(
                        worldPixel + float2(-1.0, 0.0),
                        _RoadSeed);

                    float rightRandom = HashPixel(
                        worldPixel + float2(1.0, 0.0),
                        _RoadSeed);

                    float downRandom = HashPixel(
                        worldPixel + float2(0.0, -1.0),
                        _RoadSeed);

                    float upRandom = HashPixel(
                        worldPixel + float2(0.0, 1.0),
                        _RoadSeed);

                    bool isPinhole =
                        currentRandom < pinholeChance &&
                        leftRandom >= pinholeChance &&
                        rightRandom >= pinholeChance &&
                        downRandom >= pinholeChance &&
                        upRandom >= pinholeChance;

                    if (isPinhole)
                        clip(-1.0);
                }

                half4 color =
                    SAMPLE_TEXTURE2D(
                        _MainTex,
                        sampler_MainTex,
                        input.uv) *
                    _Color;

                clip(color.a - 0.001);

                if (_ShoulderEnabled > 0.5 &&
                    _ShoulderWidthPixels > 0.001)
                {
                    float distanceFromErodedEdge =
                        max(
                            0.0,
                            edgeDistancePixels - erosionDepth);

                    float shoulderGradient =
                        1.0 - saturate(
                            distanceFromErodedEdge /
                            _ShoulderWidthPixels);

                    bool isUpperEdge =
                        input.edgeData.y > 0.0001;

                    float sideStrength = isUpperEdge
                        ? _UpperShoulderStrength
                        : _LowerShoulderStrength;

                    float shoulderStrength =
                        shoulderGradient *
                        sideStrength *
                        horizontalness;

                    shoulderStrength *= junctionKeep;

                    float finalShoulderAmount =
                        saturate(
                            shoulderStrength *
                            _ShoulderColor.a);

                    color.rgb = lerp(
                        color.rgb,
                        _ShoulderColor.rgb,
                        finalShoulderAmount);
                }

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