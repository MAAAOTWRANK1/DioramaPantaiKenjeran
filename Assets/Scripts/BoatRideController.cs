using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

/// <summary>
/// Guided boat tour: waypoint translation, smooth yaw and procedural heave/roll.
/// The original dock boat is reused; the player cannot walk off the boat.
/// </summary>
[DefaultExecutionOrder(-80)]
public class BoatRideController : MonoBehaviour
{
    public static bool IsRiding { get; private set; }
    public bool IsBoardingArea => boat != null && !IsRiding &&
        Mathf.Abs(transform.position.x) <= 1.35f &&
        transform.position.z >= 39f && transform.position.z <= 47f;

    const float Speed = 9f;
    PlayerController player;
    CharacterController character;
    UIManager ui;
    Transform boat;
    Bobbing bobbing;
    Interactable interactable;
    TMP_Text status;
    Vector3[] route;
    Vector3 waterPosition, homePosition, savedScale;
    Quaternion homeRotation, heading;
    Vector3 savedPlayerPosition;
    float savedYaw, savedPitch, lookYaw, lookPitch, waveTime;
    int target;
    bool returning, wasBobbing, wasTransformable, savedExternal, savedCharacterEnabled;
    bool riding;

    public void Initialize(PlayerController owner)
    {
        player = owner;
        character = GetComponent<CharacterController>();
        ui = FindFirstObjectByType<UIManager>();
        var dockBoat = GameObject.Find("Environment/Perahu_1");
        if (dockBoat == null || ui == null) { enabled = false; return; }
        boat = dockBoat.transform;
        bobbing = boat.GetComponent<Bobbing>();
        interactable = boat.GetComponent<Interactable>();
        // Perahu_1 in both the saved scene and procedural builder is at (6.5, .3, 43).
        // Record X/Z and base heading before sailing; idle Bobbing may already have run.
        homePosition = new Vector3(boat.position.x, 0.3f, boat.position.z);
        homeRotation = Quaternion.Euler(0f, boat.eulerAngles.y, 0f);
        route = new[] { homePosition, new Vector3(29f, 0.3f, 43f),
            new Vector3(44f, 0.3f, 82f), new Vector3(34f, 0.3f, 125f),
            new Vector3(16f, 0.3f, 145f) };

        status = CreateStatus(ui.transform);
        status.enabled = false;
    }

    void Update()
    {
        if (boat == null || player == null || status == null) return;
        var kb = Keyboard.current;
        var mouse = Mouse.current;
        bool blocked = GameMenu.Blocking || ui.IsHelpOpen || PhotoModeController.IsActive ||
            Cursor.lockState != CursorLockMode.Locked || (kb != null && kb.escapeKey.wasPressedThisFrame);
        if (blocked)
        {
            status.enabled = false;
            return;
        }

        if (!riding)
        {
            bool available = IsBoardingArea && !player.externalControl && player.inputEnabled;
            status.enabled = available;
            if (available)
            {
                status.text = "[F] Naik perahu wisata • tur keliling pesisir";
                if (kb != null && kb.fKey.wasPressedThisFrame) Board();
            }
            return;
        }

        status.enabled = true;
        status.text = returning
            ? "TUR PERAHU  |  Kembali ke dermaga   •   Mouse: lihat   [P] Foto"
            : $"TUR PERAHU  |  Titik {target}/{route.Length - 1}   •   Mouse: lihat   [F] Kembali   [P] Foto";

        if (mouse != null)
        {
            Vector2 d = Vector2.ClampMagnitude(mouse.delta.ReadValue(), 120f) * player.mouseSensitivity;
            lookYaw = Mathf.Clamp(lookYaw + d.x, -175f, 175f);
            lookPitch = Mathf.Clamp(lookPitch - d.y, -75f, 75f);
        }
        if (kb != null && kb.fKey.wasPressedThisFrame && !returning)
        {
            returning = true;
            target = Mathf.Max(0, target - 1);
        }

        Vector3 destination = route[target];
        Vector3 direction = destination - waterPosition;
        direction.y = 0f;
        if (direction.sqrMagnitude > 0.001f)
        {
            Quaternion wanted = Quaternion.LookRotation(direction.normalized);
            heading = Quaternion.RotateTowards(heading, wanted, 105f * Time.deltaTime);
        }
        waterPosition = Vector3.MoveTowards(waterPosition, destination, Speed * Time.deltaTime);
        waveTime += Time.deltaTime;
        boat.SetPositionAndRotation(waterPosition + Vector3.up * (Mathf.Sin(waveTime * 1.6f) * 0.12f),
            heading * Quaternion.Euler(Mathf.Sin(waveTime * 1.1f) * 1.8f, 0f, Mathf.Sin(waveTime * 1.4f) * 3f));

        if ((waterPosition - destination).sqrMagnitude < 0.0001f)
        {
            if (returning && target == 0) { Disembark(); return; }
            if (!returning && target == route.Length - 1) { returning = true; target--; }
            else target += returning ? -1 : 1;
        }
    }

