Shader "UI/LiveFrostedGlass"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _TintColor ("Tint Color (Koyuluk & Alpha)", Color) = (0.05, 0.05, 0.05, 0.65)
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
        ZWrite Off
        ZTest [unity_GUIZTestMode]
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
                float4 screenPos: TEXCOORD0;
                float2 uv       : TEXCOORD1;
                fixed4 color    : COLOR;
            };

            sampler2D _MainTex;
            sampler2D _LiveBlurTex;
            fixed4 _TintColor;

            v2f vert(appdata_t v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.screenPos = ComputeScreenPos(o.vertex);
                o.uv = v.texcoord;
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 screenUV = i.screenPos.xy / i.screenPos.w;

                // Render Feature'dan gelen canlı blurlu sahne
                half3 blurScene = tex2D(_LiveBlurTex, screenUV).rgb;

                // UI Image'ın kendi maskesini/şeffaflığını al (örn. köşeleri yuvarlatılmış sprite kullanıyorsan)
                fixed4 uiTex = tex2D(_MainTex, i.uv);

                // Panelin koyuluk rengiyle harmanla
                half4 tint = _TintColor * i.color;
                half3 finalRGB = lerp(blurScene, tint.rgb, tint.a);

                return half4(finalRGB, tint.a * uiTex.a);
            }
            ENDCG
        }
    }
}