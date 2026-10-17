Shader "Custom/WashingMachineWater"
{
    Properties
    {
        _WaterColor("Water Color", Color) = (0.2,0.65,1,0.8)
        _FoamColor("Foam Color", Color) = (1,1,1,1)

        _WaterLevel("Water Level", Range(-1,1)) = -0.1
        _WaveHeight("Wave Height", Range(0,0.2)) = 0.03
        _WaveFrequency("Wave Frequency", Range(1,20)) = 8
        _WaveSpeed("Wave Speed", Range(0,10)) = 2

        _RotationSpeed("Rotation Speed", Range(-5,5)) = 1

        _FoamWidth("Foam Width", Range(0,0.1)) = 0.02

        _BubbleAmount("Bubble Amount", Range(0,1)) = 0.4
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline"="UniversalPipeline"
            "RenderType"="Transparent"
            "Queue"="Transparent"
        }

        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            Name "Forward"

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            float4 _WaterColor;
            float4 _FoamColor;

            float _WaterLevel;
            float _WaveHeight;
            float _WaveFrequency;
            float _WaveSpeed;
            float _RotationSpeed;
            float _FoamWidth;
            float _BubbleAmount;

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                return OUT;
            }

            float hash(float2 p)
            {
                return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 uv = IN.uv;

                //-----------------------------------
                // Dönme
                //-----------------------------------

                float2 center = float2(0.5,0.5);

                float2 p = uv-center;

                float a = _Time.y * _RotationSpeed;

                float s = sin(a);
                float c = cos(a);

                p=float2(
                    p.x*c-p.y*s,
                    p.x*s+p.y*c
                );

                uv=p+center;

                //-----------------------------------
                // Dalga
                //-----------------------------------

                float wave =
                    sin(uv.x*_WaveFrequency + _Time.y*_WaveSpeed)
                    * _WaveHeight;

                float surface = 0.5 + _WaterLevel + wave;

                //-----------------------------------
                // Daire maskesi
                //-----------------------------------

                float2 d = IN.uv-0.5;

                float circle = step(length(d),0.5);

                //-----------------------------------
                // Su
                //-----------------------------------

                float water = step(uv.y,surface);

                //-----------------------------------
                // Köpük
                //-----------------------------------

                float foam =
                    smoothstep(surface,
                               surface-_FoamWidth,
                               uv.y);

                //-----------------------------------
                // Baloncuklar
                //-----------------------------------

                float bubbles=0;

                if(water>0)
                {
                    float2 cell=floor(uv*18);

                    float r=hash(cell);

                    float by=frac(r+_Time.y*0.2);

                    float2 bp=float2(
                        frac(r*7.3),
                        by
                    );

                    float dist=distance(frac(uv*18),bp);

                    bubbles=
                        smoothstep(
                            0.12,
                            0.02,
                            dist
                        )*_BubbleAmount;
                }

                float4 col=_WaterColor;

                col.rgb=lerp(col.rgb,_FoamColor.rgb,foam);

                col.rgb+=bubbles;

                col.a*=water*circle;

                return col;
            }

            ENDHLSL
        }
    }
}