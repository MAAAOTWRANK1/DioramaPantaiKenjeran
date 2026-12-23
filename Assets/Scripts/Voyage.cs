using UnityEngine;

/// <summary>
/// Membuat objek (perahu layar) berlayar pelan bolak-balik di antara dua titik.
/// Pasang pada objek induk; perahu yang dibuai ombak (Bobbing) jadi anaknya.
/// </summary>
public class Voyage : MonoBehaviour
{
    public Vector3 pointA, pointB;
    public float speed = 2.2f;
    public float turnSpeed = 0.6f;

    Vector3 target;

    void Start()
    {
        transform.position = pointA;
        target = pointB;
        Face(true);
    }

    void Face(bool instant)
    {
        Vector3 d = target - transform.position;
        d.y = 0;
        if (d.sqrMagnitude < 1e-4f) return;
        var rot = Quaternion.LookRotation(d.normalized);
        transform.rotation = instant ? rot : Quaternion.Slerp(transform.rotation, rot, Time.deltaTime * turnSpeed);
    }

    void Update()
    {
        Vector3 d = target - transform.position;
        d.y = 0;
        if (d.magnitude < 3f)
        {
            target = target == pointB ? pointA : pointB;
            return;
        }
        Face(false);
        transform.position += transform.forward * speed * Time.deltaTime;
    }
}
