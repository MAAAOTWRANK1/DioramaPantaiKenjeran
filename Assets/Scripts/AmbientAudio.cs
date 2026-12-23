using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Audio ambient yang dibuat sendiri lewat kode (sintesis), jadi tidak butuh berkas audio
/// dan bebas lisensi: ombak, angin, hujan, jangkrik malam, camar, petir, dan musik pad.
/// Volume mengikuti posisi pemain, waktu, dan cuaca. M = musik on/off.
/// </summary>
public class AmbientAudio : MonoBehaviour
{
    public DayNightCycle dayNight;
    public WeatherController weather;
    public Transform player;
    [Range(0f, 1f)] public float masterVolume = 0.8f;
    public bool musicOn = true;

    const int SR = 32000;

    class Loop
    {
        public AudioSource src;
        public Task<float[]> task;
        public float volume;
        public float target;
        public float rate = 0.8f;
    }

    readonly Dictionary<string, Loop> loops = new Dictionary<string, Loop>();
    Task<float[]> gullTask, thunderTask;
    AudioClip gullClip, thunderClip;
    float gullTimer = 6f;
    float night;                 // 0 siang .. 1 malam, dihaluskan

    void Start()
    {
        AddLoop("waves", () => Waves());
        AddLoop("wind", () => Wind());
        AddLoop("rain", () => Rain());
        AddLoop("crickets", () => Crickets());
        AddLoop("music", () => Music());
        gullTask = Task.Run(() => Gull());
        thunderTask = Task.Run(() => Thunder());
        if (weather != null) weather.OnThunder += PlayThunder;
    }

    void OnDestroy()
    {
        if (weather != null) weather.OnThunder -= PlayThunder;
    }

    void AddLoop(string name, Func<float[]> gen)
    {
        var go = new GameObject("Audio_" + name);
        go.transform.SetParent(transform, false);
        var src = go.AddComponent<AudioSource>();
        src.loop = true;
        src.playOnAwake = false;
        src.spatialBlend = 0f;
        src.volume = 0f;
        loops[name] = new Loop { src = src, task = Task.Run(gen) };
    }

    static AudioClip MakeClip(string name, float[] data)
    {
        var clip = AudioClip.Create(name, data.Length, 1, SR, false);
        clip.SetData(data, 0);
        return clip;
    }

    void Update()
    {
        AudioListener.volume = masterVolume;
        if (Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame) musicOn = !musicOn;

        // Klip yang selesai dibuat di thread lain dipasang di sini
        foreach (var l in loops.Values)
        {
            if (l.src.clip == null && l.task != null && l.task.IsCompleted && !l.task.IsFaulted)
            {
                l.src.clip = MakeClip(l.src.gameObject.name, l.task.Result);
                l.src.Play();
            }
        }
        if (gullClip == null && gullTask.IsCompleted && !gullTask.IsFaulted) gullClip = MakeClip("gull", gullTask.Result);
        if (thunderClip == null && thunderTask.IsCompleted && !thunderTask.IsFaulted) thunderClip = MakeClip("thunder", thunderTask.Result);

        float rain = weather != null ? weather.RainAmount : 0f;
        float cloud = weather != null ? weather.CloudCover : 0.2f;

        bool isNight = dayNight != null && dayNight.IsNight;
        night = Mathf.MoveTowards(night, isNight ? 1f : 0f, Time.deltaTime * 0.15f);

        float shore = player != null ? Mathf.Clamp01((player.position.z - 5f) / 40f) : 0.3f;

        loops["waves"].target = (0.30f + 0.50f * shore) * (1f + 0.4f * rain);
        loops["wind"].target = 0.08f + 0.20f * cloud + 0.30f * rain;
        loops["rain"].target = rain * 0.7f;
        loops["crickets"].target = night * (1f - rain) * 0.40f;
        loops["music"].target = musicOn ? 0.25f : 0f;

        foreach (var l in loops.Values)
        {
            l.volume = Mathf.MoveTowards(l.volume, l.target, Time.deltaTime * l.rate);
            l.src.volume = l.volume;
        }

        // Camar muncul di siang hari yang tidak hujan
        gullTimer -= Time.deltaTime;
        if (gullTimer <= 0f)
        {
            gullTimer = UnityEngine.Random.Range(9f, 22f);
            if (gullClip != null && night < 0.3f && rain < 0.2f && player != null)
            {
                Vector2 c = UnityEngine.Random.insideUnitCircle.normalized * UnityEngine.Random.Range(30f, 75f);
                Vector3 pos = player.position + new Vector3(c.x, UnityEngine.Random.Range(15f, 30f), c.y);
                PlayAt(gullClip, pos, UnityEngine.Random.Range(0.55f, 0.85f), UnityEngine.Random.Range(0.9f, 1.15f), 1f);
            }
        }
    }

    void PlayThunder(float delay)
    {
        StartCoroutine(ThunderRoutine(delay));
    }

