Shader "IronDawn/Arrow"
{
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off ZTest Always Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct appdata { float4 vertex : POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 col : COLOR; float2 uv : TEXCOORD0; };
            v2f vert (appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.col = v.color; o.uv = v.uv; return o; }
            fixed4 frag (v2f i) : SV_Target
            {
                // uv.x: ok boyunca (genislik birimi), uv.y: -1..1; uv.x<0 ise ok ucu
                float edge = abs(i.uv.y);
                float3 col = i.col.rgb;
                float a = i.col.a;
                if (i.uv.x >= 0)
                {
                    float chev = frac(i.uv.x * 0.55 + edge * 0.45 - _Time.y * 1.3);
                    col = lerp(col, float3(1, 1, 1), smoothstep(0.55, 0.62, chev) * (1.0 - smoothstep(0.86, 0.93, chev)) * 0.55);
                    a *= smoothstep(0.0, 1.2, i.uv.x);
                }
                float rim = smoothstep(0.66, 0.76, edge);
                col = lerp(col, col * 0.3, rim);
                a *= (1.0 - smoothstep(0.9, 1.0, edge));
                return fixed4(col, a);
            }
            ENDCG
        }
    }
}
