using UnityEngine;

/// <summary>
/// Kepiting pantai: berjalan menyamping secara acak, dan lari menjauh saat pemain mendekat.
/// </summary>
public class Crab : MonoBehaviour
{
    public float wanderSpeed = 0.35f, fleeSpeed = 1.8f, fleeDistance = 4f;
    public float minZ = -12f, maxZ = 20f, minX = -60f, maxX = 60f;

    Transform player;
    Vector3 dir;
    float timer;
    bool moving;

    void Start()
    {
        var p = GameObject.FindWithTag("Player");
        if (p != null) player = p.transform;
        Pick();
    }

    void Pick()
    {
        timer = Random.Range(1.5f, 4f);
        moving = Random.value < 0.6f;
        float side = Random.value < 0.5f ? -1f : 1f;
        dir = transform.right * side;
    }

    void Update()
    {
        float speed = wanderSpeed;
        bool flee = false;
        if (player != null)
        {
            Vector3 away = transform.position - player.position;
            away.y = 0;
            if (away.magnitude < fleeDistance)
            {
                flee = true;
                speed = fleeSpeed;
                // jalan menyamping: putar badan agar sisinya menghadap arah lari
                Vector3 side = Vector3.Cross(Vector3.up, away.normalized);
                dir = Vector3.Dot(side, transform.right) >= 0 ? side : -side;
                dir = Vector3.Lerp(dir, away.normalized, 0.5f).normalized;
            }
        }
        if (!flee)
        {
            timer -= Time.deltaTime;
            if (timer <= 0f) Pick();
        }
        if (flee || moving)
        {
            Vector3 p = transform.position + dir * speed * Time.deltaTime;
            p.x = Mathf.Clamp(p.x, minX, maxX);
            p.z = Mathf.Clamp(p.z, minZ, maxZ);
            if (Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out var hit, 8f)) p.y = hit.point.y;
            transform.position = p;
            // goyang kecil saat berjalan
            transform.rotation = Quaternion.Euler(0, transform.eulerAngles.y, Mathf.Sin(Time.time * 20f) * 3f);
        }
    }
}