    System.Collections.IEnumerator ThunderRoutine(float delay)
    {
        yield return new WaitForSeconds(delay);
        if (thunderClip != null)
            PlayAt(thunderClip, transform.position, 0.9f, UnityEngine.Random.Range(0.85f, 1.1f), 0f);
    }

    void PlayAt(AudioClip clip, Vector3 pos, float volume, float pitch, float spatial)
    {
        var go = new GameObject("Suara_" + clip.name);
        go.transform.position = pos;
        var s = go.AddComponent<AudioSource>();
        s.clip = clip;
        s.volume = volume;
        s.pitch = pitch;
        s.spatialBlend = spatial;
        s.minDistance = 15f;
        s.maxDistance = 140f;
        s.Play();
        Destroy(go, clip.length / Mathf.Max(0.3f, pitch) + 0.5f);
    }

    // =====================================================================
    // Sintesis. Semua berjalan di thread latar, jadi pakai System.Random.
    // =====================================================================

    static float Noise(System.Random r) => (float)(r.NextDouble() * 2.0 - 1.0);

    /// Membuat loop mulus: raw punya panjang n + fade; ekor dicampur ke kepala.
    static float[] MakeLoop(float[] raw, int n, int fade)
    {
        var o = new float[n];
        for (int i = 0; i < n; i++)
        {
            if (i < fade)
            {
                float w = (float)i / fade;
                o[i] = raw[i] * w + raw[n + i] * (1f - w);
            }
            else o[i] = raw[i];
        }
        return o;
    }

    static void Normalize(float[] a, float peak)
    {
        float m = 1e-6f;
        for (int i = 0; i < a.Length; i++) m = Mathf.Max(m, Mathf.Abs(a[i]));
        float g = peak / m;
        for (int i = 0; i < a.Length; i++) a[i] *= g;
    }

