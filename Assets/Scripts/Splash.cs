using UnityEngine;

/// <summary>
/// BONUS particle: saat batu masuk ke trigger air (tag "Water"),
/// munculkan efek percikan lalu perlambat batu seolah tenggelam.
/// Pasang pada prefab batu. Air = plane dengan Box Collider (Is Trigger) bertag Water.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class Splash : MonoBehaviour
{
    public ParticleSystem splashPrefab;
    public AudioClip splashSound;          // opsional
    public float waterDrag = 4f;

    bool splashed;

    void OnTriggerEnter(Collider other)
    {
        if (splashed || !other.CompareTag("Water")) return;
        splashed = true;

        if (splashPrefab != null)
        {
            var fx = Instantiate(splashPrefab, transform.position, Quaternion.Euler(-90f, 0f, 0f));
            fx.Play();
            Destroy(fx.gameObject, fx.main.duration + fx.main.startLifetime.constantMax);
        }
        if (splashSound != null) AudioSource.PlayClipAtPoint(splashSound, transform.position);

        var rb = GetComponent<Rigidbody>();
        rb.linearDamping = waterDrag;      // Unity 6. Di Unity 2022 ganti menjadi rb.drag
    }
}
