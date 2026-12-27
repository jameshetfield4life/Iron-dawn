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
                float n = tex2D(_Noise, float2(i.uv.x * 0.45 - t * 0.22, i.uv.y * 0.12 + 0.3)).b;
                float n2 = tex2D(_Noise, float2(i.uv.x * 0.9 - t * 0.5, i.uv.y * 0.2)).b;
                float edge = abs(i.uv.y);
                float3 col = lerp(float3(0.24, 0.50, 0.70), float3(0.12, 0.33, 0.55), saturate(1.0 - edge * 1.4));
                float streak = smoothstep(0.56, 0.72, n * 0.6 + n2 * 0.4) * saturate(1.0 - edge);
                col = lerp(col, float3(0.72, 0.88, 0.98), streak * 0.8);
                return fixed4(col, saturate((1.0 - edge) * 3.0) * 0.95);
            }
            ENDCG
        }
    }
}