    static float[] Waves()
    {
        var r = new System.Random(11);
        int n = SR * 14, fade = SR;
        var raw = new float[n + fade];
        float lp1 = 0, lp2 = 0;
        for (int i = 0; i < raw.Length; i++)
        {
            float t = (float)i / SR;
            float e = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * t / 7f - 1f);     // ombak datang tiap 7 detik
            float e2 = 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * t / 14f + 0.7f);
            float x = Noise(r);
            float a = 0.01f + 0.06f * e * e;
            lp1 += a * (x - lp1);
            lp2 += a * (lp1 - lp2);
            float fizz = (x - lp1) * 0.05f * Mathf.Pow(e, 3f);
            raw[i] = (lp2 * (0.3f + 1.7f * Mathf.Pow(e, 1.5f)) * 6f + fizz) * e2;
        }
        var o = MakeLoop(raw, n, fade);
        Normalize(o, 0.9f);
        return o;
    }

    static float[] Wind()
    {
        var r = new System.Random(23);
        int n = SR * 16, fade = SR;
        var raw = new float[n + fade];
        float lp1 = 0, lp2 = 0, lp3 = 0;
        for (int i = 0; i < raw.Length; i++)
        {
            float t = (float)i / SR;
            float gust = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * t / 16f + 1f);
            float gust2 = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * t / 8f);
            float x = Noise(r);
            float a = 0.004f + 0.006f * gust;
            lp1 += a * (x - lp1);
            lp2 += a * (lp1 - lp2);
            lp3 += 0.05f * (x - lp3);
            raw[i] = lp2 * 30f * (0.35f + 0.65f * gust * (0.6f + 0.4f * gust2)) + (lp3 - lp2) * 0.15f * gust;
        }
        var o = MakeLoop(raw, n, fade);
        Normalize(o, 0.8f);
        return o;
    }

    static float[] Rain()
    {
        var r = new System.Random(37);
        int n = SR * 6, fade = SR / 2;
        var raw = new float[n + fade];
        float lp = 0, drop = 0;
        for (int i = 0; i < raw.Length; i++)
        {
            float x = Noise(r);
            lp += 0.25f * (x - lp);
            float hp = x - lp;
            drop *= 0.995f;
            if (r.NextDouble() < 0.0006) drop = (float)r.NextDouble();
            raw[i] = hp * (0.5f + 1.5f * drop);
        }
        var o = MakeLoop(raw, n, fade);
        Normalize(o, 0.8f);
        return o;
    }

    static float[] Crickets()
    {
        int n = SR * 8;
        var o = new float[n];
        // freq, periode kelompok, offset: semua membagi 8 detik, jadi loop mulus tanpa crossfade
        float[,] c = { { 4300f, 0.5f, 0f }, { 4700f, 0.4f, 0.13f }, { 5100f, 0.5f, 0.27f } };
        for (int k = 0; k < 3; k++)
        {
            float f = c[k, 0], period = c[k, 1], off = c[k, 2];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                float u = Mathf.Repeat(t + off, period);
                // 4 denyut pendek per kelompok
                float pulse = 0f;
                for (int p = 0; p < 4; p++)
                {
                    float s = p * 0.043f;
                    float d = u - s;
                    if (d >= 0f && d < 0.025f) pulse = Mathf.Sin(Mathf.PI * d / 0.025f);
                }
                o[i] += Mathf.Sin(2f * Mathf.PI * f * t) * pulse * 0.3f;
            }
        }
        Normalize(o, 0.6f);
        return o;
    }

    static float[] Gull()
    {
        int n = (int)(SR * 1.4f);
        var o = new float[n];
        float[] start = { 0f, 0.4f, 0.82f };
        float[] dur = { 0.30f, 0.33f, 0.50f };
        float[] scale = { 1f, 0.95f, 0.85f };
        for (int k = 0; k < 3; k++)
        {
            int s0 = (int)(start[k] * SR), len = (int)(dur[k] * SR);
            float phase = 0f;
            for (int i = 0; i < len && s0 + i < n; i++)
            {
                float u = (float)i / len;
                float f = (1400f + 900f * Mathf.Sin(Mathf.PI * u) - 300f * u) * scale[k];
                f *= 1f + 0.03f * Mathf.Sin(2f * Mathf.PI * 28f * i / SR);
                phase += 2f * Mathf.PI * f / SR;
                float tone = Mathf.Sin(phase) + 0.5f * Mathf.Sin(2f * phase) + 0.25f * Mathf.Sin(3f * phase);
                float env = Mathf.Pow(Mathf.Sin(Mathf.PI * u), 1.5f);
                o[s0 + i] += tone * env * 0.4f;
            }
        }
        Normalize(o, 0.8f);
        return o;
    }

    static float[] Thunder()
    {
        var r = new System.Random(53);
        int n = SR * 5;
        var o = new float[n];
        float lp1 = 0, lp2 = 0, lp3 = 0;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / SR;
            float x = Noise(r);
            lp1 += 0.015f * (x - lp1);
            lp2 += 0.015f * (lp1 - lp2);
            lp3 += 0.2f * (x - lp3);
            float attack = Mathf.Clamp01(t / 0.08f);
            float env = attack * Mathf.Exp(-t / 1.3f) + 0.6f * Mathf.Clamp01((t - 1.1f) / 0.2f) * Mathf.Exp(-(t - 1.1f) / 1.0f) * (t > 1.1f ? 1f : 0f);
            float crack = (x - lp3) * Mathf.Exp(-t * 12f) * 0.8f;
            o[i] = lp2 * 40f * env + crack;
        }
        Normalize(o, 0.9f);
        return o;
    }

    static float Midi(int note) => 440f * Mathf.Pow(2f, (note - 69) / 12f);

    static float[] Music()
    {
        var r = new System.Random(71);
        float chordLen = 14f;
        int n = (int)(SR * chordLen * 4);
        var o = new float[n];
        int[][] chords =
        {
            new[] { 48, 55, 59, 64, 67 },   // Cmaj9
            new[] { 45, 52, 59, 60, 64 },   // Am9
            new[] { 41, 48, 57, 60, 64 },   // Fmaj7
            new[] { 43, 50, 55, 59, 62 },   // G6
        };
        for (int c = 0; c < 4; c++)
        {
            for (int v = 0; v < chords[c].Length; v++)
            {
                float f = Midi(chords[c][v]);
                float start = c * chordLen + v * 0.5f;
                float dur = chordLen + 3f;
                int s0 = (int)(start * SR), len = (int)(dur * SR);
                float trem = 0.12f + 0.05f * v;
                for (int i = 0; i < len; i++)
                {
                    float t = (float)i / SR;
                    float env = Mathf.SmoothStep(0f, 1f, t / 3f) * Mathf.SmoothStep(0f, 1f, (dur - t) / 4f);
                    float w = 2f * Mathf.PI * f * t;
                    float s = Mathf.Sin(w) + 0.35f * Mathf.Sin(2f * w) + 0.15f * Mathf.Sin(3f * w)
                            + 0.6f * Mathf.Sin(w * 1.003f);
                    s *= 1f + 0.12f * Mathf.Sin(2f * Mathf.PI * trem * t + v);
                    o[(s0 + i) % n] += s * env * 0.05f;
                }
            }
        }
        // Denting lembut dari tangga nada pentatonik, jarang-jarang
        int[] penta = { 72, 74, 76, 79, 81 };
        for (int b = 0; b < 14; b++)
        {
            float f = Midi(penta[r.Next(penta.Length)]);
            int s0 = (int)(r.NextDouble() * n);
            int len = SR * 4;
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / SR;
                float env = Mathf.Exp(-t * 1.6f) * Mathf.Clamp01(t / 0.01f);
                float w = 2f * Mathf.PI * f * t;
                o[(s0 + i) % n] += (Mathf.Sin(w) + 0.5f * Mathf.Sin(w * 2.01f)) * env * 0.06f;
            }
        }
        Normalize(o, 0.6f);
        return o;
    }
}
