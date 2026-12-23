using UnityEngine;
using UnityEngine.InputSystem;

public enum Cuaca { Cerah, Berawan, Hujan }

/// <summary>
/// Cuaca: cerah, berawan, hujan (dengan kilat dan petir). Nilai dihaluskan agar
/// perubahan terasa pelan. Tombol C mengganti cuaca; otomatis berganti tiap beberapa menit.
/// </summary>
public class WeatherController : MonoBehaviour
{
    public DayNightCycle dayNight;
    public Transform player;
    public ParticleSystem rain;
    public Cuaca target = Cuaca.Cerah;
    public bool autoChange = true;
    public float transitionSpeed = 0.12f;      // per detik

    // Nilai yang sudah dihaluskan, dibaca oleh SkyController dan AmbientAudio
    public float CloudCover { get; private set; } = 0.22f;
    public float RainAmount { get; private set; }
    public float Flash { get; private set; }
    public float FogMultiplier { get; private set; } = 1f;
    public float LightMultiplier { get; private set; } = 1f;

    /// <summary>Dipanggil saat petir menyambar; argumen = jeda suara (detik).</summary>
    public System.Action<float> OnThunder;

    public string Label => target == Cuaca.Cerah ? "Cerah" : target == Cuaca.Berawan ? "Berawan" : "Hujan";

    float autoTimer;
    float lightningTimer;

    void Start()
    {
        autoTimer = Random.Range(120f, 240f);
        lightningTimer = Random.Range(8f, 20f);
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame)
        {
            target = (Cuaca)(((int)target + 1) % 3);
            autoTimer = Random.Range(120f, 240f);
        }

        if (autoChange)
        {
            autoTimer -= Time.deltaTime;
            if (autoTimer <= 0f)
            {
                float r = Random.value;
                target = r < 0.55f ? Cuaca.Cerah : r < 0.85f ? Cuaca.Berawan : Cuaca.Hujan;
                autoTimer = Random.Range(120f, 240f);
            }
        }

        float cloud, rainT, fog, light;
        switch (target)
        {
            case Cuaca.Berawan: cloud = 0.65f; rainT = 0f; fog = 1.3f; light = 0.75f; break;
            case Cuaca.Hujan:   cloud = 0.95f; rainT = 1f; fog = 2.4f; light = 0.45f; break;
            default:            cloud = 0.22f; rainT = 0f; fog = 1f;   light = 1f;    break;
        }
        float s = transitionSpeed * Time.deltaTime;
        CloudCover = Mathf.MoveTowards(CloudCover, cloud, s);
        RainAmount = Mathf.MoveTowards(RainAmount, rainT, s * 1.5f);
        FogMultiplier = Mathf.MoveTowards(FogMultiplier, fog, s * 3f);
        LightMultiplier = Mathf.MoveTowards(LightMultiplier, light, s);

        if (dayNight != null) dayNight.lightMultiplier = LightMultiplier;

        // Hujan mengikuti pemain
        if (rain != null)
        {
            if (player != null) rain.transform.position = player.position + Vector3.up * 14f;
            var em = rain.emission;
            em.rateOverTime = 3000f * RainAmount;
        }

        // Kilat dan petir
        Flash = Mathf.MoveTowards(Flash, 0f, Time.deltaTime * 5f);
        if (RainAmount > 0.7f)
        {
            lightningTimer -= Time.deltaTime;
            if (lightningTimer <= 0f)
            {
                lightningTimer = Random.Range(12f, 35f);
                Flash = 1f;
                OnThunder?.Invoke(Random.Range(1f, 3.5f));
            }
        }
    }
}
