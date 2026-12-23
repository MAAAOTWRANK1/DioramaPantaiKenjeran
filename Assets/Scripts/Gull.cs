using UnityEngine;

/// <summary>
/// Burung camar terbang melingkar di atas pantai, mengepakkan sayap dan miring saat berbelok.
/// </summary>
public class Gull : MonoBehaviour
{
    public Vector3 center;
    public float radiusX = 30f, radiusZ = 20f, height = 18f;
    public float speed = 0.25f;          // radian per detik
    public float phase;
    public Transform wingL, wingR;

    float angle;
    float flapOffset;

    void Start()
    {
        angle = phase;
        flapOffset = Random.Range(0f, 6f);
    }

    Vector3 PositionAt(float a)
    {
        return center + new Vector3(Mathf.Cos(a) * radiusX, height + Mathf.Sin(a * 3f + phase) * 1.5f, Mathf.Sin(a) * radiusZ);
    }

    void Update()
    {
        angle += speed * Time.deltaTime;
        Vector3 p = PositionAt(angle);
        Vector3 dir = PositionAt(angle + 0.02f) - p;
        transform.position = p;
        if (dir.sqrMagnitude > 1e-6f)
            transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up) * Quaternion.Euler(0, 0, -12f);

        // Mengepak beberapa kali, lalu meluncur
        float t = Time.time + flapOffset;
        float glide = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Sin(t * 0.5f) * 2f + 0.5f));
        float flap = Mathf.Sin(t * 9f) * 32f * glide + (1f - glide) * 6f;
        wingL.localRotation = Quaternion.Euler(0, 0, -flap);
        wingR.localRotation = Quaternion.Euler(0, 0, flap);
    }
}
