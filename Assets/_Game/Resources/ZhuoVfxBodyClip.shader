Shader "Luo2/ZhuoVfxBodyClip"
{
    // v24-sample: clip Zhuo VFX layer around the body ellipse so arc
    // segments never cross the torso/waist. Character pixels untouched.
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _BodyEllipse ("Body Ellipse cx cy rx ry", Vector) = (0,0,0.01,0.01)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "CanUseSpriteAtlas"="True" }
        Cull Off Lighting Off ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct appdata_t { float4 vertex:POSITION; float4 color:COLOR; float2 texcoord:TEXCOORD0; };
            struct v2f { float4 vertex:SV_POSITION; fixed4 color:COLOR; float2 texcoord:TEXCOORD0; float2 world:TEXCOORD1; };
            sampler2D _MainTex; fixed4 _Color; float4 _BodyEllipse;
            v2f vert(appdata_t IN)
            {
                v2f OUT;
                OUT.vertex = UnityObjectToClipPos(IN.vertex);
                OUT.texcoord = IN.texcoord;
                OUT.color = IN.color * _Color;
                OUT.world = mul(unity_ObjectToWorld, IN.vertex).xy;
                return OUT;
            }
            fixed4 frag(v2f IN) : SV_Target
            {
                float2 d = (IN.world - _BodyEllipse.xy) / max(_BodyEllipse.zw, 0.01);
                if (dot(d, d) < 1.0) discard;
                return tex2D(_MainTex, IN.texcoord) * IN.color;
            }
            ENDCG
        }
    }
    Fallback "Sprites/Default"
}
