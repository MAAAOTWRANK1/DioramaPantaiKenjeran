using UnityEngine;

/// <summary>
/// Nelayan berbentuk low-poly dengan animasi prosedural:
/// memancing di dermaga (pelampung naik-turun, sesekali ikan menarik),
/// berjalan bolak-balik di pantai, atau duduk memperbaiki jaring.
/// </summary>
public class Fisherman : MonoBehaviour
{
    public enum Mode { Memancing, BerjalanBolakBalik, MemperbaikiJaring }
    public Mode mode;
    public Transform body, armL, armR, legL, legR;

    [Header("Berjalan")]
    public Vector3 pointA, pointB;
    public float speed = 0.9f;
    public float pauseTime = 3f;

    [Header("Memancing")]
    public Transform rodTip, bobber;
    public LineRenderer line;

    Vector3 bobberStart;
    Vector3 target;
    float pause;
    float t0;

    void Start()
    {
        t0 = Random.Range(0f, 10f);
        if (mode == Mode.Memancing)
        {
            SitPose();
            armL.localRotation = Quaternion.Euler(-55f, 0, 0);
            armR.localRotation = Quaternion.Euler(-60f, 0, 0);
            bobberStart = bobber.position;
        }
        else if (mode == Mode.MemperbaikiJaring)
        {
            SitPose();
        }
        else
        {
            transform.position = pointA;
            target = pointB;
        }
    }

    void SitPose()
    {
        body.localPosition = new Vector3(0, 0.3f, 0);
        legL.localRotation = Quaternion.Euler(-85f, 0, 0);
        legR.localRotation = Quaternion.Euler(-85f, 0, 0);
    }

    void Update()
    {
        float t = Time.time + t0;
        switch (mode)
        {
            case Mode.Memancing: Fish(t); break;
            case Mode.MemperbaikiJaring:
                armL.localRotation = Quaternion.Euler(-70f + Mathf.Sin(t * 2.2f) * 18f, 0, 0);
                armR.localRotation = Quaternion.Euler(-70f + Mathf.Sin(t * 2.2f + 1.6f) * 18f, 0, 0);
                body.localRotation = Quaternion.Euler(12f + Mathf.Sin(t * 0.7f) * 3f, 0, 0);
                break;
            default: Walk(t); break;
        }
    }

    void Fish(float t)
    {
        // Ikan menarik tiap ~18 detik: pelampung tenggelam sebentar dan joran menunduk
        float cyc = Mathf.Repeat(t, 18f);
        float bite = cyc > 16.2f ? Mathf.Sin((cyc - 16.2f) / 1.8f * Mathf.PI) : 0f;
        Vector3 p = bobberStart + Vector3.up * (Mathf.Sin(t * 1.4f) * 0.04f - bite * 0.12f);
        bobber.position = p;
        line.SetPosition(0, rodTip.position);
        line.SetPosition(1, Vector3.Lerp(rodTip.position, p, 0.5f) + Vector3.down * 0.25f);
        line.SetPosition(2, p);
        body.localRotation = Quaternion.Euler(bite * 8f, 0, 0);
    }

    void Walk(float t)
    {
        if (pause > 0f)
        {
            pause -= Time.deltaTime;
            Swing(0f);
            return;
        }
        Vector3 pos = transform.position;
        Vector3 flat = new Vector3(target.x - pos.x, 0, target.z - pos.z);
        if (flat.magnitude < 0.3f)
        {
            target = target == pointB ? pointA : pointB;
            pause = pauseTime;
            return;
        }
        Vector3 dir = flat.normalized;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 4f);
        pos += dir * speed * Time.deltaTime;
        if (Physics.Raycast(pos + Vector3.up * 5f, Vector3.down, out var hit, 12f)) pos.y = hit.point.y;
        transform.position = pos;
        Swing(1f);
    }

    void Swing(float amount)
    {
        float s = Mathf.Sin(Time.time * speed * 5f) * 28f * amount;
        legL.localRotation = Quaternion.Euler(s, 0, 0);
        legR.localRotation = Quaternion.Euler(-s, 0, 0);
        armL.localRotation = Quaternion.Euler(-s * 0.8f, 0, 0);
        armR.localRotation = Quaternion.Euler(s * 0.8f, 0, 0);
    }
}
