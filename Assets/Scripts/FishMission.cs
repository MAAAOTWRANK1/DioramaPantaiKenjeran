using UnityEngine;
using TMPro;

/// <summary>
/// Misi kecil: bantu nelayan mengumpulkan ikan yang tercecer di pantai dan dermaga.
/// Penghitung tampil di HUD; saat lengkap, muncul pesan selesai.
/// Pasang pada GameManager. Setiap ikan memakai FishPickup yang menunjuk ke sini.
/// </summary>
public class FishMission : MonoBehaviour
{
    public int target = 5;
    public TMP_Text counterText;     // HUD kanan atas
    public UIManager ui;

    int collected;
    public bool Completed => collected >= target;

    void Start() => Refresh();

    public void Collect()
    {
        if (Completed) return;
        collected++;
        Refresh();
        if (Completed && ui != null)
            ui.ShowMessage("Misi Selesai!",
                "Terima kasih! Semua ikan sudah terkumpul untuk nelayan Kenjeran.\n\nTahan T untuk mempercepat waktu dan lihat Suramadu menyala malam ini.", 8f);
    }

    void Refresh()
    {
        if (counterText == null) return;
        counterText.text = Completed
            ? "Misi selesai: ikan terkumpul " + collected + "/" + target
            : "Misi: kumpulkan ikan " + collected + "/" + target;
    }
}
