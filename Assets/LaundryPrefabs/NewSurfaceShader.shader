Shader "Universal Render Pipeline/2D/Sprite-DirtyStains"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [PerRendererData] _BurnAmount ("Kirlilik / Pislik Miktari", Range(0, 1)) = 0.5
        _StainScale ("Leke Sikligi (Detay)", Float) = 25.0
        
        [Header(Camur Lekesi)]
        _StainColor ("Leke / Camur Rengi", Color) = (0.22, 0.13, 0.05, 1)

        [Header(Yesil Kuf ve Cim Lekesi)]
        _GreenStainColor ("Yesil Leke Rengi", Color) = (0.16, 0.35, 0.08, 1)
        _GreenRatio ("Yesil Leke Orani", Range(0, 1)) = 0.45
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
            #pragma target 2.0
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
            };

            sampler2D _MainTex;
            fixed4 _Color;
            float _BurnAmount;
            float _StainScale;
            fixed4 _StainColor;
            fixed4 _GreenStainColor;
            float _GreenRatio;

            float Hash(float2 p)
            {
                float3 p3 = frac(float3(p.xyx) * 0.1031);
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.x + p3.y) * p3.z);
            }

            // Sert, parçalı Noise (Bulanıklaşmayı önler)
            float CellularNoise(float2 st)
            {
                float2 i = floor(st);
                float2 f = frac(st);

                float minDist = 1.0;
                for (int y = -1; y <= 1; y++)
                {
                    for (int x = -1; x <= 1; x++)
                    {
                        float2 neighbor = float2(x, y);
                        float2 pointPos = float2(Hash(i + neighbor), Hash(i + neighbor + 15.7));
                        float2 diff = neighbor + pointPos - f;
                        float dist = length(diff);
                        minDist = min(minDist, dist);
                    }
                }
                return minDist;
            }

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                OUT.vertex = UnityObjectToClipPos(IN.vertex);
                OUT.texcoord = IN.texcoord;
                OUT.color = IN.color * _Color;
                return OUT;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                fixed4 mainColor = tex2D(_MainTex, IN.texcoord) * IN.color;

                if (mainColor.a < 0.05) return mainColor;

                // 1. Hücresel/Damla Leke Haritası
                float dist = CellularNoise(IN.texcoord * _StainScale);

                // Keskin Eşik: Smoothstep yerine doğrudan sert sınır (bulanıklık kalmaz)
                float stainThreshold = _BurnAmount * 0.7;
                float stainMask = step(dist, stainThreshold);

                // 2. Yeşil mi Çamur mu? (Yine sert sınırla ayrılır)
                float greenRoll = Hash(floor(IN.texcoord * _StainScale));
                float isGreen = step(1.0 - _GreenRatio, greenRoll);

                // Leke rengi (Yeşil veya Çamur)
                float3 stainRgb = lerp(_StainColor.rgb, _GreenStainColor.rgb, isGreen);

                // Kıyafeti bulanıklaştırmadan, sadece lekenin düştüğü pikselleri boya
                float3 finalRgb = lerp(mainColor.rgb, stainRgb, stainMask);

                return fixed4(finalRgb, mainColor.a);
            }
            ENDCG
        }
    }
    Fallback "Sprites/Default"
}