Shader "Luo2/VfxEnergyScroll"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _Intensity ("Glow Intensity", Range(0.5, 3.0)) = 1.45
        _ScrollSpeed ("UV Scroll Speed", Vector) = (1.6, 0.0, 0.0, 0.0)
        _PulseFreq ("Pulse Frequency", Range(0.0, 18.0)) = 6.0
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
            "CanUseSpriteAtlas" = "True"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha One

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata_t
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            float _Intensity;
            float4 _ScrollSpeed;
            float _PulseFreq;

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                OUT.vertex = UnityObjectToClipPos(IN.vertex);
                OUT.texcoord = TRANSFORM_TEX(IN.texcoord, _MainTex);
                OUT.color = IN.color * _Color;
                return OUT;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                float t = fmod(_Time.y, 120.0);
                float2 scrolled = IN.texcoord + _ScrollSpeed.xy * t;
                fixed4 tex = tex2D(_MainTex, IN.texcoord);
                float streak = 0.72 + 0.28 * sin((scrolled.x * 6.28318) + sin(scrolled.y * 12.0));
                float pulse = 0.88 + 0.12 * sin(t * _PulseFreq);
                // Soft edge mask avoids hard quad borders
                float ex = smoothstep(0.0, 0.06, IN.texcoord.x) * (1.0 - smoothstep(0.94, 1.0, IN.texcoord.x));
                float ey = smoothstep(0.0, 0.08, IN.texcoord.y) * (1.0 - smoothstep(0.92, 1.0, IN.texcoord.y));
                fixed4 c = tex * IN.color;
                c.rgb *= _Intensity * streak * pulse;
                c.a *= ex * ey;
                return c;
            }
            ENDCG
        }
    }
    Fallback "Sprites/Default"
}
