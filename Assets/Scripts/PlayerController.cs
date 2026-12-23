using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Kamera orang pertama: WASD / panah untuk berjalan, mouse untuk melihat,
/// Shift untuk berlari, Space untuk melompat, [ dan ] untuk mengatur sensitivitas mouse,
/// Esc untuk melepas kursor.
/// Gerakan dibuat halus (percepatan dan perlambatan), lompat memaafkan keterlambatan,
/// dan sensitivitas disimpan di PlayerPrefs.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Referensi")]
    public Transform cameraPivot;          // isi dengan Main Camera (child)

    [Header("Gerak")]
    public float walkSpeed = 5f;
    public float runSpeed = 9f;
    public float acceleration = 18f;       // makin besar makin responsif
    public float airControl = 0.5f;        // 0..1, kendali saat di udara
    public float jumpHeight = 1.3f;
    public float gravity = -15f;

    [Header("Mouse")]
    [Tooltip("Derajat per piksel. Bisa diubah saat bermain dengan [ dan ].")]
    public float mouseSensitivity = 0.06f;
    public float lookSmoothing = 0.55f;    // 0 = mentah, mendekati 1 = sangat halus
    public float maxLookAngle = 85f;

    // Dipakai UIManager untuk menghentikan kontrol saat panel bantuan terbuka
    [HideInInspector] public bool inputEnabled = true;
    // Dipakai TourGuide: pemain digerakkan oleh skrip lain
    [HideInInspector] public bool externalControl;

    public float Yaw => transform.eulerAngles.y;
    public float Pitch => pitch;
    public System.Action<string> OnSettingChanged;

    const string PrefKey = "KenjeranMouseSens";
    const float MinSens = 0.01f, MaxSens = 0.3f;

    CharacterController controller;
    Vector3 planarVelocity;
    float verticalVelocity;
    float pitch;
    Vector2 smoothedLook;
    float coyote;                           // sisa waktu "masih boleh lompat" setelah meninggalkan tanah
    float jumpBuffer;                       // lompat yang ditekan sedikit sebelum mendarat

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        controller.stepOffset = 0.5f;
        controller.slopeLimit = 55f;
        controller.skinWidth = 0.05f;
        if (PlayerPrefs.HasKey(PrefKey)) mouseSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(PrefKey), MinSens, MaxSens);
    }

    void Start()
    {
        LockCursor(inputEnabled);   // tetap lepas jika panel bantuan sudah terbuka
        // Runtime installation keeps the saved scene and the procedural Setup Scene compatible.
        if (gameObject.scene.name == "Kenjeran")
        {
            LandmarkBuilder.Install();
            HouseInterior.Install();
            SceneFixes.Install();
            if (GetComponent<BoatRideController>() == null)
                gameObject.AddComponent<BoatRideController>().Initialize(this);
            if (GetComponent<PhotoModeController>() == null)
                gameObject.AddComponent<PhotoModeController>().Initialize(this);
        }
    }

    void Update()
    {
        var kb = Keyboard.current;
        var mouse = Mouse.current;
        if (kb == null || mouse == null) return;

        if (kb.escapeKey.wasPressedThisFrame) LockCursor(false);
        if (mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked && inputEnabled)
            LockCursor(true);

        // Sensitivitas: bisa diatur kapan saja (selama tidak ada panel yang menahan input)
        if (inputEnabled)
        {
            if (kb.rightBracketKey.wasPressedThisFrame) AdjustSensitivity(1.25f);
            if (kb.leftBracketKey.wasPressedThisFrame) AdjustSensitivity(0.8f);
        }

        if (externalControl) return;

        if (!inputEnabled || Cursor.lockState != CursorLockMode.Locked)
        {
            ApplyGravityOnly();
            return;
        }

        // --- ROTASI: yaw pada badan, pitch pada kamera ---
        Vector2 raw = mouse.delta.ReadValue();
        var pad = Gamepad.current;
        if (pad != null)
        {
            // stik kanan: 160 derajat per detik pada sensitivitas standar
            Vector2 rs = pad.rightStick.ReadValue();
            raw += rs * (160f * Time.deltaTime / Mathf.Max(0.0001f, mouseSensitivity)) * (mouseSensitivity / 0.06f) ;
        }
        raw = Vector2.ClampMagnitude(raw, 120f);            // buang lonjakan mendadak
        // perataan eksponensial yang tidak bergantung frame rate
        float k = 1f - Mathf.Pow(lookSmoothing, Time.deltaTime * 60f);
        smoothedLook = Vector2.Lerp(smoothedLook, raw, k);
        Vector2 look = smoothedLook * mouseSensitivity;
        transform.Rotate(Vector3.up * look.x);
        pitch = Mathf.Clamp(pitch - look.y, -maxLookAngle, maxLookAngle);
        cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);

        // --- TRANSLASI: arah gerak relatif terhadap arah pandang ---
        Vector2 input = Vector2.zero;
        if (kb.wKey.isPressed || kb.upArrowKey.isPressed) input.y += 1;
        if (kb.sKey.isPressed || kb.downArrowKey.isPressed) input.y -= 1;
        if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) input.x += 1;
        if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) input.x -= 1;
        if (pad != null) input += pad.leftStick.ReadValue();
        input = Vector2.ClampMagnitude(input, 1f);

        bool run = kb.leftShiftKey.isPressed || (pad != null && (pad.leftStickButton.isPressed || pad.leftTrigger.ReadValue() > 0.5f));
        float speed = run ? runSpeed : walkSpeed;
        Vector3 wish = (transform.right * input.x + transform.forward * input.y) * speed;
        float accel = acceleration * (controller.isGrounded ? 1f : airControl);
        planarVelocity = Vector3.MoveTowards(planarVelocity, wish, accel * Time.deltaTime * Mathf.Max(speed, 1f) * 0.5f);

        // --- Lompat dan gravitasi ---
        if (controller.isGrounded) { coyote = 0.12f; if (verticalVelocity < 0) verticalVelocity = -2f; }
        else coyote -= Time.deltaTime;
        if (kb.spaceKey.wasPressedThisFrame || (pad != null && pad.buttonSouth.wasPressedThisFrame)) jumpBuffer = 0.12f; else jumpBuffer -= Time.deltaTime;
        if (jumpBuffer > 0f && coyote > 0f)
        {
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            jumpBuffer = 0f; coyote = 0f;
        }
        verticalVelocity += gravity * Time.deltaTime;

        Vector3 move = planarVelocity;
        move.y = verticalVelocity;
        controller.Move(move * Time.deltaTime);
    }

    public void SetSensitivity(float value)
    {
        mouseSensitivity = Mathf.Clamp(value, MinSens, MaxSens);
        PlayerPrefs.SetFloat(PrefKey, mouseSensitivity);
    }

    void AdjustSensitivity(float factor)
    {
        mouseSensitivity = Mathf.Clamp(mouseSensitivity * factor, MinSens, MaxSens);
        PlayerPrefs.SetFloat(PrefKey, mouseSensitivity);
        OnSettingChanged?.Invoke($"Sensitivitas mouse: {mouseSensitivity / 0.06f:0.0}x   ( [ kurangi   ] tambah )");
    }

    void ApplyGravityOnly()
    {
        planarVelocity = Vector3.zero;
        verticalVelocity += gravity * Time.deltaTime;
        if (controller.isGrounded && verticalVelocity < 0) verticalVelocity = -2f;
        controller.Move(Vector3.up * verticalVelocity * Time.deltaTime);
    }

    /// Dipakai tur berpemandu: pindahkan pemain tanpa terhalang CharacterController.
    public void Teleport(Vector3 position, float yaw, float newPitch)
    {
        if (controller == null) controller = GetComponent<CharacterController>();
        controller.enabled = false;
        transform.position = position;
        transform.rotation = Quaternion.Euler(0, yaw, 0);
        pitch = Mathf.Clamp(newPitch, -maxLookAngle, maxLookAngle);
        if (cameraPivot != null) cameraPivot.localRotation = Quaternion.Euler(pitch, 0, 0);
        controller.enabled = true;
        planarVelocity = Vector3.zero;
        verticalVelocity = 0f;
        smoothedLook = Vector2.zero;
        jumpBuffer = coyote = 0f;
    }

    public void LockCursor(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}
