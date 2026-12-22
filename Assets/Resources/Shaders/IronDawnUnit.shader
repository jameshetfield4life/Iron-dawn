Shader "IronDawn/Unit"
{
    Properties { _Tint ("Tint", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            fixed4 _Tint;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; fixed4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; float3 nrm : TEXCOORD0; fixed4 col : COLOR; };
            v2f vert (appdata v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.nrm = UnityObjectToWorldNormal(v.normal);
                o.col = v.color;
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float3 n = normalize(i.nrm);
                float3 sun = normalize(float3(-0.45, 0.85, -0.35));
                float l = 0.55 + 0.6 * saturate(dot(n, sun));
                fixed3 c = i.col.a > 0.5 ? i.col.rgb * _Tint.rgb : i.col.rgb;
                return fixed4(c * l, 1);
            }
            ENDCG
        }
    }
}
