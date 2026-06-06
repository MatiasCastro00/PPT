Shader "Hidden/RPSZombie/URP/HorrorOutlineFullscreen"
{
    Properties
    {
        _OutlineColor ("Outline Color", Color) = (1, 1, 1, 1)
        _BackgroundColor ("Background Color", Color) = (0, 0, 0, 1)
        _DepthThreshold ("Depth Threshold", Range(0.0001, 0.05)) = 0.004
        _NormalThreshold ("Normal Threshold", Range(0.01, 2.0)) = 0.35
        _DepthIntensity ("Depth Intensity", Range(0, 10)) = 3.0
        _NormalIntensity ("Normal Intensity", Range(0, 10)) = 1.5
        _OutlineThickness ("Outline Thickness", Range(0.5, 5.0)) = 1.25
        _InternalEdgeSuppress ("Internal Edge Suppress", Range(0, 1)) = 0.45
        _DepthDistanceScale ("Depth Distance Scale", Range(0, 1)) = 0.25
        _VisionCenter ("Vision Center", Vector) = (0.5, 0.56, 0, 0)
        _VisionRadius ("Vision Radius", Range(0, 1)) = 0.42
        _VisionSoftness ("Vision Softness", Range(0.001, 1)) = 0.22
        _VisionNoiseStrength ("Vision Noise Strength", Range(0, 0.25)) = 0.045
        _VisionBreathStrength ("Vision Breath Strength", Range(0, 0.2)) = 0.035
        _VisionFlickerStrength ("Vision Flicker Strength", Range(0, 0.2)) = 0.04
        _BlackCrush ("Black Crush", Range(0, 1)) = 0.72
        _Contrast ("Contrast", Range(0.5, 5)) = 2.4
        _JitterStrength ("Jitter Strength", Range(0, 3)) = 0.55
        _GrainStrength ("Grain Strength", Range(0, 1)) = 0.18
        _HandBoost ("Hand Boost", Range(0, 5)) = 2.2
        _RivalBoost ("Rival Boost", Range(0, 5)) = 0.75
        _InteractableBoost ("Interactable Boost", Range(0, 5)) = 1.35
        _EnvironmentBoost ("Environment Boost", Range(0, 5)) = 0.35
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
        }

        ZWrite Off
        ZTest Always
        Cull Off

        Pass
        {
            Name "Horror Outline Fullscreen"

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl"

            float4 _OutlineColor;
            float4 _BackgroundColor;
            float _DepthThreshold;
            float _NormalThreshold;
            float _DepthIntensity;
            float _NormalIntensity;
            float _OutlineThickness;
            float _InternalEdgeSuppress;
            float _DepthDistanceScale;
            float4 _VisionCenter;
            float _VisionRadius;
            float _VisionSoftness;
            float _VisionNoiseStrength;
            float _VisionBreathStrength;
            float _VisionFlickerStrength;
            float _BlackCrush;
            float _Contrast;
            float _JitterStrength;
            float _GrainStrength;
            float _HandBoost;
            float _RivalBoost;
            float _InteractableBoost;
            float _EnvironmentBoost;

            TEXTURE2D_X(_HorrorLayerMaskTexture);
            SAMPLER(sampler_HorrorLayerMaskTexture);

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float Noise(float2 uv)
            {
                float2 i = floor(uv);
                float2 f = frac(uv);
                float a = Hash21(i);
                float b = Hash21(i + float2(1.0, 0.0));
                float c = Hash21(i + float2(0.0, 1.0));
                float d = Hash21(i + float2(1.0, 1.0));
                float2 u = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            float SampleEyeDepthSafe(float2 uv)
            {
                float rawDepth = SampleSceneDepth(saturate(uv));
                return LinearEyeDepth(rawDepth, _ZBufferParams);
            }

            float3 SampleNormalSafe(float2 uv)
            {
                float3 normalWS = SampleSceneNormals(saturate(uv));
                return normalize(normalWS);
            }

            float DepthEdge(float2 uv, float2 texel)
            {
                float center = SampleEyeDepthSafe(uv);
                float d0 = SampleEyeDepthSafe(uv + texel * float2(-1.0, -1.0));
                float d1 = SampleEyeDepthSafe(uv + texel * float2( 0.0, -1.0));
                float d2 = SampleEyeDepthSafe(uv + texel * float2( 1.0, -1.0));
                float d3 = SampleEyeDepthSafe(uv + texel * float2(-1.0,  0.0));
                float d4 = SampleEyeDepthSafe(uv + texel * float2( 1.0,  0.0));
                float d5 = SampleEyeDepthSafe(uv + texel * float2(-1.0,  1.0));
                float d6 = SampleEyeDepthSafe(uv + texel * float2( 0.0,  1.0));
                float d7 = SampleEyeDepthSafe(uv + texel * float2( 1.0,  1.0));

                float gx = -d0 - 2.0 * d3 - d5 + d2 + 2.0 * d4 + d7;
                float gy = -d0 - 2.0 * d1 - d2 + d5 + 2.0 * d6 + d7;
                float sobel = sqrt(gx * gx + gy * gy);
                float scaledThreshold = _DepthThreshold * max(1.0, center * _DepthDistanceScale);
                return saturate((sobel - scaledThreshold) * _DepthIntensity);
            }

            float NormalEdge(float2 uv, float2 texel)
            {
                float3 n = SampleNormalSafe(uv);
                float3 n0 = SampleNormalSafe(uv + texel * float2(-1.0, 0.0));
                float3 n1 = SampleNormalSafe(uv + texel * float2( 1.0, 0.0));
                float3 n2 = SampleNormalSafe(uv + texel * float2(0.0, -1.0));
                float3 n3 = SampleNormalSafe(uv + texel * float2(0.0,  1.0));
                float edge = distance(n, n0) + distance(n, n1) + distance(n, n2) + distance(n, n3);
                return saturate((edge - _NormalThreshold) * _NormalIntensity);
            }

            float RadialVisionMask(float2 uv)
            {
                float aspect = _ScreenParams.x / max(1.0, _ScreenParams.y);
                float2 delta = (uv - _VisionCenter.xy) * float2(aspect, 1.0);
                float t = _Time.y;

                float lowNoise = Noise(uv * 8.0 + t * 0.32);
                float highNoise = Noise(uv * 29.0 - t * 0.75);
                float breath = sin(t * 1.35) * _VisionBreathStrength;
                float flicker = (Hash21(float2(floor(t * 12.0), 17.7)) - 0.5) * _VisionFlickerStrength;
                float deformation = (lowNoise - 0.5) * _VisionNoiseStrength;
                deformation += (highNoise - 0.5) * _VisionNoiseStrength * 0.35;

                float radius = max(0.001, _VisionRadius + breath + flicker + deformation);
                return saturate(1.0 - smoothstep(radius, radius + _VisionSoftness, length(delta)));
            }

            float LayerBoost(float2 uv)
            {
                float4 mask = SAMPLE_TEXTURE2D_X(_HorrorLayerMaskTexture, sampler_HorrorLayerMaskTexture, saturate(uv));
                float boost = 1.0;
                boost += mask.r * _HandBoost;
                boost += mask.g * _RivalBoost;
                boost += mask.b * _InteractableBoost;
                boost += mask.a * _EnvironmentBoost;
                return boost;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.texcoord;
                float2 baseTexel = 1.0 / _ScreenParams.xy;

                float lineNoise = Hash21(float2(floor(uv.y * _ScreenParams.y), floor(_Time.y * 24.0)));
                uv.x += (lineNoise - 0.5) * _JitterStrength * baseTexel.x;

                float2 texel = baseTexel * _OutlineThickness;
                float depthEdge = DepthEdge(uv, texel);
                float normalEdge = NormalEdge(uv, texel);
                float edge = max(depthEdge, normalEdge * (1.0 - _InternalEdgeSuppress));
                edge = saturate(edge * LayerBoost(uv));

                float vision = RadialVisionMask(uv);
                float grain = Hash21(uv * _ScreenParams.xy + _Time.y * 60.0) - 0.5;

                float3 color = _BackgroundColor.rgb;
                color += _OutlineColor.rgb * edge * vision;
                color += grain * _GrainStrength * vision;
                color = (color - 0.5) * _Contrast + 0.5;
                color = saturate((color - _BlackCrush) / max(0.0001, 1.0 - _BlackCrush));

                return float4(color, 1.0);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
