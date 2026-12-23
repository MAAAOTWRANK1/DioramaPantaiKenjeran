using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Layar judul, menu jeda (Esc / Start), dan pengaturan (sensitivitas, volume, kualitas, layar penuh).
/// Seluruh antarmuka dibuat saat runtime di Canvas yang sudah ada.
/// </summary>
public class GameMenu : MonoBehaviour
{
    enum Page { None, Title, Pause, Settings }

    /// True selama menu terbuka; skrip lain (mis. TourGuide) tidak boleh membaca input.
    public static bool Blocking { get; private set; }

    PlayerController player;
    UIManager ui;
    TourGuide tour;

    GameObject root, titlePage, pausePage, settingsPage;
    Image fade;
    TMP_Text qualityLabel, fullscreenLabel, sensValue, volValue;
    Slider sensSlider, volSlider;
    Page page = Page.None, settingsBack = Page.Pause;
    bool viaHelp;
    bool started;

    const string VolKey = "KenjeranVolume";

    IEnumerator Start()
    {
        player = FindFirstObjectByType<PlayerController>();
        ui = FindFirstObjectByType<UIManager>();
        tour = FindFirstObjectByType<TourGuide>();
        Blocking = false;
        AudioListener.volume = PlayerPrefs.GetFloat(VolKey, 0.9f);
        BuildUI();
        yield return null;                  // tunggu UIManager.Start selesai
        Show(Page.Title);
        StartCoroutine(FadeIn());
    }

    void OnDisable()
    {
        Blocking = false;
        Time.timeScale = 1f;
    }

