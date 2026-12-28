Shader "IronDawn/River"
{
    Properties { _Noise ("Noise", 2D) = "gray" {} }
    SubShader
    {
        Tags { "Queue"="Geometry+5" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off Cull Off
        Offset -2, -2
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _Noise;
            float _Flat;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert (appdata v)
            {
                v2f o;
                float4 vp = v.vertex; vp.y = lerp(vp.y, min(vp.y, 0.13), _Flat);
                o.pos = UnityObjectToClipPos(vp); o.uv = v.uv; return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                // uv.x: nehir boyunca mesafe, uv.y: -1..1 kiyidan kiyiya
                float t = _Time.y;
                float n = tex2D(_Noise, float2(i.uv.x * 0.22 - t * 0.055, i.uv.y * 0.1 + 0.3)).b;
                float edge = abs(i.uv.y);
                float3 col = float3(0.20, 0.40, 0.58);
                col += (n - 0.5) * 0.12 * saturate(1.0 - edge);
                return fixed4(col, saturate((1.0 - edge) * 2.2) * 0.9);
            }
            ENDCG
        }
    }
}
