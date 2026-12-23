using UnityEngine;

/// <summary>
/// Rotasi terus-menerus. Pasang pada pivot lampu mercusuar
/// (parent dari Spot Light) atau kincir angin.
/// </summary>
public class Rotator : MonoBehaviour
{
    public Vector3 axis = Vector3.up;
    public float degreesPerSecond = 45f;
    public DayNightCycle onlyAtNight;   // opsional: isi agar hanya berputar saat malam

    void Update()
    {
        if (onlyAtNight != null && !onlyAtNight.IsNight) return;
        transform.Rotate(axis, degreesPerSecond * Time.deltaTime, Space.Self);
    }
}
