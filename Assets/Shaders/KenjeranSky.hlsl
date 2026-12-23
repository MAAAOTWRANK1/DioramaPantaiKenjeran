#ifndef KENJERAN_SKY_INCLUDED
#define KENJERAN_SKY_INCLUDED

// Parameter langit global, diisi oleh SkyController.cs setiap frame.
float4 _KSunDir;     // xyz = arah menuju matahari
float4 _KZenith;     // warna puncak langit
float4 _KHorizon;    // warna cakrawala
float4 _KTwilight;   // rgb = warna senja, a = kekuatan
float4 _KSkyParams;  // x = malam (0..1), y = awan (0..1), z = kilat, w = waktu awan

float KHash(float2 p)
{
    p = frac(p * float2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return frac(p.x * p.y);
}

float KNoise(float2 p)
{
    float2 i = floor(p);
    float2 f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    float a = KHash(i);
    float b = KHash(i + float2(1, 0));
    float c = KHash(i + float2(0, 1));
    float d = KHash(i + float2(1, 1));
    return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
}

float KFbm(float2 p)
{
    float v = 0.0;
    float a = 0.5;
    for (int i = 0; i < 5; i++)
    {
        v += a * KNoise(p);
        p = p * 2.03 + 17.1;
        a *= 0.5;
    }
    return v;
}

// Warna langit dasar (tanpa awan, bintang, bulan). Dipakai juga oleh shader air untuk pantulan.
float3 KSkyGradient(float3 dir)
{
    float up = saturate(dir.y);
    float3 sky = lerp(_KHorizon.rgb, _KZenith.rgb, pow(up, 0.5));

    float2 flatDir = normalize(dir.xz + 1e-4);
    float2 flatSun = normalize(_KSunDir.xz + 1e-4);
    float toward = saturate(dot(flatDir, flatSun));
    float band = exp(-up * 6.0) * pow(toward, 2.5);
    sky += _KTwilight.rgb * (_KTwilight.a * band);

    float s = saturate(dot(dir, _KSunDir.xyz));
    sky += float3(1.0, 0.75, 0.5) * (pow(s, 64.0) * 0.22 + pow(s, 8.0) * 0.04) * (1.0 - _KSkyParams.x);

    sky *= lerp(1.0, 0.6, saturate(-dir.y * 5.0));
    return sky;
}

#endif
