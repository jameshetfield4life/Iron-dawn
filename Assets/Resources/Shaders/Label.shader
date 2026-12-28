Shader "IronDawn/Label"
{
    Properties { _MainTex ("Font", 2D) = "white" {} _Alpha ("Alpha", Float) = 1 }
    SubShader
    {
        Tags { "Queue"="Transparent+5" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off ZTest Always Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _Alpha;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert (appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; return o; }
            fixed4 frag (v2f i) : SV_Target
            {
                float a = tex2D(_MainTex, i.uv).a;
                // koyu hale: her haritada okunur
                float2 d = _MainTex_TexelSize.xy * 2.0;
                float o = tex2D(_MainTex, i.uv + float2(d.x, 0)).a;
                o = max(o, tex2D(_MainTex, i.uv - float2(d.x, 0)).a);
                o = max(o, tex2D(_MainTex, i.uv + float2(0, d.y)).a);
                o = max(o, tex2D(_MainTex, i.uv - float2(0, d.y)).a);
                o = max(o, tex2D(_MainTex, i.uv + d * 0.7).a);
                o = max(o, tex2D(_MainTex, i.uv - d * 0.7).a);
                float3 col = lerp(float3(0.06, 0.06, 0.07), float3(0.96, 0.93, 0.84), a);
                return fixed4(col, max(a, o * 0.6) * _Alpha);
            }
            ENDCG
        }
    }
}