    IEnumerator FadeIn()
    {
        for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / 1.6f)
        {
            fade.color = new Color(0, 0, 0, 1f - t);
            yield return null;
        }
        fade.color = Color.clear;
        fade.gameObject.SetActive(false);
    }

    void Update()
    {
        // Bantuan dibuka dari menu: kembalikan menu setelah ditutup
        if (viaHelp && ui != null && !ui.IsHelpOpen)
        {
            viaHelp = false;
            root.SetActive(true);
            SetBlocked(true);
        }

        var kb = Keyboard.current;
        var pad = Gamepad.current;
        bool esc = kb != null && kb.escapeKey.wasPressedThisFrame;
        bool start = pad != null && pad.startButton.wasPressedThisFrame;

        if (esc || start)
        {
            switch (page)
            {
                case Page.None:
                    if (!viaHelp && (ui == null || !ui.IsHelpOpen)) Show(Page.Pause);
                    break;
                case Page.Pause: Resume(); break;
                case Page.Settings: Show(settingsBack); break;
            }
        }
    }

    // ------------------------------------------------------------------

    void Show(Page p)
    {
        page = p;
        bool open = p != Page.None;
        root.SetActive(open);
        titlePage.SetActive(p == Page.Title);
        pausePage.SetActive(p == Page.Pause);
        settingsPage.SetActive(p == Page.Settings);
        if (open && p != Page.Settings) Time.timeScale = p == Page.Pause ? 0f : 1f;
        SetBlocked(open);
        if (p == Page.Settings) RefreshSettings();
        // Layar judul: latar tipis agar diorama terlihat di belakang
        root.GetComponent<Image>().color = p == Page.Title ? new Color(0.02f, 0.06f, 0.12f, 0.55f) : new Color(0.02f, 0.06f, 0.12f, 0.88f);
    }

    void SetBlocked(bool blocked)
    {
        Blocking = blocked;
        if (player != null)
        {
            player.inputEnabled = !blocked;
            player.LockCursor(!blocked);
        }
        if (!blocked) Time.timeScale = 1f;
    }

    void Resume()
    {
        page = Page.None;
        root.SetActive(false);
        Time.timeScale = 1f;
        SetBlocked(false);
    }

    void StartExploring() { Resume(); }

    void StartTourFromMenu()
    {
        Resume();
        if (tour != null) tour.StartTour();
    }

    void OpenHelp()
    {
        viaHelp = true;
        root.SetActive(false);
        Time.timeScale = 1f;
        if (ui != null) ui.SetHelp(true);
        Blocking = true;
    }

    void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ------------------------------------------------------------------
    // Pengaturan
    // ------------------------------------------------------------------

    void RefreshSettings()
    {
        float mult = player != null ? player.mouseSensitivity / 0.06f : 1f;
        sensSlider.SetValueWithoutNotify(Mathf.Clamp(mult, sensSlider.minValue, sensSlider.maxValue));
        sensValue.text = $"{mult:0.0}x";
        volSlider.SetValueWithoutNotify(AudioListener.volume);
        volValue.text = $"{Mathf.RoundToInt(AudioListener.volume * 100)}%";
        qualityLabel.text = $"Kualitas grafis: {QualitySettings.names[QualitySettings.GetQualityLevel()]}";
        fullscreenLabel.text = Screen.fullScreen ? "Layar penuh: Ya" : "Layar penuh: Tidak";
    }

    void OnSens(float v)
    {
        if (player != null) player.SetSensitivity(v * 0.06f);
        sensValue.text = $"{v:0.0}x";
    }

    void OnVolume(float v)
    {
        AudioListener.volume = v;
        PlayerPrefs.SetFloat(VolKey, v);
        volValue.text = $"{Mathf.RoundToInt(v * 100)}%";
    }

    void NextQuality()
    {
        int n = QualitySettings.names.Length;
        QualitySettings.SetQualityLevel((QualitySettings.GetQualityLevel() + 1) % n, true);
        RefreshSettings();
    }

    void ToggleFullscreen()
    {
        Screen.fullScreen = !Screen.fullScreen;
        fullscreenLabel.text = Screen.fullScreen ? "Layar penuh: Tidak" : "Layar penuh: Ya";   // status berubah setelah frame ini
    }

    // ------------------------------------------------------------------
    // Pembuatan UI
    // ------------------------------------------------------------------

    void BuildUI()
    {
        var canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        root = Rect("MenuRoot", canvas.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        root.AddComponent<Image>().color = new Color(0.02f, 0.06f, 0.12f, 0.55f);

        // Judul
        titlePage = Rect("Judul", root.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Label(titlePage.transform, "Diorama Pantai Kenjeran", 86, FontStyles.Bold, new Vector2(0.5f, 0.5f), new Vector2(0, 330), new Vector2(1500, 120)).color = new Color(1f, 0.88f, 0.45f);
        Label(titlePage.transform, "Wisata virtual Pantai Kenjeran dan Jembatan Suramadu, Surabaya", 34, FontStyles.Italic, new Vector2(0.5f, 0.5f), new Vector2(0, 240), new Vector2(1500, 60));
        Btn(titlePage.transform, "Mulai Jelajah", new Vector2(0, 100), StartExploring);
        Btn(titlePage.transform, "Tur Berpemandu", new Vector2(0, 0), StartTourFromMenu);
        Btn(titlePage.transform, "Pengaturan", new Vector2(0, -100), () => { settingsBack = Page.Title; Show(Page.Settings); });
        Btn(titlePage.transform, "Bantuan dan Kontrol", new Vector2(0, -200), OpenHelp);
        Btn(titlePage.transform, "Keluar", new Vector2(0, -300), Quit);
        Label(titlePage.transform, "Final Project Grafika Komputer, Institut Teknologi Sepuluh Nopember", 24, FontStyles.Normal, new Vector2(0.5f, 0f), new Vector2(0, 40), new Vector2(1500, 40)).alpha = 0.7f;

        // Jeda
        pausePage = Rect("Jeda", root.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Label(pausePage.transform, "Dijeda", 70, FontStyles.Bold, new Vector2(0.5f, 0.5f), new Vector2(0, 250), new Vector2(900, 100));
        Btn(pausePage.transform, "Lanjutkan", new Vector2(0, 110), Resume);
        Btn(pausePage.transform, "Pengaturan", new Vector2(0, 10), () => { settingsBack = Page.Pause; Show(Page.Settings); });
        Btn(pausePage.transform, "Bantuan dan Kontrol", new Vector2(0, -90), OpenHelp);
        Btn(pausePage.transform, "Keluar", new Vector2(0, -190), Quit);

        // Pengaturan
        settingsPage = Rect("Pengaturan", root.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Label(settingsPage.transform, "Pengaturan", 64, FontStyles.Bold, new Vector2(0.5f, 0.5f), new Vector2(0, 300), new Vector2(900, 90));
        Label(settingsPage.transform, "Sensitivitas mouse", 32, FontStyles.Normal, new Vector2(0.5f, 0.5f), new Vector2(-330, 190), new Vector2(500, 50)).alignment = TextAlignmentOptions.Left;
        sensSlider = MakeSlider(settingsPage.transform, new Vector2(150, 190), 0.2f, 4f, OnSens);
        sensValue = Label(settingsPage.transform, "1.0x", 30, FontStyles.Bold, new Vector2(0.5f, 0.5f), new Vector2(470, 190), new Vector2(140, 50));
        Label(settingsPage.transform, "Volume suara", 32, FontStyles.Normal, new Vector2(0.5f, 0.5f), new Vector2(-330, 90), new Vector2(500, 50)).alignment = TextAlignmentOptions.Left;
        volSlider = MakeSlider(settingsPage.transform, new Vector2(150, 90), 0f, 1f, OnVolume);
        volValue = Label(settingsPage.transform, "90%", 30, FontStyles.Bold, new Vector2(0.5f, 0.5f), new Vector2(470, 90), new Vector2(140, 50));
        qualityLabel = BtnLabel(Btn(settingsPage.transform, "Kualitas grafis", new Vector2(0, -20), NextQuality, 700));
        fullscreenLabel = BtnLabel(Btn(settingsPage.transform, "Layar penuh", new Vector2(0, -120), ToggleFullscreen, 700));
        Btn(settingsPage.transform, "Kembali", new Vector2(0, -250), () => Show(settingsBack));
        Label(settingsPage.transform, "Sensitivitas juga bisa diubah saat bermain dengan tombol [ dan ]", 24, FontStyles.Italic, new Vector2(0.5f, 0.5f), new Vector2(0, -340), new Vector2(1200, 40)).alpha = 0.75f;

        // Layar hitam untuk fade-in saat mulai
        var f = Rect("Fade", canvas.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        fade = f.AddComponent<Image>();
        fade.color = Color.black;
        fade.raycastTarget = false;
        f.transform.SetAsLastSibling();
        root.transform.SetSiblingIndex(canvas.transform.childCount - 2);
    }

    static GameObject Rect(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 offMin, Vector2 offMax)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = aMin; rt.anchorMax = aMax; rt.offsetMin = offMin; rt.offsetMax = offMax;
        return go;
    }

    static TMP_Text Label(Transform parent, string text, float size, FontStyles style, Vector2 anchor, Vector2 pos, Vector2 sizeDelta)
    {
        var go = new GameObject("Teks", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = anchor; rt.pivot = new Vector2(0.5f, anchor.y);
        rt.anchoredPosition = pos; rt.sizeDelta = sizeDelta;
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text; tmp.fontSize = size; tmp.fontStyle = style;
        tmp.alignment = TextAlignmentOptions.Center; tmp.color = Color.white;
        tmp.raycastTarget = false;
        return tmp;
    }

    static GameObject Btn(Transform parent, string text, Vector2 pos, UnityEngine.Events.UnityAction onClick, float width = 520)
    {
        var go = new GameObject("Tombol_" + text, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(width, 78);
        var img = go.AddComponent<Image>();
        img.color = new Color(0.15f, 0.45f, 0.85f, 1f);
        var b = go.AddComponent<Button>();
        b.targetGraphic = img;
        var colors = b.colors;
        colors.highlightedColor = new Color(0.55f, 0.8f, 1f);
        colors.pressedColor = new Color(0.4f, 0.6f, 0.9f);
        b.colors = colors;
        b.onClick.AddListener(onClick);
        var lbl = Label(go.transform, text, 34, FontStyles.Bold, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width - 20, 70));
        lbl.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        lbl.alignment = TextAlignmentOptions.Center;
        return go;
    }

    static TMP_Text BtnLabel(GameObject btn) => btn.GetComponentInChildren<TMP_Text>();

    static Slider MakeSlider(Transform parent, Vector2 pos, float min, float max, UnityEngine.Events.UnityAction<float> onChange)
    {
        var go = Rect("Slider", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        var rt = (RectTransform)go.transform;
        rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(500, 40);

        var bg = Rect("Latar", go.transform, new Vector2(0, 0.35f), new Vector2(1, 0.65f), Vector2.zero, Vector2.zero);
        bg.AddComponent<Image>().color = new Color(1, 1, 1, 0.25f);

        var fillArea = Rect("AreaIsi", go.transform, new Vector2(0, 0.35f), new Vector2(1, 0.65f), new Vector2(5, 0), new Vector2(-15, 0));
        var fill = Rect("Isi", fillArea.transform, Vector2.zero, new Vector2(0, 1), Vector2.zero, new Vector2(10, 0));
        fill.AddComponent<Image>().color = new Color(1f, 0.85f, 0.35f);

        var handleArea = Rect("AreaGagang", go.transform, Vector2.zero, Vector2.one, new Vector2(10, 0), new Vector2(-10, 0));
        var handle = Rect("Gagang", handleArea.transform, Vector2.zero, new Vector2(0, 1), Vector2.zero, new Vector2(30, 0));
        var hImg = handle.AddComponent<Image>();
        hImg.color = Color.white;

        var s = go.AddComponent<Slider>();
        s.fillRect = (RectTransform)fill.transform;
        s.handleRect = (RectTransform)handle.transform;
        s.targetGraphic = hImg;
        s.direction = Slider.Direction.LeftToRight;
        s.minValue = min; s.maxValue = max;
        s.onValueChanged.AddListener(onChange);
        return s;
    }
}
