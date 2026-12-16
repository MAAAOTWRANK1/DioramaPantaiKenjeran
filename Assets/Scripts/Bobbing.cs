using UnityEngine;

/// <summary>
/// Animasi prosedural perahu: naik-turun (translasi sinus) dan
/// oleng kiri-kanan (rotasi sinus). Pasang pada perahu.
/// </summary>
public class Bobbing : MonoBehaviour
{
    public float height = 0.15f;      // amplitudo naik-turun (meter)
    public float speed = 1.2f;        // kecepatan gelombang
    public float rollAngle = 4f;      // derajat oleng
    public float pitchAngle = 2f;

    Vector3 startPos;
    Quaternion startRot;
    float offset;

    void Start()
    {
        startPos = transform.localPosition;
        startRot = transform.localRotation;
        offset = Random.Range(0f, 10f);   // supaya tiap perahu tidak bergerak serempak
    }

    void Update()
    {
        float t = Time.time * speed + offset;
        transform.localPosition = startPos + Vector3.up * Mathf.Sin(t) * height;
        transform.localRotation = startRot * Quaternion.Euler(
            Mathf.Sin(t * 0.8f) * pitchAngle, 0f, Mathf.Sin(t * 0.6f) * rollAngle);
    }
}
