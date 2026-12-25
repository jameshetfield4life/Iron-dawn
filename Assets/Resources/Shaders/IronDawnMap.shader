Shader "IronDawn/Map"
{
    Properties
    {
        _IdTex ("Id", 2D) = "black" {}
        _Pal ("Palette", 2D) = "white" {}
        _TexSize ("TexSize", Vector) = (1417,1320,0,0)
        _Sel ("Selected", Float) = 0
        _Hover ("Hover", Float) = 0
        _BorderW ("BorderW", Float) = 1
        _WaterCol ("Water", Color) = (0.13,0.27,0.42,1)
        _ShoreCol ("Shore", Color) = (0.22,0.42,0.58,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _IdTex;
            sampler2D _Pal;
            float4 _TexSize;
            float _Sel, _Hover, _BorderW;
            float4 _WaterCol, _ShoreCol;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 nrm : TEXCOORD1; float h : TEXCOORD2; float3 wp : TEXCOORD3; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.nrm = UnityObjectToWorldNormal(v.normal);
                o.h = v.vertex.y;
                o.wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            float idAt(float2 uv)
            {
                float4 t = tex2Dlod(_IdTex, float4(uv, 0, 0));
                return floor(t.r * 255.0 + 0.5) + floor(t.g * 255.0 + 0.5) * 256.0;
            }
            float4 palAt(float id, float row) { return tex2Dlod(_Pal, float4((id + 0.5) / 1024.0, (row + 0.5) / 4.0, 0, 0)); }
            float landAt(float nid) { return (nid > 0.5 && palAt(nid, 3).r < 0.5) ? 1.0 : 0.0; }
            float hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float vnoise(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(hash(i), hash(i + float2(1,0)), f.x), lerp(hash(i + float2(0,1)), hash(i + float2(1,1)), f.x), f.y);
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 uv = i.uv;
                float2 t = 1.0 / _TexSize.xy;
                float id = idAt(uv);
                float3 sun = normalize(float3(-0.45, 0.85, -0.35));
                float3 n = normalize(i.nrm);
                float ndl = saturate(dot(n, sun));
                float light = 0.62 + 0.55 * ndl;

                if (landAt(id) < 0.5)
                {
                    // deniz
                    float shore = 0.0;
                    float2 offs[8] = { float2(1,0), float2(-1,0), float2(0,1), float2(0,-1), float2(1,1), float2(-1,1), float2(1,-1), float2(-1,-1) };
                    for (int k = 0; k < 8; k++)
                    {
                        if (landAt(idAt(uv + offs[k] * t * 3.0)) > 0.5) shore += 0.125;
                        if (landAt(idAt(uv + offs[k] * t * 7.0)) > 0.5) shore += 0.05;
                    }
                    float w = vnoise(i.wp.xz * 0.9 + _Time.y * 0.25) * 0.5 + vnoise(i.wp.xz * 2.3 - _Time.y * 0.18) * 0.5;
                    float3 c = lerp(_WaterCol.rgb, _ShoreCol.rgb, saturate(shore));
                    c *= 0.9 + 0.18 * w;
                    if (id > 0.5)
                    {
                        // deniz bolgesi: soluk sinir ve secim
                        float ze = 0.0;
                        float2 z4[4] = { float2(1,0), float2(-1,0), float2(0,1), float2(0,-1) };
                        for (int k = 0; k < 4; k++) { float nid = idAt(uv + z4[k] * t * _BorderW); if (nid != id && nid > 0.5 && landAt(nid) < 0.5) ze = 1.0; }
                        c = lerp(c, float3(0.55, 0.72, 0.85), ze * 0.22);
                        if (abs(id - _Sel) < 0.5) c = lerp(c, float3(1,1,1), 0.18);
                        if (abs(id - _Hover) < 0.5) c = lerp(c, float3(1,1,1), 0.08);
                    }
                    return fixed4(c, 1);
                }

                float4 fill = palAt(id, 0);
                float3 col = fill.rgb;
                float4 occ = palAt(id, 2);
                float2 px = uv * _TexSize.xy;
                if (occ.a > 0.5 && frac((px.x + px.y) / 9.0) < 0.4) col = lerp(col, occ.rgb, 0.85);

                // detay dokusu
                float d = vnoise(px * 0.18) * 0.6 + vnoise(px * 0.05) * 0.4;
                col *= 0.9 + 0.2 * d;

                // dag tonlamasi
                float hh = saturate((i.h - 0.3) / 2.0);
                col = lerp(col, col * 0.7 + float3(0.25, 0.25, 0.25), hh * 0.35);

                // sinirlar
                float bw = _BorderW;
                float edge = 0.0, country = 0.0;
                float oc = palAt(id, 1).r;
                float2 o4[4] = { float2(1,0), float2(-1,0), float2(0,1), float2(0,-1) };
                for (int k = 0; k < 4; k++)
                {
                    float nid = idAt(uv + o4[k] * t * bw);
                    if (nid != id)
                    {
                        edge = 1.0;
                        if (landAt(nid) > 0.5) { if (abs(palAt(nid, 1).r - oc) > 0.001) country = 1.0; }
                        else country = max(country, 0.6);
                    }
                    float nid2 = idAt(uv + o4[k] * t * bw * 2.2);
                    if (nid2 != id && landAt(nid2) > 0.5 && abs(palAt(nid2, 1).r - oc) > 0.001) country = max(country, 0.8);
                }
                col *= light;
                col = lerp(col, col * 0.55, edge * 0.55);
                col = lerp(col, float3(0.05, 0.05, 0.07), country * 0.75);

                // secim
                if (abs(id - _Sel) < 0.5 && _Sel > 0.5)
                {
                    float pulse = 0.5 + 0.5 * sin(_Time.y * 4.0);
                    col = lerp(col, float3(1,1,1), 0.22 + 0.12 * pulse);
                    if (edge > 0.5) col = float3(1.0, 0.85, 0.3);
                }
                if (abs(id - _Hover) < 0.5 && _Hover > 0.5) col = lerp(col, float3(1,1,1), 0.12);
                return fixed4(col, 1);
            }
            ENDCG
        }
    }
    Fallback "Diffuse"
}
