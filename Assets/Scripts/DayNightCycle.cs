using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Siklus siang-malam. Directional Light (matahari) diputar 360 derajat per hari,
/// warna dan intensitasnya mengikuti kurva. Saat malam, lampu rumah (Point Light),
/// lampu mercusuar (Spot Light) dan material jendela emissive dinyalakan.
/// Tombol T mempercepat waktu.
/// </summary>
public class DayNightCycle : MonoBehaviour
{
    [Header("Matahari (Directional Light)")]
    public Light sun;
    public Gradient sunColor;                 // atur di Inspector: oranye pagi, putih siang, biru gelap malam
    public AnimationCurve sunIntensity = AnimationCurve.EaseInOut(0f, 0f, 0.5f, 1.2f);
    [Range(0.3f, 1.5f)] public float sunStrength = 0.85f;   // pengali terang matahari, turunkan jika silau

    [Header("Lampu malam (Point / Spot)")]
    public Light[] nightLights;               // lampu rumah + spot light mercusuar
    public Renderer[] emissiveWindows;        // jendela yang menyala saat malam
    public Color windowGlow = new Color(1f, 0.75f, 0.4f) * 2f;

    [Header("Waktu")]
    [Range(0f, 24f)] public float hour = 8f;  // jam awal
    public float secondsPerHour = 10f;        // 1 jam game = 10 detik nyata
    public float fastForwardMultiplier = 20f; // saat T ditahan

    [HideInInspector] public float lightMultiplier = 1f;   // diisi WeatherController (mendung = lebih redup)

    public bool IsNight => hour < 6f || hour >= 18f;

    static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
    bool lastNight;

    void Start()
    {
        ApplyNight(IsNight);
    }

    void Update()
    {
        float mult = (Keyboard.current != null && Keyboard.current.tKey.isPressed) ? fastForwardMultiplier : 1f;
        hour += Time.deltaTime / secondsPerHour * mult;
        if (hour >= 24f) hour -= 24f;

        // 0 = tengah malam, 0.5 = tengah hari
        float t = hour / 24f;

        // ROTASI matahari: jam 6 di ufuk timur (0 derajat), jam 12 di atas (90 derajat)
        sun.transform.rotation = Quaternion.Euler(t * 360f - 90f, 170f, 0f);
        sun.color = sunColor.Evaluate(t);
        sun.intensity = sunIntensity.Evaluate(t <= 0.5f ? t : 1f - t) * lightMultiplier * sunStrength;

        // Cahaya ambient ikut redup saat malam
        RenderSettings.ambientIntensity = Mathf.Lerp(0.25f, 1f, Mathf.Clamp01(sun.intensity / 1.2f));
        // Pantulan langit (laut) ikut gelap saat malam
        RenderSettings.reflectionIntensity = Mathf.Lerp(0.05f, 1f, Mathf.Clamp01(sun.intensity / 1.2f));

        if (IsNight != lastNight) ApplyNight(IsNight);
    }

    void ApplyNight(bool night)
    {
        lastNight = night;
        foreach (var l in nightLights) if (l) l.enabled = night;
        foreach (var r in emissiveWindows)
        {
            if (!r) continue;
            r.material.EnableKeyword("_EMISSION");
            r.material.SetColor(EmissionColor, night ? windowGlow : Color.black);
        }
    }

    public string ClockText()
    {
        int h = Mathf.FloorToInt(hour);
        int m = Mathf.FloorToInt((hour - h) * 60f);
        return $"{h:00}:{m:00}";
    }
}
