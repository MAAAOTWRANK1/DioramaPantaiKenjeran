using UnityEngine;

/// <summary>
/// Ikan yang bisa diambil. Berputar dan melayang (rotasi + translasi),
/// hilang saat disentuh player (trigger dengan CharacterController).
/// </summary>
[RequireComponent(typeof(Collider))]
public class FishPickup : MonoBehaviour
{
    public FishMission mission;
    public ParticleSystem pickupEffect;   // opsional, dipakai ulang dari efek percikan
    public float spinSpeed = 90f;
    public float floatHeight = 0.2f;

    Vector3 startPos;

    void Start()
    {
        startPos = transform.position;
        GetComponent<Collider>().isTrigger = true;
    }

    void Update()
    {
        transform.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.World);
        transform.position = startPos + Vector3.up * Mathf.Sin(Time.time * 2f) * floatHeight;
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.GetComponent<CharacterController>() == null) return;
        if (pickupEffect != null)
        {
            var fx = Instantiate(pickupEffect, transform.position, Quaternion.Euler(-90f, 0f, 0f));
            fx.Play();
            Destroy(fx.gameObject, 2f);
        }
        if (mission != null) mission.Collect();
        Destroy(gameObject);
    }
}
