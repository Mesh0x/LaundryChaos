Shader "Custom/SpriteOutline"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [MaterialToggle] PixelSnap ("Pixel snap", Float) = 0
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)

        // Outline Özellikleri
        _OutlineColor ("Outline Color", Color) = (1, 1, 0, 1) // Parlama Rengi
        _OutlineSize ("Outline Size (Pixels)", Range(0, 10)) = 0 // 0 iken kapalı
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
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #pragma multi_compile _ PIXELSNAP_ON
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

            fixed4 _Color;
            fixed4 _OutlineColor;
            float _OutlineSize;
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                OUT.vertex = UnityObjectToClipPos(IN.vertex);
                OUT.texcoord = IN.texcoord;
                OUT.color = IN.color * _Color;
                #ifdef PIXELSNAP_ON
                OUT.vertex = UnityPixelSnap (OUT.vertex);
                #endif

                return OUT;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, IN.texcoord) * IN.color;

                // Eğer piksel zaten doluysa sprite'ın kendi rengini göster
                if (c.a > 0.1 || _OutlineSize <= 0)
                {
                    c.rgb *= c.a;
                    return c;
                }

                // 4 yönde komşu pikselleri kontrol et (Piksel bazlı örnekleme)
                float2 up = float2(0, _MainTex_TexelSize.y * _OutlineSize);
                float2 down = float2(0, -_MainTex_TexelSize.y * _OutlineSize);
                float2 right = float2(_MainTex_TexelSize.x * _OutlineSize, 0);
                float2 left = float2(-_MainTex_TexelSize.x * _OutlineSize, 0);

                float alphaSum = tex2D(_MainTex, IN.texcoord + up).a +
                                 tex2D(_MainTex, IN.texcoord + down).a +
                                 tex2D(_MainTex, IN.texcoord + right).a +
                                 tex2D(_MainTex, IN.texcoord + left).a;

                // Komşularda dolu piksel varsa outline rengini bas
                if (alphaSum > 0.0)
                {
                    fixed4 outline = _OutlineColor;
                    outline.rgb *= outline.a;
                    return outline;
                }

                return fixed4(0, 0, 0, 0);
            }
            ENDCG
        }
    }
}