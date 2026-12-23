using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Tur berpemandu: kamera diantar ke tiap titik menarik, narasi tampil dengan efek ketik.
/// G = mulai / akhiri tur, N atau Space = lanjut, B = kembali.
/// Antarmuka dibuat sendiri saat runtime di Canvas yang sudah ada.
/// Juga menampilkan pesan pengaturan (sensitivitas mouse) di kiri bawah.
/// </summary>
public class TourGuide : MonoBehaviour
{
    [System.Serializable]
    public class Stop
    {
        public string title;
        [TextArea(3, 8)] public string narration;
        public Vector3 position;        // posisi pemain (y diabaikan: otomatis menempel ke tanah)
        public Vector3 lookAt;          // titik yang dipandang kamera
        public float hour = -1f;        // jam di diorama (<0 = biarkan)
        public Cuaca weather = Cuaca.Cerah;
    }

    public Stop[] stops;
    public float moveDuration = 2.4f;
    public float charsPerSecond = 80f;

    PlayerController player;
    DayNightCycle dayNight;
    WeatherController weather;
    UIManager ui;

    GameObject panel;
    TMP_Text titleText, bodyText, footerText, toastText;
    int index = -1;
    bool touring;
    bool moving;
    Coroutine typing, moveRoutine;
    float savedSecondsPerHour;
    bool savedAutoWeather;
    float toastTimer;

    public bool IsTouring => touring;

    void Awake()
    {
        if (stops == null || stops.Length == 0) stops = DefaultStops();
    }

    void Start()
    {
        player = FindFirstObjectByType<PlayerController>();
        dayNight = FindFirstObjectByType<DayNightCycle>();
        weather = FindFirstObjectByType<WeatherController>();
        ui = FindFirstObjectByType<UIManager>();
        BuildUI();
        if (player != null) player.OnSettingChanged += Toast;
    }

    void OnDestroy()
    {
        if (player != null) player.OnSettingChanged -= Toast;
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null) return;
        if (GameMenu.Blocking || PhotoModeController.IsActive || BoatRideController.IsRiding) return;      // menu atau jeda sedang terbuka

        if (toastTimer > 0f)
        {
            toastTimer -= Time.deltaTime;
            toastText.alpha = Mathf.Clamp01(toastTimer);
        }

        if (kb.gKey.wasPressedThisFrame)
        {
            if (touring) EndTour();
            else if (ui == null || !ui.IsHelpOpen) StartTour();
        }
        if (!touring) return;