    void LateUpdate()
    {
        if (!riding || PhotoModeController.IsActive || boat == null) return;
        // Passenger position follows the boat's world transform. Camera stays upright.
        Vector3 seat = boat.TransformPoint(new Vector3(0f, 0.86f, 1.65f));
        transform.SetPositionAndRotation(seat, Quaternion.Euler(0, heading.eulerAngles.y + lookYaw, 0));
        player.cameraPivot.localRotation = Quaternion.Euler(lookPitch, 0f, 0f);
    }

    void Board()
    {
        if (riding || character == null || player.cameraPivot == null) return;
        savedPlayerPosition = player.transform.position;
        savedYaw = player.Yaw;
        savedPitch = player.Pitch;
        savedExternal = player.externalControl;
        savedCharacterEnabled = character.enabled;
        savedScale = boat.localScale;
        wasBobbing = bobbing != null && bobbing.enabled;
        wasTransformable = interactable != null && interactable.canTransform;
        if (bobbing != null) bobbing.enabled = false;
        if (interactable != null)
        {
            boat.localScale = interactable.originalScale;
            interactable.canTransform = false;
        }
        character.enabled = false;
        player.externalControl = true;
        riding = IsRiding = true;
        returning = false;
        waveTime = 0f;
        waterPosition = homePosition;
        heading = homeRotation;
        lookYaw = 0f;
        lookPitch = 0f;
        target = 1;
        ui.ShowPrompt(null);
        if (ui.infoPanel != null) ui.infoPanel.SetActive(false);
        ui.ShowMessage("Tur Perahu Kenjeran",
            "Perahu mengikuti jalur wisata otomatis menuju laut. Lihat Suramadu dari perahu. Tekan F untuk kembali lebih awal, atau P untuk mengambil foto.", 6f);
    }

    void Disembark()
    {
        if (!riding) return;
        riding = IsRiding = false;
        if (boat != null)
        {
            boat.SetPositionAndRotation(homePosition, homeRotation);
            boat.localScale = savedScale;
        }
        if (bobbing != null) bobbing.enabled = wasBobbing;
        if (interactable != null) interactable.canTransform = wasTransformable;
        if (player != null)
        {
            // Safe landing: centre of the saved dock deck, away from railings.
            player.Teleport(new Vector3(0f, 0.38f, Mathf.Clamp(savedPlayerPosition.z, 40f, 46f)), savedYaw, savedPitch);
            character.enabled = savedCharacterEnabled;
            player.externalControl = savedExternal;
        }
        if (status != null) status.enabled = false;
        if (ui != null) ui.ShowMessage("Tur Perahu Selesai", "Kamu sudah kembali ke dermaga. Tekan F di area ini jika ingin mengulang.", 4f);
    }

    void OnDisable()
    {
        if (riding)
        {
            // During scene unloading the camera/UI may already have been destroyed.
            if (gameObject.scene.isLoaded && player != null && player.cameraPivot != null &&
                character != null && boat != null && ui != null && ui.infoPanel != null)
                Disembark();
            else { riding = false; IsRiding = false; }
        }
        if (status != null) status.enabled = false;
    }

    static TMP_Text CreateStatus(Transform parent)
    {
        var go = new GameObject("BoatRideStatus", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 143f);
        rt.sizeDelta = new Vector2(1450f, 48f);
        var txt = go.AddComponent<TextMeshProUGUI>();
        txt.fontSize = 28f;
        txt.color = new Color(1f, 0.88f, 0.40f);
        txt.fontStyle = FontStyles.Bold;
        txt.alignment = TextAlignmentOptions.Center;
        txt.raycastTarget = false;
        return txt;
    }
}
