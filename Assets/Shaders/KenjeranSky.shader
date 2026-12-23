Shader "Kenjeran/Sky"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "KenjeranSky.hlsl"

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 dir : TEXCOORD0;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.dir = v.positionOS.xyz;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 dir = normalize(i.dir);
                float night = _KSkyParams.x;
                float cover = _KSkyParams.y;
                float flash = _KSkyParams.z;
                float t = _KSkyParams.w;
                float3 col = KSkyGradient(dir);
                float horizonFade = smoothstep(0.0, 0.12, dir.y);

                // Awan: bidang noise yang diproyeksikan ke langit, bergeser pelan oleh angin
                float cloudD = 0.0;
                if (dir.y > 0.0)
                {
                    float2 uv = dir.xz / (dir.y * 0.8 + 0.15) * 0.8 + float2(t * 0.012, t * 0.005);
                    float n = KFbm(uv);
                    float th = lerp(0.74, 0.30, cover);
                    cloudD = smoothstep(th, th + 0.2, n) * horizonFade;
                }

                // Bintang
                if (dir.y > 0.0 && night > 0.01)
                {
                    float2 suv = float2(atan2(dir.z, dir.x) * 0.159155, dir.y) * float2(260.0, 130.0);
                    float2 cell = floor(suv);
                    float2 f = frac(suv) - 0.5;
                    float r = KHash(cell);
                    float2 off = (float2(KHash(cell + 3.1), KHash(cell + 7.7)) - 0.5) * 0.5;
                    float star = step(0.982, r) * smoothstep(0.2, 0.0, length(f - off));
                    float tw = 0.65 + 0.35 * sin(t * 3.0 + r * 60.0);
                    col += star * tw * night * smoothstep(0.03, 0.35, dir.y) * 1.6;
                }

                // Bulan (berlawanan arah dengan matahari)
                float3 moonDir = -_KSunDir.xyz;
                float m = dot(dir, moonDir);
                float moonDisc = smoothstep(0.99935, 0.99965, m);
                float moonHalo = pow(saturate(m), 600.0) * 0.25 + pow(saturate(m), 60.0) * 0.08;   // inti + pendar lembut
                float moonUp = smoothstep(-0.02, 0.06, moonDir.y);
                col += (float3(0.93, 0.95, 1.0) * moonDisc * 1.35 + float3(0.45, 0.55, 0.8) * moonHalo) * night * moonUp;

                // Matahari
                float s = dot(dir, _KSunDir.xyz);
                float sunDisc = smoothstep(0.9990, 0.9998, s) * smoothstep(-0.03, 0.04, dir.y);
                // Jingga saat dekat cakrawala, putih hangat saat tinggi. Korona hanya terlihat saat memandang ke arah matahari.
                float3 sunColor = lerp(float3(1.0, 0.55, 0.25), float3(1.0, 0.93, 0.78), smoothstep(0.0, 0.35, _KSunDir.y));
                float corona = pow(saturate(s), 700.0) * 0.45 * smoothstep(-0.03, 0.04, dir.y);
                col += sunColor * (sunDisc * 1.8 + corona) * (1.0 - night) * (1.0 - cover * 0.85);

                // Pewarnaan awan: terang saat siang, gelap saat malam, jingga saat senja
                float sunSide = saturate(dot(dir, _KSunDir.xyz));
                float3 lit = lerp(float3(0.03, 0.04, 0.08), float3(1.0, 1.0, 1.0), 1.0 - night);
                lit += _KTwilight.rgb * _KTwilight.a * 0.6;
                lit *= lerp(1.0, 0.42, cover);
                lit *= 0.8 + 0.4 * pow(sunSide, 2.0) * (1.0 - night);
                col = lerp(col, lit * (1.0 - 0.25 * cloudD), cloudD * 0.92);

                // Kilat
                col += float3(0.7, 0.75, 0.95) * flash * (0.25 + 0.75 * cloudD);

                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
