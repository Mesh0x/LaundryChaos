Shader "Hidden/URP_ArcadeRetroDefinitive"
{
    Properties
    {
        [Header(CRT Geometrisi ve Kararma)]
        _Curvature ("Curvature (Bukulme)", Range(0.0, 0.1)) = 0.02
        _Vignette ("Vignette (Kose Kararmasi)", Range(0.0, 2.0)) = 0.45

        [Header(Analog CRT Tarama ve Izgara)]
        _ScanlineCount ("Scanline Sayisi", Float) = 360.0
        _ScanlineIntensity ("Scanline Gucu", Range(0.0, 0.2)) = 0.035
        _MaskStrength ("Fosfor Izgarasi (Phosphor Mask)", Range(0.0, 0.3)) = 0.06
        _HumBarSpeed ("Hum Bar Dalga Hizi", Float) = 1.2
        _HumBarIntensity ("Hum Bar Dalga Gucu", Range(0.0, 0.08)) = 0.02

        [Header(Optik ve Doku Efektleri)]
        _ChromaOffset ("RGB Ayrismasi (Chromatic)", Range(0.0, 0.01)) = 0.002
        _GrainIntensity ("Kumlanma (Film Grain)", Range(0.0, 0.15)) = 0.03
        _GlowIntensity ("Hafif Isima (Glow/Bleed)", Range(0.0, 0.5)) = 0.15

        [Header(Renk Birligi ve Sinirlandirma)]
        _PosterizeSteps ("Renk Basamak Sayisi (0 ise Kapali)", Range(0.0, 64.0)) = 32.0
        _Saturation ("Doygunluk (Saturation)", Range(0.5, 1.5)) = 0.95
        _Contrast ("Zitlik (Contrast)", Range(0.5, 1.5)) = 1.08
        _ShadowTint ("Golge Tonu (Shadows)", Color) = (0.85, 0.88, 0.95, 1.0)
        _HighlightTint ("Aydinlik Tonu (Highlights)", Color) = (1.05, 1.02, 0.92, 1.0)
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline" = "UniversalPipeline" }
        LOD 100
        ZWrite Off
        Cull Off
        ZTest Always

        Pass
        {
            Name "RetroArcadeDefinitivePass"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _ShadowTint;
                float4 _HighlightTint;
                float _Curvature;
                float _Vignette;
                float _ScanlineCount;
                float _ScanlineIntensity;
                float _MaskStrength;
                float _HumBarSpeed;
                float _HumBarIntensity;
                float _ChromaOffset;
                float _GrainIntensity;
                float _GlowIntensity;
                float _PosterizeSteps;
                float _Saturation;
                float _Contrast;
            CBUFFER_END

            float2 CurveUV(float2 uv)
            {
                uv = uv * 2.0 - 1.0;
                float2 offset = abs(uv.yx) / float2(_Curvature * 100.0 + 10.0, _Curvature * 100.0 + 10.0);
                uv = uv + uv * offset * offset;
                uv = uv * 0.5 + 0.5;
                return uv;
            }

            float SimpleNoise(float2 uv, float time)
            {
                return frac(sin(dot(uv + time, float2(12.9898, 78.233))) * 43758.5453);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 curvedUV = CurveUV(input.texcoord);

                // Ekran dışı alanları siyah yap
                if (curvedUV.x < 0.0 || curvedUV.x > 1.0 || curvedUV.y < 0.0 || curvedUV.y > 1.0)
                {
                    return half4(0, 0, 0, 1);
                }

                // 1. Chromatic Aberration
                float2 distFromCenter = curvedUV - 0.5;
                float chromaFactor = length(distFromCenter) * _ChromaOffset;
                
                half r = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, curvedUV + float2(chromaFactor, 0.0)).r;
                half g = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, curvedUV).g;
                half b = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, curvedUV - float2(chromaFactor, 0.0)).b;
                half3 col = half3(r, g, b);

                // 2. Renk Basamaklama (Posterize)
                if (_PosterizeSteps > 1.0)
                {
                    col = floor(col * _PosterizeSteps) / _PosterizeSteps;
                }

                // 3. Hafif Işık Sızması / Glow Bleed
                half3 blurred = (
                    SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, curvedUV + float2(0.002, 0.002)).rgb +
                    SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, curvedUV - float2(0.002, 0.002)).rgb +
                    SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, curvedUV + float2(-0.002, 0.002)).rgb +
                    SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, curvedUV + float2(0.002, -0.002)).rgb
                ) * 0.25;
                col = lerp(col, max(col, blurred), _GlowIntensity);

                // 4. Renk Tonlama (Split-Toning)
                half luminance = dot(col, half3(0.299, 0.587, 0.114));
                half3 gradeColor = lerp(_ShadowTint.rgb, _HighlightTint.rgb, luminance);
                col *= gradeColor;

                // 5. Doygunluk ve Zıtlık Kontrolü
                col = lerp(half3(luminance, luminance, luminance), col, _Saturation);
                col = (col - 0.5) * _Contrast + 0.5;

                // 6. RGB Fosfor Alt-Piksel Maskesi
                float pixelX = curvedUV.x * _ScreenParams.x;
                float maskMod = floor(fmod(pixelX, 3.0));
                half3 mask = half3(1.0, 1.0, 1.0);
                if (maskMod < 0.5) mask = half3(1.0 + _MaskStrength, 1.0 - _MaskStrength, 1.0 - _MaskStrength);
                else if (maskMod < 1.5) mask = half3(1.0 - _MaskStrength, 1.0 + _MaskStrength, 1.0 - _MaskStrength);
                else mask = half3(1.0 - _MaskStrength, 1.0 - _MaskStrength, 1.0 + _MaskStrength);
                col *= mask;

                // 7. Analog Hum-Bar
                float humBar = sin((curvedUV.y * 3.0 - _Time.y * _HumBarSpeed) * 3.14159) * _HumBarIntensity;
                col += humBar;

                // 8. Film Grain
                float grain = (SimpleNoise(curvedUV, _Time.y * 12.0) - 0.5) * _GrainIntensity;
                col += grain;

                // 9. Yatay Scanline Çizgileri
                float scanline = sin(curvedUV.y * _ScanlineCount * 3.14159) * _ScanlineIntensity;
                col -= scanline;

                // 10. Vignette (Köşe Kararması)
                float2 vigUV = curvedUV * (1.0 - curvedUV.yx);
                float vig = vigUV.x * vigUV.y * 15.0;
                vig = saturate(pow(vig, _Vignette));
                col *= vig;

                return half4(saturate(col), 1.0);
            }
            ENDHLSL
        }
    }
}