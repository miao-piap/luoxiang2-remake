Shader "Luo2/ZhuoSlashMask"
{
    // v23-sample: VFX-layer mask for the pink slash lines baked into Zhuo's
    // mid-swing frames. Character art files are untouched; at render time
    // the mask texture (same UV space as the sprite) decides per pixel:
    //   mask.a > 0.75 : replace with mask.rgb (neighbourhood inpaint colour
    //                   for the segment crossing the body)
    //   mask.a > 0.25 : erase (segment outside the body silhouette)
    //   otherwise     : original sprite pixel
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _MaskTex ("Slash Line Mask", 2D) = "black" {}
        _Color ("Tint", Color) = (1,1,1,1)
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
            };

            sampler2D _MainTex;
            sampler2D _MaskTex;
            fixed4 _Color;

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
                fixed4 tex = tex2D(_MainTex, IN.texcoord);
                fixed4 mask = tex2D(_MaskTex, IN.texcoord);
                if (mask.a > 0.75)
                    return fixed4(mask.rgb, 1.0) * IN.color;
                if (mask.a > 0.25)
                    return fixed4(0.0, 0.0, 0.0, 0.0);
                return tex * IN.color;
            }
            ENDCG
        }
    }
    Fallback "Sprites/Default"
}
