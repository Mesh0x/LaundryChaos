Shader "Custom/WashingFoamShader"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        _BubbleBaseColor ("Base Inner Color", Color) = (0.85, 0.95, 1.0, 0.12)
        _PinkShineColor ("Pink Shine", Color) = (1.0, 0.35, 0.75, 0.95)
        _BlueShineColor ("Cyan Blue Shine", Color) = (0.2, 0.85, 1.0, 0.95)
        _SpillSpeed ("Spill Speed", Float) = 2.0
        _Density ("Bubble Scale (Lower = Bigger)", Float) = 5.5
        _BurstRadius ("Burst Distance", Float) = 0.49
        _RimThickness ("Rim Thickness", Range(0.01, 0.2)) = 0.08
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        LOD 100
        Cull Off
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
                float4 vertex : POSITION;
                float2 texcoord : TEXCOORD0;
                float4 color : COLOR;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 texcoord : TEXCOORD0;
                fixed4 color : COLOR;
            };

            sampler2D _MainTex;
            fixed4 _BubbleBaseColor;
            fixed4 _PinkShineColor;
            fixed4 _BlueShineColor;
            float _SpillSpeed;
            float _Density;
            float _BurstRadius;
            float _RimThickness;

            v2f vert (appdata_t v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.texcoord = v.texcoord;
                o.color = v.color;
                return o;
            }

            float2 Hash2(float2 p)
            {
                p = float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3)));
                return frac(sin(p) * 43758.5453123);
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 uv = i.texcoord;
                float2 centerOffset = uv - float2(0.5, 0.5);
                float distFromCenter = length(centerOffset);
                float angle = atan2(centerOffset.y, centerOffset.x);

                // Kapaktan radyal dışarı taşma akışı
                float radialMotion = _Time.y * _SpillSpeed;
                float wave = sin(angle * 5.0 + radialMotion) * 0.03;
                float2 outwardDir = normalize(centerOffset + float2(1e-5, 1e-5));
                float2 movingUV = uv - outwardDir * (radialMotion * 0.12) + wave;

                // Büyük baloncuklar için ölçekleme
                float2 scaledUV = movingUV * _Density;
                float2 g = floor(scaledUV);
                float2 f = frac(scaledUV);

                float minDist = 1.0;
                float2 minPoint = float2(0, 0);

                for (int y = -1; y <= 1; y++)
                {
                    for (int x = -1; x <= 1; x++)
                    {
                        float2 neighbor = float2(x, y);
                        float2 randPoint = Hash2(g + neighbor);
                        float2 diff = neighbor + randPoint - f;
                        float dist = length(diff);

                        if (dist < minDist)
                        {
                            minDist = dist;
                            minPoint = diff;
                        }
                    }
                }

                // Dış sınır yarıçapı
                float bubbleRadius = 0.38;

                // Belirgin karikatürize kenar çizgisi
                float bubbleRim = smoothstep(bubbleRadius, bubbleRadius - _RimThickness, minDist) 
                                - smoothstep(bubbleRadius - _RimThickness, bubbleRadius - (_RimThickness * 2.0), minDist);
                
                // İç kısım: Neredeyse tamamen şeffaf (hafif camsı ton)
                float bubbleInner = smoothstep(bubbleRadius, 0.05, minDist);
                float isInside = smoothstep(bubbleRadius + 0.02, bubbleRadius, minDist);

                // Pembe - Mavi yansıma
                float colorGradient = sin(angle + _Time.y * 2.0) * 0.5 + 0.5;
                fixed4 cartoonShine = lerp(_PinkShineColor, _BlueShineColor, colorGradient);

                // Kenarlar canlı renkli, orta kısım şeffaf
                fixed4 resultCol = lerp(_BubbleBaseColor, cartoonShine, saturate(bubbleRim * 1.4));

                // İki adet camsı parlama noktası (büyük ve küçük nokta)
                float2 dotPos1 = minPoint + float2(0.12, 0.12);
                float dot1 = smoothstep(0.09, 0.03, length(dotPos1));

                float2 dotPos2 = minPoint + float2(0.16, 0.05);
                float dot2 = smoothstep(0.05, 0.02, length(dotPos2));

                float highlights = saturate(dot1 + dot2 * 0.7);
                resultCol += fixed4(highlights, highlights, highlights, highlights);

                // Kapaktan dışarı saçılma maskesi
                float coreCutout = smoothstep(0.04, 0.14, distFromCenter);
                float outerFade = smoothstep(_BurstRadius, _BurstRadius - 0.14, distFromCenter);
                float spillMask = coreCutout * outerFade;

                // Opaklık dengesi: Kenarlar belirgin, içler saydam
                float shapeAlpha = (bubbleRim * 0.95) + (bubbleInner * _BubbleBaseColor.a) + highlights;
                resultCol.a = saturate(shapeAlpha) * isInside * spillMask * i.color.a;

                return resultCol;
            }
            ENDCG
        }
    }
}