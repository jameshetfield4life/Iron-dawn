Shader "IronDawn/Map"
{
    Properties
    {
        _IdTex ("Id", 2D) = "black" {}
        _Pal ("Palette", 2D) = "white" {}
        _TexSize ("TexSize", Vector) = (3496,2568,0,0)
        _Terr ("Terrain", 2D) = "gray" {}
        _Coast ("Coast", 2D) = "black" {}
        _Noise ("Noise", 2D) = "gray" {}
        _Sel ("Selected", Float) = 0
        _Hover ("Hover", Float) = 0
        _BorderW ("BorderW", Float) = 1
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
            sampler2D _Terr, _Coast, _Noise;
            float4 _TexSize;
            float _Sel, _Hover, _BorderW, _Flat, _Snow, _Clouds;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 nrm : TEXCOORD1; float h : TEXCOORD2; float3 wp : TEXCOORD3; };

            v2f vert (appdata v)
            {
                v2f o;
                float4 vp = v.vertex; vp.y = lerp(vp.y, min(vp.y, 0.1), _Flat);
                o.pos = UnityObjectToClipPos(vp);
                o.uv = v.uv;
                o.nrm = UnityObjectToWorldNormal(v.normal);
                o.h = v.vertex.y;
                o.wp = mul(unity_ObjectToWorld, vp).xyz;
                return o;
            }

            float idAt(float2 uv)
            {
                float4 t = tex2Dlod(_IdTex, float4(uv, 0, 0));
                return floor(t.r * 255.0 + 0.5) + floor(t.g * 255.0 + 0.5) * 256.0;
            }
            float4 palAt(float id, float row) { return tex2Dlod(_Pal, float4((id + 0.5) / 1024.0, (row + 0.5) / 4.0, 0, 0)); }
            float landAt(float nid) { return (nid > 0.5 && palAt(nid, 3).r < 0.5) ? 1.0 : 0.0; }
            fixed4 frag (v2f i) : SV_Target
            {
                float2 uv = i.uv;
                float2 t = 1.0 / _TexSize.xy;
                float id = idAt(uv);
                float3 sun = normalize(float3(-0.45, 0.85, -0.35));
                float3 n = normalize(i.nrm);
                float ndl = saturate(dot(n, sun));
                float light = 0.62 + 0.55 * ndl;

                float2 wp = i.wp.xz;
                float camDist = distance(_WorldSpaceCameraPos, i.wp);
                float nearF = saturate(1.0 - (camDist - 20.0) / 110.0);
                // dokular dongu ve dallardan once okunur (mip secimi icin)
                float3 sat = tex2D(_Terr, uv).rgb;
                float depth = tex2D(_Coast, uv).r;
                float4 n1 = tex2D(_Noise, wp * 0.045 + float2(_Time.y * 0.006, _Time.y * 0.004));
                float4 n2 = tex2D(_Noise, wp * 0.13 - float2(_Time.y * 0.009, -_Time.y * 0.012));
                float4 dBig = tex2D(_Noise, wp * 0.03);
                float4 dMid = tex2D(_Noise, wp * 0.17);
                float4 dFine = tex2D(_Noise, wp * 0.9);

                if (landAt(id) < 0.5)
                {
                    // deniz: derinlige gore renk, hareketli dalgalar, gunes parlamasi, kiyi kopugu
                    float shore = 0.0;
                    float2 offs[8] = { float2(1,0), float2(-1,0), float2(0,1), float2(0,-1), float2(1,1), float2(-1,1), float2(1,-1), float2(-1,-1) };
                    for (int k = 0; k < 8; k++)
                    {
                        if (landAt(idAt(uv + offs[k] * t * 2.0)) > 0.5) shore += 0.125;
                        if (landAt(idAt(uv + offs[k] * t * 6.0)) > 0.5) shore += 0.06;
                    }
                    float3 c = lerp(float3(0.17, 0.47, 0.56), float3(0.085, 0.29, 0.47), smoothstep(0.0, 0.14, depth));
                    c = lerp(c, float3(0.038, 0.135, 0.275), smoothstep(0.1, 0.85, depth));
                    c *= 0.9 + 0.22 * dBig.b;
                    float2 g = (n1.rg - 0.5) * 1.1 + (n2.rg - 0.5) * 0.8 * (0.35 + 0.65 * nearF);
                    float3 wn = normalize(float3(-g.x, 1.0, -g.y));
                    float3 view = normalize(_WorldSpaceCameraPos - i.wp);
                    float3 wsun = normalize(float3(0.15, 0.72, 0.68));
                    c *= 0.82 + 0.3 * saturate(dot(wn, wsun));
                    float spec = pow(saturate(dot(wn, normalize(wsun + view))), 90.0);
                    c += float3(0.95, 0.92, 0.8) * spec * (0.15 + 0.4 * nearF);
                    float fres = pow(1.0 - saturate(dot(wn, view)), 3.0);
                    c = lerp(c, float3(0.36, 0.52, 0.68), fres * 0.45);
                    c = lerp(c, float3(0.24, 0.55, 0.62), saturate(shore) * 0.75);
                    float wave = 0.5 + 0.5 * sin(depth * 420.0 + _Time.y * 2.2 + n2.b * 9.0);
                    float foam = smoothstep(0.05, 0.0, depth) * smoothstep(0.62, 1.0, wave) * smoothstep(0.3, 0.6, n2.b);
                    foam = max(foam, smoothstep(0.55, 0.95, shore) * (0.55 + 0.45 * sin(_Time.y * 2.0 + n1.b * 20.0)));
                    c = lerp(c, float3(0.88, 0.94, 0.96), saturate(foam) * 0.55 * (0.3 + 0.7 * nearF));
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
                float2 px = uv * _TexSize.xy;
                float4 occ = palAt(id, 2);
                float lum = dot(sat, float3(0.299, 0.587, 0.114));
                float3 col;
                if (fill.a < 0.5) col = saturate(sat * 1.35 + 0.03);   // arazi modu: uydu dokusu
                else
                {
                    col = fill.rgb * clamp(0.62 + lum * 1.35, 0.62, 1.38);
                    col = lerp(col, saturate(sat * 1.45), 0.24);
                }
                if (occ.a > 0.5 && frac((px.x + px.y) / 9.0) < 0.4) col = lerp(col, occ.rgb, 0.85);

                // yakin plan detaylari: orman, kumul, tarla, pürüz
                float forest = saturate((sat.g - sat.r + 0.02) * 14.0) * saturate((0.36 - lum) * 7.0);
                float clumps = smoothstep(0.52, 0.66, dFine.b);
                col *= 1.0 - forest * clumps * 0.3 * nearF;
                float desert = saturate((sat.r - sat.g * 1.06) * 7.0) * saturate((lum - 0.42) * 6.0);
                col *= 1.0 + desert * sin(wp.x * 5.0 + wp.y * 1.7 + dMid.b * 14.0) * 0.06 * nearF;
                float2 cell = floor((wp + (dMid.rg - 0.5) * 0.9) * 1.6);
                float field = frac(sin(dot(cell, float2(12.99, 78.23))) * 437.58);
                col *= 1.0 + (field - 0.5) * 0.11 * nearF * (1.0 - forest) * (1.0 - desert);
                col *= 0.9 + 0.2 * (dMid.b * 0.6 + dBig.b * 0.4);
                col *= 1.0 + (dFine.b - 0.5) * 0.22 * nearF;

                // dag tonlamasi ve kar
                float hh = saturate((i.h - 0.35) / 1.5);
                col = lerp(col, col * 0.72 + float3(0.24, 0.23, 0.22), hh * 0.35);
                col = lerp(col, float3(0.9, 0.92, 0.95), smoothstep(1.0, 1.35, i.h + (dFine.b - 0.5) * 0.35) * 0.7);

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
                // kis: kuzey enlemleri karla kaplanir (uv.y 1 = kuzey)
                float north = smoothstep(0.66, 0.80, uv.y + (dBig.b - 0.5) * 0.06);
                col = lerp(col, float3(0.86, 0.89, 0.93) * (0.9 + 0.16 * dFine.b), north * _Snow * (0.45 + 0.2 * dMid.b));
                col *= light;
                // agir agir gecen bulut golgeleri
                float cloud = tex2D(_Noise, wp * 0.012 + float2(_Time.y * 0.0045, _Time.y * 0.0018)).b;
                col *= 1.0 - smoothstep(0.52, 0.72, cloud) * 0.17 * _Clouds;
                col = lerp(col, col * 0.55, edge * 0.55);
                col = lerp(col, float3(0.05, 0.05, 0.07), country * 0.75);

                // cephe hatti: kontrol eden taraflar dusman ise kizil parilti
                float mySide = floor(palAt(id, 1).g * 255.0 / 100.0 + 0.5);
                if (mySide > 0.5)
                {
                    float front = 0.0;
                    for (int k = 0; k < 4; k++)
                        for (int r = 1; r <= 2; r++)
                        {
                            float nid = idAt(uv + o4[k] * t * bw * (r * 1.7));
                            if (nid == id || landAt(nid) < 0.5) continue;
                            float os = floor(palAt(nid, 1).g * 255.0 / 100.0 + 0.5);
                            if (os > 0.5 && abs(os - mySide) > 0.5) front = max(front, r == 1 ? 1.0 : 0.5);
                        }
                    float glow = 0.82 + 0.18 * sin(_Time.y * 2.6 + (px.x + px.y) * 0.08);
                    float3 fc = mySide < 1.5 ? float3(0.98, 0.78, 0.3) : float3(0.9, 0.24, 0.18);
                    col = lerp(col, fc * glow, front * 0.85);
                }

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
