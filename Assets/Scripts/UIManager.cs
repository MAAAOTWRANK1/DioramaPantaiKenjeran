using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

/// <summary>
/// Semua UI: HUD (jam + siang/malam), prompt objek, panel info, panel bantuan.
/// Pasang pada objek Canvas. Buat child-nya di Inspector lalu seret ke field di bawah.
/// </summary>
public class UIManager : MonoBehaviour
{
    [Header("Referensi")]
    public DayNightCycle dayNight;
    public PlayerController player;
    public WeatherController weather;

    [Header("HUD")]
    public TMP_Text clockText;          // pojok kiri atas: "08:30  Siang"
    public TMP_Text promptText;         // tengah bawah crosshair

    [Header("Panel info objek")]
    public GameObject infoPanel;
    public TMP_Text infoTitle;
    public TMP_Text infoBody;
    public float infoDuration = 5f;

    [Header("Panel bantuan")]
    public GameObject helpPanel;        // berisi daftar kontrol
    public bool showHelpOnStart = true;

    public bool IsHelpOpen => helpPanel != null && helpPanel.activeSelf;

    float infoTimer;

    void Start()
    {
        infoPanel.SetActive(false);
        promptText.text = "";
        SetHelp(showHelpOnStart);
        if (gameObject.scene.name == "Kenjeran" && helpPanel != null)
        {
            var body = helpPanel.transform.Find("HelpBody");
            var help = body != null ? body.GetComponent<TMP_Text>() : null;
            if (help != null)
            {
                help.text += "\n\nF : naik perahu di dermaga / kembali lebih awal\nP : Photo Mode (F12 simpan PNG); objek yang disorot berwarna emas.";
                help.fontSize = 23f;
            }
        }
    }

    void Update()
    {
        if (!PhotoModeController.IsActive && Keyboard.current != null && Keyboard.current.hKey.wasPressedThisFrame && (!GameMenu.Blocking || IsHelpOpen))
            SetHelp(!IsHelpOpen);

        if (dayNight != null)
            clockText.text = $"{dayNight.ClockText()}  {(dayNight.IsNight ? "Malam" : "Siang")}  {(weather != null ? weather.Label : "")}   [H] Bantuan  [G] Tur  [Tab] Peta  [P] Foto";

        if (infoPanel.activeSelf)
        {
            infoTimer -= Time.deltaTime;
            if (infoTimer <= 0f) infoPanel.SetActive(false);
        }
    }

    public void ShowPrompt(string text) => promptText.text = text ?? "";

    public void ShowInfo(Interactable obj)
    {
        infoTitle.text = obj.displayName;
        infoBody.text = $"{obj.description}\n\n<size=80%><i>Sumber aset: {obj.assetSource}</i></size>";
        infoPanel.SetActive(true);
        infoTimer = infoDuration;
    }

    // Pesan umum di panel info, misalnya saat misi selesai
    public void ShowMessage(string title, string body, float duration)
    {
        infoTitle.text = title;
        infoBody.text = body;
        infoPanel.SetActive(true);
        infoTimer = duration;
    }

    public void SetHelp(bool open)
    {
        helpPanel.SetActive(open);
        if (player != null)
        {
            player.inputEnabled = !open;
            player.LockCursor(!open);
        }
    }

    // Untuk tombol "Tutup" di panel bantuan (OnClick)
    public void CloseHelp() => SetHelp(false);
}
