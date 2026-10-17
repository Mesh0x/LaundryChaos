Shader "Universal Render Pipeline/2D/Sprite-DirtyStains"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [PerRendererData] _BurnAmount ("Leke Miktari", Range(0, 1)) = 0.5
        _StainScale ("Leke Sikligi", Float) = 8.0
        _StainColor ("Leke Rengi", Color) = (0.15, 0.08, 0.02, 1) // Koyu zift / çamur
    }

    SubShader
    {
        Tags 
        { 
            "Queue"="Transparent" 
            "IgnoreProjector"="True" 
            "RenderType"="Transparent" 
            "PreviewType"="Plane" 
            "CanUseSpriteAtlas"="True"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex   : SV_POSITION;
                fixed4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                float2 localPos : TEXCOORD1; // UV yerine objenin kendi geometrisi
            };

            sampler2D _MainTex;
            fixed4 _Color;
            float _BurnAmount;
            float _StainScale;
            fixed4 _StainColor;

            // Keskin ve belirgin noise fonksiyonu
            float Hash(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float SmoothNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);

                float a = Hash(i);
                float b = Hash(i + float2(1.0, 0.0));
                float c = Hash(i + float2(0.0, 1.0));
                float d = Hash(i + float2(1.0, 1.0));

                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                OUT.vertex = UnityObjectToClipPos(IN.vertex);
                OUT.texcoord = IN.texcoord;
                OUT.color = IN.color * _Color;
                OUT.localPos = IN.vertex.xy; // UV'ye bağımlılığı kırar
                return OUT;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                fixed4 mainColor = tex2D(_MainTex, IN.texcoord) * IN.color;

                // Boş piksellere leke basma
                if (mainColor.a < 0.05) return fixed4(0, 0, 0, 0);

                // 2 Katmanlı Leke Deseni (Organik damla ve çamur sıçraması)
                float2 coord = IN.localPos * _StainScale;
                float n = SmoothNoise(coord) * 0.7 + SmoothNoise(coord * 2.5) * 0.3;

                // Belirginlik eşiği: _BurnAmount arttıkça leke alanı genişler
                // step/smoothstep ile lekeleri jilet gibi netleştiriyoruz
                float cutoff = 1.0 - _BurnAmount;
                float stainMask = smoothstep(cutoff - 0.08, cutoff + 0.08, n);

                // Multiply + Overlay mantığı: Leke dokusu kumaşın kıvrımlarıyla bütünleşir
                float3 stainedColor = mainColor.rgb * _StainColor.rgb * 1.5;
                float3 finalRgb = lerp(mainColor.rgb, stainedColor, stainMask);

                return fixed4(finalRgb, mainColor.a);
            }
            ENDCG
        }
    }
    Fallback "Sprites/Default"
}