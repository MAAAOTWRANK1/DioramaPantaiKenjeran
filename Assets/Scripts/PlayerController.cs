using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Kamera orang pertama: WASD untuk berjalan, mouse untuk melihat,
/// Shift untuk berlari, Space untuk melompat, Esc untuk melepas kursor.
/// Pasang pada objek Player yang punya CharacterController,
/// dengan Main Camera sebagai child (posisi y kira-kira 1.6).
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Referensi")]
    public Transform cameraPivot;          // isi dengan Main Camera (child)

    [Header("Gerak")]
    public float walkSpeed = 3.5f;
    public float runSpeed = 6f;
    public float jumpHeight = 1.2f;
    public float gravity = -9.81f;

    [Header("Mouse")]
    public float mouseSensitivity = 0.1f;
    public float maxLookAngle = 85f;

    // Dipakai UIManager untuk menghentikan kontrol saat panel bantuan terbuka
    [HideInInspector] public bool inputEnabled = true;

    CharacterController controller;
    float verticalVelocity;
    float pitch;                            // rotasi kamera ke atas/bawah

    void Start()
    {
        controller = GetComponent<CharacterController>();
        LockCursor(inputEnabled);   // tetap lepas jika panel bantuan sudah terbuka
    }

    void Update()
    {
        var kb = Keyboard.current;
        var mouse = Mouse.current;
        if (kb == null || mouse == null) return;

        if (kb.escapeKey.wasPressedThisFrame) LockCursor(false);
        if (mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked && inputEnabled)
            LockCursor(true);

        if (!inputEnabled || Cursor.lockState != CursorLockMode.Locked)
        {
            ApplyGravityOnly();
            return;
        }

        // --- ROTASI: yaw pada badan, pitch pada kamera ---
        Vector2 look = mouse.delta.ReadValue() * mouseSensitivity;
        transform.Rotate(Vector3.up * look.x);
        pitch = Mathf.Clamp(pitch - look.y, -maxLookAngle, maxLookAngle);
        cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);

        // --- TRANSLASI: arah gerak relatif terhadap arah pandang ---
        Vector2 input = Vector2.zero;
        if (kb.wKey.isPressed) input.y += 1;
        if (kb.sKey.isPressed) input.y -= 1;
        if (kb.dKey.isPressed) input.x += 1;
        if (kb.aKey.isPressed) input.x -= 1;
        input = Vector2.ClampMagnitude(input, 1f);

        float speed = kb.leftShiftKey.isPressed ? runSpeed : walkSpeed;
        Vector3 move = (transform.right * input.x + transform.forward * input.y) * speed;

        // --- Lompat dan gravitasi ---
        if (controller.isGrounded && verticalVelocity < 0) verticalVelocity = -2f;
        if (controller.isGrounded && kb.spaceKey.wasPressedThisFrame)
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
        verticalVelocity += gravity * Time.deltaTime;
        move.y = verticalVelocity;

        controller.Move(move * Time.deltaTime);
    }

    void ApplyGravityOnly()
    {
        verticalVelocity += gravity * Time.deltaTime;
        if (controller.isGrounded && verticalVelocity < 0) verticalVelocity = -2f;
        controller.Move(Vector3.up * verticalVelocity * Time.deltaTime);
    }

    public void LockCursor(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}
