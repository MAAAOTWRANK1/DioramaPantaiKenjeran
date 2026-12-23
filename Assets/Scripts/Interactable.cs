using UnityEngine;

/// <summary>
/// Tandai objek yang bisa diklik. Isi nama dan deskripsi di Inspector.
/// Objek wajib punya Collider. Centang canTransform agar objek bisa
/// diputar (Q/E) dan diskalakan (scroll).
/// </summary>
public class Interactable : MonoBehaviour
{
    public string displayName = "Rumah Panggung";
    [TextArea(2, 5)] public string description = "Rumah khas pesisir yang dibangun di atas tiang kayu.";
    public string assetSource = "Kenney Pirate Kit (CC0)";   // sumber aset, ikut tampil di panel info

    [Header("Transformasi oleh pengguna")]
    public bool canTransform = true;
    public float minScale = 0.5f;
    public float maxScale = 2f;

    [HideInInspector] public Vector3 originalScale;

    void Awake() => originalScale = transform.localScale;
}
