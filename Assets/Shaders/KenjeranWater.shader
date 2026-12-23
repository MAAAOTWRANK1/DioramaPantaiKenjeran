Shader "Kenjeran/Water"
{
    Properties
    {
        _ShallowColor ("Warna dangkal", Color) = (0.25, 0.68, 0.70, 1)
        _DeepColor ("Warna dalam", Color) = (0.03, 0.20, 0.33, 1)
        _FoamColor ("Warna buih", Color) = (1, 1, 1, 1)
        _DepthRange ("Jarak kedalaman (m)", Float) = 8
        _SwellHeight ("Tinggi ombak besar (m)", Float) = 0.35
        _Ripple ("Kekuatan riak", Range(0, 2)) = 1
        _FoamWidth ("Lebar buih tepi (m)", Float) = 1.5
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "KenjeranSky.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _ShallowColor;
                float4 _DeepColor;
                float4 _FoamColor;
                float _DepthRange;
                float _SwellHeight;
                float _Ripple;
                float _FoamWidth;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float4 ndc : TEXCOORD1;
                float2 slope : TEXCOORD2;
                float swellH : TEXCOORD3;
                float fogFactor : TEXCOORD4;
            };

            // Gelombang sinus: bergerak ke arah -dir (menuju pantai di z kecil)
            void AddWave(float2 p, float t, float2 dir, float len, float a, inout float h, inout float2 slope)
            {
                float2 d = normalize(dir);
                float k = 6.28318 / len;
                float w = sqrt(9.81 * k);
                float ph = dot(d, p) * k + w * t;
                h += a * sin(ph);
                slope += a * k * cos(ph) * d;
            }

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 pw = TransformObjectToWorld(v.positionOS.xyz);
                float t = _Time.y;
                float amp = _SwellHeight * saturate((pw.z - 26.0) / 60.0);
                float h = 0.0;
                float2 sl = 0.0;
                AddWave(pw.xz, t, float2(0.15, 1.0), 38.0, amp, h, sl);
                AddWave(pw.xz, t, float2(-0.4, 1.0), 21.0, amp * 0.55, h, sl);
                AddWave(pw.xz, t, float2(0.7, 0.8), 11.5, amp * 0.3, h, sl);
                AddWave(pw.xz, t, float2(-0.9, 0.5), 6.3, amp * 0.12, h, sl);
                pw.y += h;

                o.positionWS = pw;
                o.positionCS = TransformWorldToHClip(pw);
                float4 ndc = o.positionCS * 0.5;
                ndc.xy = float2(ndc.x, ndc.y * _ProjectionParams.x) + ndc.w;
                ndc.zw = o.positionCS.zw;
                o.ndc = ndc;
                o.slope = sl;
                o.swellH = amp > 0.01 ? h / (amp * 1.97) : 0.0;
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            float RippleHeight(float2 p, float t)
            {
                return KNoise(p * 1.3 + float2(t * 0.35, t * 0.2)) + 0.5 * KNoise(p * 3.1 - float2(t * 0.5, -t * 0.3));
            }

            half4 frag(Varyings i) : SV_Target
            {
                float t = _Time.y;
                float3 toCam = _WorldSpaceCameraPos - i.positionWS;
                float dist = length(toCam);
                float3 V = toCam / max(dist, 1e-4);
                float2 p = i.positionWS.xz;

                // Normal: ombak besar + riak halus yang memudar di kejauhan
                float e = 0.12;
                float r0 = RippleHeight(p, t);
                float2 g = float2(RippleHeight(p + float2(e, 0), t) - r0, RippleHeight(p + float2(0, e), t) - r0) / e * 0.08;
                float rf = _Ripple * saturate(1.0 - dist / 220.0);
                float3 N = normalize(float3(-i.slope.x - g.x * rf, 1.0, -i.slope.y - g.y * rf));

                // Kedalaman dari depth texture
                float2 suv = i.ndc.xy / i.ndc.w;
                float sceneD = LinearEyeDepth(SampleSceneDepth(suv), _ZBufferParams);
                float diff = max(sceneD - i.ndc.w, 0.0);

                float day = 1.0 - _KSkyParams.x;
                float cover = _KSkyParams.y;

                // Warna badan air
                float3 body = lerp(_ShallowColor.rgb, _DeepColor.rgb, 1.0 - exp(-diff / (_DepthRange * 0.5)));
                body *= lerp(0.10, 1.0, day) * lerp(1.0, 0.7, cover);

                // Pantulan langit (Fresnel)
                float ndv = saturate(dot(N, V));
                float fres = saturate(0.02 + 0.98 * pow(1.0 - ndv, 5.0) + 0.08);
                float3 R = reflect(-V, N);
                R.y = abs(R.y);
                float3 refl = KSkyGradient(R);
                float3 col = lerp(body, refl, fres);

                // Kilau matahari dan bulan
                Light ml = GetMainLight();
                float3 H = normalize(ml.direction + V);
                float spec = pow(saturate(dot(N, H)), 700.0) * 25.0;
                float3 specular = ml.color * spec * saturate(1.0 - cover * 0.9);
                float3 mdir = -_KSunDir.xyz;
                float ms = pow(saturate(dot(N, normalize(mdir + V))), 900.0) * 10.0 * _KSkyParams.x * step(0.0, mdir.y);
                specular += float3(0.7, 0.8, 1.0) * ms;
                col += specular;

                // Buih: tepi pantai (bergerak maju-mundur) dan puncak ombak
                float fw = _FoamWidth * (0.7 + 0.5 * sin(t * 0.9 + p.x * 0.11 + p.y * 0.05));
                float shoreFoam = 1.0 - saturate(diff / fw);
                float fn = KFbm(p * 1.8 + float2(0.0, -t * 0.25));
                float foam = saturate(shoreFoam * smoothstep(0.25, 0.65, fn + shoreFoam * 0.45));
                float crest = smoothstep(0.6, 0.95, i.swellH) * smoothstep(0.45, 0.8, KFbm(p * 0.9 + t * 0.1));
                foam = saturate(foam + crest * 0.5);
                float3 foamCol = _FoamColor.rgb * lerp(0.15, 1.0, day) * lerp(1.0, 0.75, cover);
                col = lerp(col, foamCol, foam);

                // Transparansi: dangkal tembus pandang, dalam pekat
                float alpha = saturate(0.30 + 0.70 * (1.0 - exp(-diff * 0.6)));
                alpha = saturate(max(alpha, fres * 0.9));
                alpha *= smoothstep(0.0, 0.08, diff);
                alpha = max(alpha, foam * 0.9);

                col = MixFog(col, i.fogFactor);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