        if (kb.nKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame) Next();
        if (kb.bKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame) Previous();
    }

    // ------------------------------------------------------------------

    public void StartTour()
    {
        if (player == null || stops.Length == 0 || player.externalControl || PhotoModeController.IsActive || BoatRideController.IsRiding) return;
        touring = true;
        player.externalControl = true;
        player.LockCursor(true);
        savedSecondsPerHour = dayNight != null ? dayNight.secondsPerHour : 10f;
        if (dayNight != null) dayNight.secondsPerHour = 100000f;     // jam dibekukan selama tur
        if (weather != null) { savedAutoWeather = weather.autoChange; weather.autoChange = false; }
        panel.SetActive(true);
        index = -1;
        Go(0, true);
    }

    public void EndTour()
    {
        touring = false;
        if (typing != null) StopCoroutine(typing);
        if (moveRoutine != null) StopCoroutine(moveRoutine);
        moving = false;
        panel.SetActive(false);
        if (player != null) player.externalControl = false;
        if (dayNight != null) dayNight.secondsPerHour = savedSecondsPerHour;
        if (weather != null) weather.autoChange = savedAutoWeather;
        Toast("Tur selesai. Selamat menjelajah! (G untuk mengulang)");
    }

    void Next()
    {
        if (moving) return;
        // Tekan lagi saat teks masih diketik: tampilkan semua dulu
        if (typing != null) { FinishTyping(); return; }
        if (index >= stops.Length - 1) EndTour(); else Go(index + 1, false);
    }

    void Previous()
    {
        if (moving) return;
        if (index > 0) Go(index - 1, false);
    }

    void Go(int i, bool instant)
    {
        index = i;
        var s = stops[i];
        if (dayNight != null && s.hour >= 0f) dayNight.hour = s.hour;
        if (weather != null) weather.target = s.weather;

        Vector3 pos = SnapToGround(s.position);
        Vector3 eye = pos + Vector3.up * 1.6f;
        Vector3 dir = s.lookAt - eye;
        float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
        float pitch = -Mathf.Atan2(dir.y, new Vector2(dir.x, dir.z).magnitude) * Mathf.Rad2Deg;

        titleText.text = $"{i + 1}/{stops.Length}   {s.title}";
        bodyText.text = "";
        footerText.text = i == stops.Length - 1
            ? "[N] selesai     [B] kembali     [G] akhiri tur"
            : "[N / Space] lanjut     [B] kembali     [G] akhiri tur";

        if (moveRoutine != null) StopCoroutine(moveRoutine);
        if (typing != null) { StopCoroutine(typing); typing = null; }
        moveRoutine = StartCoroutine(MoveTo(pos, yaw, pitch, instant ? 0.01f : moveDuration, s.narration));
    }

    IEnumerator MoveTo(Vector3 pos, float yaw, float pitch, float duration, string narration)
    {
        moving = true;
        Vector3 p0 = player.transform.position;
        float y0 = player.Yaw;
        float pt0 = player.Pitch;
        float yawDelta = Mathf.DeltaAngle(y0, yaw);
        float far = Vector3.Distance(p0, pos);
        for (float t = 0f; t < 1f; t += Time.deltaTime / duration)
        {
            float e = t * t * (3f - 2f * t);
            // loncat kecil agar terasa seperti berjalan, bukan meluncur
            Vector3 p = Vector3.Lerp(p0, pos, e);
            p.y += Mathf.Sin(e * Mathf.PI) * Mathf.Min(1.2f, far * 0.02f);
            player.Teleport(p, y0 + yawDelta * e, Mathf.Lerp(pt0, pitch, e));
            yield return null;
        }
        player.Teleport(pos, yaw, pitch);
        moving = false;
        typing = StartCoroutine(Type(narration));
    }

    IEnumerator Type(string text)
    {
        bodyText.text = text;
        bodyText.maxVisibleCharacters = 0;
        bodyText.ForceMeshUpdate();
        int total = bodyText.textInfo.characterCount;
        float shown = 0f;
        while (shown < total)
        {
            shown += charsPerSecond * Time.deltaTime;
            bodyText.maxVisibleCharacters = Mathf.FloorToInt(shown);
            yield return null;
        }
        bodyText.maxVisibleCharacters = 99999;
        typing = null;
    }

    void FinishTyping()
    {
        if (typing != null) StopCoroutine(typing);
        typing = null;
        bodyText.maxVisibleCharacters = 99999;
    }

    static Vector3 SnapToGround(Vector3 p)
    {
        var hits = Physics.RaycastAll(new Vector3(p.x, 80f, p.z), Vector3.down, 200f, ~0, QueryTriggerInteraction.Ignore);
        float best = float.NegativeInfinity;
        foreach (var h in hits)
        {
            if (h.collider.GetComponentInParent<PlayerController>() != null) continue;
            if (h.collider.name == "Batas") continue;
            best = Mathf.Max(best, h.point.y);
        }
        p.y = float.IsNegativeInfinity(best) ? p.y : best + 0.08f;
        return p;
    }

    // ------------------------------------------------------------------
    // UI
    // ------------------------------------------------------------------

    void Toast(string message)
    {
        if (toastText == null) return;
        toastText.text = message;
        toastText.alpha = 1f;
        toastTimer = 3.5f;
    }

    void BuildUI()
    {
        var canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;
        var t = canvas.transform;

        panel = new GameObject("PanelTur", typeof(RectTransform));
        panel.transform.SetParent(t, false);
        var rt = (RectTransform)panel.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0, 40);
        rt.sizeDelta = new Vector2(1400, 270);
        panel.AddComponent<Image>().color = new Color(0.02f, 0.06f, 0.12f, 0.82f);

        titleText = MakeText("Judul", panel.transform, 40, FontStyles.Bold, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -16), new Vector2(-60, 56));
        titleText.color = new Color(1f, 0.85f, 0.4f);
        bodyText = MakeText("Narasi", panel.transform, 29, FontStyles.Normal, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0, -8), new Vector2(-60, -130));
        bodyText.alignment = TextAlignmentOptions.TopLeft;
        footerText = MakeText("Petunjuk", panel.transform, 24, FontStyles.Italic, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 14), new Vector2(-60, 36));
        footerText.alignment = TextAlignmentOptions.BottomRight;
        footerText.color = new Color(0.7f, 0.85f, 1f);
        panel.SetActive(false);

        toastText = MakeText("Toast", t, 28, FontStyles.Normal, new Vector2(0, 0), new Vector2(0, 0), new Vector2(30, 30), new Vector2(900, 50));
        toastText.alignment = TextAlignmentOptions.BottomLeft;
        toastText.rectTransform.pivot = new Vector2(0, 0);
        toastText.alpha = 0f;
    }

    static TMP_Text MakeText(string name, Transform parent, float size, FontStyles style, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 sizeDelta)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = aMin; rt.anchorMax = aMax;
        rt.pivot = new Vector2(0.5f, aMin.y >= 1f ? 1f : (aMax.y <= 0f ? 0f : 0.5f));
        rt.anchoredPosition = pos; rt.sizeDelta = sizeDelta;
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.fontSize = size; tmp.fontStyle = style; tmp.color = Color.white;
        tmp.alignment = TextAlignmentOptions.TopLeft;
        tmp.raycastTarget = false;
        return tmp;
    }

    // ------------------------------------------------------------------
    // Daftar titik tur. Fakta dari Antara, Detik, Liputan6, dan Wikipedia (lihat README).
    // ------------------------------------------------------------------

    static Stop[] DefaultStops()
    {
        return new[]
        {
            new Stop {
                title = "Selamat datang di Pantai Kenjeran",
                narration = "Pantai Kenjeran ada di Kecamatan Bulak, Surabaya, menghadap Selat Madura. Dari tepinya, Jembatan Suramadu terlihat memanjang ke laut. Diorama ini merangkum sudut pantainya: dermaga, kampung nelayan, perahu, dan jembatan. Ikuti tur singkat ini, atau tekan G kapan saja untuk berhenti.",
                position = new Vector3(0, 0, 20), lookAt = new Vector3(0, 8, 140), hour = 10f },
            new Stop {
                title = "Perahu nelayan bercat cerah",
                narration = "Perahu di dermaga ini meniru gaya perahu nelayan pesisir Madura: lambung melengkung yang naik di haluan dan buritan, dicat warna-warni, dengan mata yang dilukis di sisi haluan. Di Kenjeran, pengunjung juga bisa naik perahu tradisional berkeliling untuk melihat Suramadu dari sisi laut.",
                position = new Vector3(0, 0, 37), lookAt = new Vector3(6.5f, 1.2f, 43), hour = 10f },
            new Stop {
                title = "Dermaga dan nelayan",
                narration = "Pagi hari adalah waktu nelayan menambatkan perahu yang penuh hasil tangkapan. Lihat nelayan yang duduk memancing di tepi dermaga: pelampung merahnya sesekali tenggelam saat ikan menyambar. Tiang dermaga ini menancap sampai dasar laut.",
                position = new Vector3(0, 0, 44), lookAt = new Vector3(2.5f, 0.8f, 49), hour = 8f },
            new Stop {
                title = "Mercusuar (elemen diorama)",
                narration = "Mercusuar ini tambahan kami untuk diorama, bukan bangunan asli Kenjeran. Fungsinya mengingatkan peran lampu penuntun bagi kapal: saat malam, sorot lampunya berputar menyapu laut. Perhatikan juga lampu dermaga yang ikut menyala.",
                position = new Vector3(0, 0, 38), lookAt = new Vector3(0, 11, 57.5f), hour = 19f },
            new Stop {
                title = "Kampung nelayan",
                narration = "Di sekitar Kenjeran ada permukiman nelayan, seperti Nambangan dan Kedung Cowek. Rumah-rumah panggung di diorama ini berdiri di atas tiang, lengkap dengan jemuran ikan asin dan lampu teras yang menyala otomatis saat gelap. Di dekatnya, seorang nelayan sedang menambal jaring.",
                position = new Vector3(-17, 0, 4), lookAt = new Vector3(-18, 3, -10), hour = 17f },
            new Stop {
                title = "Jembatan Suramadu",
                narration = "Suramadu menghubungkan Surabaya di Pulau Jawa dengan Bangkalan di Pulau Madura. Panjangnya 5.438 meter, jembatan terpanjang di Indonesia. Pembangunan dimulai 20 Agustus 2003 dan jembatan diresmikan 10 Juni 2009. Bentang utamanya 434 meter, diapit dua bentang samping 192 meter, dengan menara kabel setinggi 140 meter. Tinggi bebasnya 35 meter agar kapal tetap bisa lewat. Di diorama ini ukurannya disederhanakan.",
                position = new Vector3(-8, 0, 24), lookAt = new Vector3(-35, 20, 215), hour = 19f },
            new Stop {
                title = "Di sekitar Kenjeran",
                narration = "Tidak jauh dari pantai ada Kenjeran Park dengan Klenteng Sanggar Agung, tempat ibadah umat Tridharma yang diresmikan tahun 1999. Patung Dewi Kwan Im di sana tingginya sekitar 20 meter. Ada juga Jembatan Suroboyo sepanjang 800 meter dan lebar 18 meter, tempat menikmati senja. Sanggar Agung kini ditampilkan sebagai kompleks klenteng bergaya low-poly; Jembatan Suroboyo belum dimodelkan.",
                position = new Vector3(48, 0, 24), lookAt = new Vector3(72, 4, -2), hour = 17.5f },
            new Stop {
                title = "Kuliner dan Sentra Ikan Bulak",
                narration = "Pantai Kenjeran terkenal dengan kulinernya: sate kerang, lontong kupang, degan yang diminum langsung dari buahnya, dan berbagai ikan asap. Sentra Ikan Bulak kini terlihat di diorama: gedung dua lantai dengan stan hasil laut dan area kuliner.",
                position = new Vector3(-44, 0, 23), lookAt = new Vector3(-68, 4, -2), hour = 12f },
            new Stop {
                title = "Selamat menjelajah",
                narration = "Itulah tur singkatnya. Sekarang kamu bebas berkeliling: kumpulkan 5 ikan untuk nelayan, tahan T untuk mempercepat waktu, tekan C untuk mengganti cuaca, dan Tab untuk membuka atau menutup peta mini. Klik objek untuk membaca infonya.",
                position = new Vector3(0, 0, 20), lookAt = new Vector3(0, 6, 150), hour = 17.5f },
        };
    }
}
