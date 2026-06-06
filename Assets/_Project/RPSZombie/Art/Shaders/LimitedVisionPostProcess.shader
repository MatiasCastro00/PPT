Shader "Hidden/RPSZombie/LimitedVisionPostProcess"
{
    HLSLINCLUDE

    #pragma target 4.5
    #pragma only_renderers d3d11 playstation xboxone xboxseries vulkan metal switch switch2

    #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
    #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"

    struct Attributes
    {
        uint vertexID : SV_VertexID;
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };

    struct Varyings
    {
        float4 positionCS : SV_POSITION;
        float2 texcoord : TEXCOORD0;
        UNITY_VERTEX_OUTPUT_STEREO
    };

    Varyings Vert(Attributes input)
    {
        Varyings output;
        UNITY_SETUP_INSTANCE_ID(input);
        UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

        output.positionCS = GetFullScreenTriangleVertexPosition(input.vertexID);
        output.texcoord = GetFullScreenTriangleTexCoord(input.vertexID);
        return output;
    }

    TEXTURE2D_X(_InputTexture);

    float _VisionStrength;
    float _RevealEnemyAmount;
    float _VignetteIntensity;
    float _DesaturationAmount;
    float _ContrastBoost;
    float _ExposureBias;
    float _ShadowCrush;
    float _NoiseIntensity;
    float _ChromaticDirtyAmount;
    float _CellShadeLevels;
    float _CellEdgeStrength;
    float _ClearRadius;
    float _ClearSoftness;
    float _EnemyRevealRadius;
    float _EnemyRevealSoftness;
    float _DistanceDarkness;
    float _BlurStrength;
    float _EyePulse;
    float _EyeLensDistortion;
    float2 _ClarityCenter;
    float2 _EnemyCenter;

    float Hash21(float2 p)
    {
        p = frac(p * float2(123.34, 456.21));
        p += dot(p, p + 45.32);
        return frac(p.x * p.y);
    }

    float3 SampleSource(float2 uv)
    {
        float2 clampedUv = saturate(uv);
        uint2 positionSS = (uint2)(clampedUv * _ScreenSize.xy);
        positionSS = min(positionSS, (uint2)(_ScreenSize.xy - 1.0));
        return LOAD_TEXTURE2D_X_LOD(_InputTexture, positionSS, 0).rgb;
    }

    float VisibilityMask(float2 uv, float2 center, float radius, float softness)
    {
        float aspect = _ScreenSize.x / max(1.0, _ScreenSize.y);
        float2 delta = (uv - center) * float2(aspect, 1.0);
        return 1.0 - smoothstep(radius, radius + softness, length(delta));
    }

    float4 CustomPostProcess(Varyings input) : SV_Target
    {
        UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

        float2 uv = input.texcoord;
        float2 texel = _ScreenSize.zw * 1.45;
        float t = _Time.y;

        float rowNoise = Hash21(float2(floor(uv.y * _ScreenSize.y), floor(t * 24.0)));
        float horizontalJitter = (rowNoise - 0.5) * 1.15 * texel.x * _VisionStrength;
        uv.x += horizontalJitter;

        float clearVisibility = VisibilityMask(uv, _ClarityCenter, _ClearRadius, _ClearSoftness);
        float enemyVisibility = VisibilityMask(uv, _EnemyCenter, _EnemyRevealRadius, _EnemyRevealSoftness) * _RevealEnemyAmount;
        float visibility = saturate(max(clearVisibility, enemyVisibility));

        float2 enemyDelta = uv - _EnemyCenter;
        float enemyDistance = max(length(enemyDelta), 0.001);
        float enemyLens = VisibilityMask(uv, _EnemyCenter, _EnemyRevealRadius * 1.2, _EnemyRevealSoftness) * _RevealEnemyAmount;
        float ripple = sin(enemyDistance * 82.0 - t * 10.0) * 0.0025 * _EyeLensDistortion * enemyLens;
        float2 lensUv = uv + normalize(enemyDelta) * ripple;

        float c00 = Luminance(SampleSource(lensUv + texel * float2(-1.0, -1.0)));
        float c10 = Luminance(SampleSource(lensUv + texel * float2( 0.0, -1.0)));
        float c20 = Luminance(SampleSource(lensUv + texel * float2( 1.0, -1.0)));
        float c01 = Luminance(SampleSource(lensUv + texel * float2(-1.0,  0.0)));
        float c11 = Luminance(SampleSource(lensUv));
        float c21 = Luminance(SampleSource(lensUv + texel * float2( 1.0,  0.0)));
        float c02 = Luminance(SampleSource(lensUv + texel * float2(-1.0,  1.0)));
        float c12 = Luminance(SampleSource(lensUv + texel * float2( 0.0,  1.0)));
        float c22 = Luminance(SampleSource(lensUv + texel * float2( 1.0,  1.0)));

        float gx = -c00 - 2.0 * c01 - c02 + c20 + 2.0 * c21 + c22;
        float gy = -c00 - 2.0 * c10 - c20 + c02 + 2.0 * c12 + c22;
        float sobel = sqrt(gx * gx + gy * gy);

        float threshold = lerp(0.055, 0.025, saturate(_CellEdgeStrength));
        float edge = smoothstep(threshold, threshold + 0.20, sobel * (3.0 + _ContrastBoost));

        float quantized = floor(saturate((c11 - _ShadowCrush) / max(0.001, 1.0 - _ShadowCrush)) * max(2.0, _CellShadeLevels));
        float contour = saturate((1.0 - step(0.5, abs(quantized - floor(c11 * max(2.0, _CellShadeLevels))))) * 0.12);

        float breath = sin(t * 1.35) * 0.025;
        float flicker = (Hash21(float2(floor(t * 12.0), 19.0)) - 0.5) * 0.06;
        float visionNoise = (Hash21(floor(uv * _ScreenSize.xy / 6.0) + floor(t * 8.0)) - 0.5) * 0.035;
        visibility = saturate(visibility + breath + flicker + visionNoise);

        float finalEdge = saturate((edge + contour) * visibility * _VisionStrength);
        finalEdge = saturate(finalEdge * (1.0 + enemyVisibility * 0.7));

        float vignetteDistance = length((uv - 0.5) * float2(_ScreenSize.x / max(1.0, _ScreenSize.y), 1.0));
        float vignette = smoothstep(0.22, 0.92, vignetteDistance) * _VignetteIntensity;
        float outsideVision = saturate((1.0 - visibility) * _DistanceDarkness + vignette);

        float grain = Hash21(uv * _ScreenSize.xy + t * 61.0) - 0.5;
        float scanline = sin(uv.y * _ScreenSize.y * 3.14159) * 0.018;

        float white = finalEdge;
        white += enemyVisibility * _EyePulse * 0.08;
        white += grain * _NoiseIntensity * (0.8 + visibility);
        white += scanline * visibility;
        white *= 1.0 - outsideVision;
        white = saturate((white - 0.02) * (2.4 + _ContrastBoost));

        return float4(white.xxx, 1.0);
    }

    ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline" = "HDRenderPipeline" }

        Pass
        {
            Name "RPS Limited Vision"

            ZWrite Off
            ZTest Always
            Blend Off
            Cull Off

            HLSLPROGRAM
                #pragma vertex Vert
                #pragma fragment CustomPostProcess
            ENDHLSL
        }
    }

    Fallback Off
}
