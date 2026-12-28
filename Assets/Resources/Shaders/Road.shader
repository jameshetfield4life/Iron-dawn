Shader "IronDawn/Road"
{
    SubShader
    {
        Tags { "Queue"="Geometry+4" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off Cull Off
        Offset -2, -2
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Flat;
            struct appdata { float4 vertex : POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 col : COLOR; float2 uv : TEXCOORD0; };
            v2f vert (appdata v)
            {
                v2f o;
                float4 vp = v.vertex; vp.y = lerp(vp.y, min(vp.y, 0.12), _Flat);
                o.pos = UnityObjectToClipPos(vp); o.col = v.color; o.uv = v.uv; return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 c = i.col;
                float edge = abs(i.uv.y);
                if (c.r < 0.3)
                {
                    // demiryolu: iki ray ve traversler
                    float tie = step(frac(i.uv.x * 0.9), 0.4);
                    float steel = step(0.35, edge) * step(edge, 0.62);
                    c.a *= max(steel, tie * step(edge, 0.9));
                }
                else c.a *= saturate((1.0 - edge) * 2.5);
                return c;
            }
            ENDCG
        }
    }
}
