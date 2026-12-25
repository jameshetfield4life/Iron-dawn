Shader "IronDawn/Flag"
{
    Properties { _MainTex ("Flag", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float l : TEXCOORD1; };
            v2f vert (appdata v)
            {
                v2f o;
                float ph = v.uv.x * 6.0 - _Time.y * 5.0;
                v.vertex.z += sin(ph) * 0.09 * v.uv.x;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.l = 1.0 + cos(ph) * 0.18 * v.uv.x;
                return o;
            }
            fixed4 frag (v2f i) : SV_Target { return fixed4(tex2D(_MainTex, i.uv).rgb * i.l, 1); }
            ENDCG
        }
    }
}
