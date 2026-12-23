Shader "Luo2/ArcClip"
{
    // v29: slash-arc volume collision. The arc is cut at a world-space
    // vertical plane (_ClipX) placed on the first enemy body/shield face
    // in the swing direction, so a hit arc ends at the shield and never
    // passes through the enemy. _ClipDir = +1 cuts worldX > _ClipX,
    // -1 cuts worldX < _ClipX, 0 disables clipping (whiff = full arc).
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [PerRendererData] _ClipX ("Clip Plane World X", Float) = 0
        [PerRendererData] _ClipDir ("Clip Direction", Float) = 0
        [PerRendererData] _ClipFeather ("Clip Feather World Units", Float) = 0.015
        [PerRendererData] _ClipYMin ("Clip Band Y Min (world)", Float) = -999
        [PerRendererData] _ClipYMax ("Clip Band Y Max (world)", Float) = 999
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
                float4 color : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                float worldX : TEXCOORD1;
                float worldY : TEXCOORD2;
            };

            sampler2D _MainTex;
            fixed4 _Color;
            float _ClipX;
            float _ClipDir;
            float _ClipFeather;
            float _ClipYMin;
            float _ClipYMax;

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                OUT.vertex = UnityObjectToClipPos(IN.vertex);
                OUT.texcoord = IN.texcoord;
                OUT.color = IN.color * _Color;
                float4 wp = mul(unity_ObjectToWorld, IN.vertex);
                OUT.worldX = wp.x;
                OUT.worldY = wp.y;
                return OUT;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                // Signed distance past the contact plane; >0 is inside /
                // behind the enemy and must not render. _ClipFeather
                // (default 0.015u, Zhuo定版unchanged) fades the arc out
                // approaching the plane; Luo v40 uses 0.12u so the thick
                // wedge truncates with a soft dissipating edge at the
                // shield instead of a hard vertical cut (QC v39).
                float past = (IN.worldX - _ClipX) * _ClipDir;
                if (_ClipDir != 0.0 && past > 0.01) discard;
                fixed4 c = tex2D(_MainTex, IN.texcoord) * IN.color;
                if (_ClipDir != 0.0)
                {
                    // v40: outside the shield height band the feather
                    // widens so flame above/below the shield dissipates
                    // instead of showing a vertical cut in mid-air.
                    float outside = max(0.0, max(IN.worldY - _ClipYMax,
                                                 _ClipYMin - IN.worldY));
                    float feather = _ClipFeather * (1.0 + outside * 12.0);
                    c.a *= 1.0 - smoothstep(-feather, 0.01, past);
                }
                return c;
            }
            ENDCG
        }
    }
    Fallback "Sprites/Default"
}
