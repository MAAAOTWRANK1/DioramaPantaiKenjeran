using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// BONUS physics: klik kanan melempar batu (prefab dengan Rigidbody + Collider
/// + Splash.cs). Pasang pada Main Camera.
/// </summary>
public class StoneThrower : MonoBehaviour
{
    public Rigidbody stonePrefab;
    public float throwForce = 12f;
    public float upwardBoost = 3f;
    public float lifetime = 8f;          // batu dihapus agar scene tidak penuh
    public UIManager ui;

    PlayerController player;

    void Start() => player = GetComponentInParent<PlayerController>();

    void Update()
    {
        if (GameMenu.Blocking || (player != null && player.externalControl)) return;
        if (ui != null && ui.IsHelpOpen) return;
        if (Cursor.lockState != CursorLockMode.Locked) return;
        if (Mouse.current == null || !Mouse.current.rightButton.wasPressedThisFrame) return;

        Vector3 spawn = transform.position + transform.forward * 0.6f;
        Rigidbody stone = Instantiate(stonePrefab, spawn, Random.rotation);
        Vector3 force = transform.forward * throwForce + Vector3.up * upwardBoost;
        stone.AddForce(force, ForceMode.VelocityChange);
        stone.AddTorque(Random.insideUnitSphere * 5f, ForceMode.VelocityChange);
        Destroy(stone.gameObject, lifetime);
    }
}
