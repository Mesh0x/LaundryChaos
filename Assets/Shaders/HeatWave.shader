Shader "Custom/2D_HeatWave"
{
    Properties
    {
        _MainTex ("Base Texture", 2D) = "white" {}
        _Distortion ("Distortion Strength", Range(0, 0.05)) = 0.015
        _Speed ("Wave Speed", Float) = 4.0
        _Frequency ("Wave Frequency", Float) = 15.0
        _HeatTint ("Heat Color Tint", Color) = (1, 0.6, 0.3, 0.2)
    }

    SubShader
    {
        Tags { "Queue"="Transparent+1" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS   : POSITION;
                float2 uv           : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS  : SV_POSITION;
                float2 uv           : TEXCOORD0;
                float4 screenPos    : TEXCOORD1;
            };

            TEXTURE2D(_CameraOpaqueTexture);
            SAMPLER(sampler_CameraOpaqueTexture);

            CBUFFER_START(UnityPerMaterial)
                float _Distortion;
                float _Speed;
                float _Frequency;
                float4 _HeatTint;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                OUT.screenPos = ComputeScreenPos(OUT.positionHCS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 screenUV = IN.screenPos.xy / IN.screenPos.w;

                // Y ekseninde yukarı doğru akan sinüs dalgası
                float wave = sin((IN.uv.y * _Frequency) - (_Time.y * _Speed));
                
                // Üst ve alt kenarları yumuşat (kenarlarda kırılma 0 olsun)
                float edgeMask = sin(IN.uv.y * 3.14159) * sin(IN.uv.x * 3.14159);
                
                // Ekran UV'sini yatayda saptır
                screenUV.x += wave * _Distortion * edgeMask;

                half4 sceneColor = SAMPLE_TEXTURE2D(_CameraOpaqueTexture, sampler_CameraOpaqueTexture, screenUV);

                // Hafif sıcak turuncu/kırmızı ışıma ekle
                half4 finalColor = lerp(sceneColor, sceneColor + _HeatTint, edgeMask * 0.4);
                return finalColor;
            }
            ENDHLSL
        }
    }
}