using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Mengisi parameter shader langit dan air (Shader global) setiap frame dari posisi
/// matahari dan cuaca, serta mengatur kabut dan cahaya sekitar.
/// </summary>
public class SkyController : MonoBehaviour
{
    public Light sun;
    public WeatherController weather;
    public Material skyMaterial;
    public float baseFogDensity = 0.0007f;

    static readonly Color zenithDay = new Color(0.16f, 0.38f, 0.78f);
    static readonly Color horizonDay = new Color(0.62f, 0.78f, 0.92f);
    static readonly Color zenithNight = new Color(0.006f, 0.012f, 0.04f);
    static readonly Color horizonNight = new Color(0.02f, 0.035f, 0.08f);
    static readonly Color twilightColor = new Color(1.0f, 0.42f, 0.18f);

    float envTimer;
    Light moon;

    void Awake()
    {
        // Cahaya bulan: directional light biru lembut yang hanya menyala saat malam
        var go = new GameObject("Bulan");
        go.transform.SetParent(transform, false);
        moon = go.AddComponent<Light>();
        moon.type = LightType.Directional;
        moon.color = new Color(0.55f, 0.65f, 1f);
        moon.intensity = 0f;
        moon.shadows = LightShadows.None;
    }

    void OnEnable()
    {
        if (skyMaterial != null) RenderSettings.skybox = skyMaterial;
        RenderSettings.ambientMode = AmbientMode.Skybox;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
    }

    static Color Desat(Color c, float amount)
    {
        float l = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
        return Color.Lerp(c, new Color(l, l, l) * 0.95f, amount);
    }

    void LateUpdate()
    {
        if (sun == null) return;
        Vector3 toSun = -sun.transform.forward;
        float h = toSun.y;
        float dayF = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.12f, 0.22f, h));
        float night = 1f - dayF;
        float cover = weather != null ? weather.CloudCover : 0.25f;
        float flash = weather != null ? weather.Flash : 0f;
        float tw = Mathf.Exp(-Mathf.Pow(h / 0.2f, 2f)) * (1f - cover * 0.6f);

        Color zenith = Desat(Color.Lerp(zenithNight, zenithDay, dayF), cover * 0.7f) * (1f - 0.25f * cover * dayF);
        Color horizon = Desat(Color.Lerp(horizonNight, horizonDay, dayF), cover * 0.7f) * (1f - 0.2f * cover * dayF);

        Shader.SetGlobalVector("_KSunDir", new Vector4(toSun.x, toSun.y, toSun.z, 0f));
        Shader.SetGlobalColor("_KZenith", zenith);
        Shader.SetGlobalColor("_KHorizon", horizon);
        Shader.SetGlobalColor("_KTwilight", new Color(twilightColor.r, twilightColor.g, twilightColor.b, tw));
        Shader.SetGlobalVector("_KSkyParams", new Vector4(night, cover, flash, Time.time));

        // Bulan berada di sisi berlawanan dengan matahari; cahayanya menyorot ke arah matahari berada
        moon.transform.forward = toSun;
        float moonUp = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.02f, 0.15f, -h));
        moon.intensity = 0.22f * night * moonUp * (1f - cover * 0.7f);

        // Kabut mengikuti warna cakrawala
        RenderSettings.fogColor = horizon * 0.95f;
        float fogMul = weather != null ? weather.FogMultiplier : 1f;
        RenderSettings.fogDensity = baseFogDensity * fogMul;

        // Perbarui pantulan dan cahaya ambient dari langit tiap ~1 detik
        envTimer -= Time.deltaTime;
        if (envTimer <= 0f)
        {
            envTimer = 1f;
            DynamicGI.UpdateEnvironment();
        }
    }
}
