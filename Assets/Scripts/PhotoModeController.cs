using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Free camera within a bounded radius. FOV controls perspective projection.
/// Clean PNG capture, with all interface elements hidden during the capture.
/// </summary>
[DefaultExecutionOrder(-100)]
public class PhotoModeController : MonoBehaviour
{
    public static bool IsActive { get; private set; }

    PlayerController player;
    UIManager ui;
    Camera cameraView;
    Canvas gameCanvas, photoCanvas;
    TMP_Text controls;
    Transform pivot;
    Vector3 savedLocalPosition, anchor;
    Quaternion savedLocalRotation;
    float savedFov, yaw, pitch;
    bool savedExternal, savedCanvasEnabled, capturing, active;
    string notice = "";
    float noticeUntil;

    public void Initialize(PlayerController owner)
    {
        player = owner;
        pivot = owner.cameraPivot;
        cameraView = pivot != null ? pivot.GetComponent<Camera>() : null;
        ui = FindFirstObjectByType<UIManager>();
        gameCanvas = ui != null ? ui.GetComponent<Canvas>() : null;
        if (cameraView == null || gameCanvas == null) enabled = false;
    }

    void Update()
    {
        var kb = Keyboard.current;
        var mouse = Mouse.current;
        if (kb == null || cameraView == null) return;
        bool pause = kb.escapeKey.wasPressedThisFrame ||
            (Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame);
        if (!active)
        {
            if (kb.pKey.wasPressedThisFrame && !GameMenu.Blocking && !ui.IsHelpOpen &&
                player.inputEnabled && Cursor.lockState == CursorLockMode.Locked &&
                (!player.externalControl || BoatRideController.IsRiding))
                Enter();
            return;
        }
        if (kb.pKey.wasPressedThisFrame || pause || GameMenu.Blocking || ui.IsHelpOpen || Cursor.lockState != CursorLockMode.Locked)
        {
            Exit();
            return;
        }
        if (capturing) return;

        float dt = Time.unscaledDeltaTime;
        if (mouse != null)
        {
            Vector2 d = Vector2.ClampMagnitude(mouse.delta.ReadValue(), 120f) * player.mouseSensitivity;
            yaw += d.x;
            pitch = Mathf.Clamp(pitch - d.y, -85f, 85f);
            cameraView.fieldOfView = Mathf.Clamp(cameraView.fieldOfView -
                Mathf.Sign(mouse.scroll.ReadValue().y) * (Mathf.Abs(mouse.scroll.ReadValue().y) > 0.01f ? 3f : 0f), 25f, 90f);
        }
        pivot.rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 movement = Vector3.zero;
        if (kb.wKey.isPressed || kb.upArrowKey.isPressed) movement += pivot.forward;
        if (kb.sKey.isPressed || kb.downArrowKey.isPressed) movement -= pivot.forward;
        if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) movement += pivot.right;
        if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) movement -= pivot.right;
        if (kb.eKey.isPressed) movement += Vector3.up;
        if (kb.qKey.isPressed) movement -= Vector3.up;
        float speed = kb.leftShiftKey.isPressed ? 8f : 3f;
        Vector3 desired = anchor + Vector3.ClampMagnitude(pivot.position + Vector3.ClampMagnitude(movement, 1f) * speed * dt - anchor, 12f);
        desired.y = Mathf.Max(desired.y, 0.65f);
        Vector3 delta = desired - pivot.position;
        if (delta.sqrMagnitude > 0.000001f)
        {
            float distance = delta.magnitude;
            // Don't pass through buildings; ignore the player and the broad dock/boat
            // interaction proxy colliders, which are not exact geometry.
            foreach (var hit in Physics.SphereCastAll(pivot.position, 0.15f, delta.normalized,
                         distance, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.transform.IsChildOf(player.transform)) continue;
                if (hit.collider.GetComponent<Interactable>() != null) continue;
                distance = Mathf.Min(distance, Mathf.Max(0f, hit.distance - 0.03f));
            }
            pivot.position += delta.normalized * distance;
        }

        controls.text = $"PHOTO MODE    FOV {cameraView.fieldOfView:0}°\n" +
            "Mouse lihat  •  WASD geser  •  Q/E turun/naik  •  Scroll zoom  •  Shift cepat\n" +
            "[F12] Simpan PNG   [P] Keluar" +
            (Time.unscaledTime < noticeUntil ? "\n" + notice : "");
        if (kb.f12Key.wasPressedThisFrame) StartCoroutine(Capture());
    }

    void Enter()
    {
        savedLocalPosition = pivot.localPosition;
        savedLocalRotation = pivot.localRotation;
        savedFov = cameraView.fieldOfView;
        savedExternal = player.externalControl;
        savedCanvasEnabled = gameCanvas.enabled;
        anchor = pivot.position;
        Vector3 angles = pivot.eulerAngles;
        yaw = angles.y;
        pitch = Mathf.DeltaAngle(0f, angles.x);
        player.externalControl = true;
        active = IsActive = true;
        gameCanvas.enabled = false;
        if (photoCanvas == null) BuildOverlay();
        photoCanvas.enabled = true;
        notice = "";
        noticeUntil = 0f;
    }

    void Exit()
    {
        if (!active) return;
        active = IsActive = false;
        if (pivot != null)
        {
            pivot.localPosition = savedLocalPosition;
            pivot.localRotation = savedLocalRotation;
        }
        if (cameraView != null) cameraView.fieldOfView = savedFov;
        if (gameCanvas != null) gameCanvas.enabled = savedCanvasEnabled;
        if (photoCanvas != null) photoCanvas.enabled = false;
        if (player != null) player.externalControl = savedExternal;
    }

    IEnumerator Capture()
    {
        if (capturing) yield break;
        capturing = true;
        photoCanvas.enabled = false;
        yield return new WaitForEndOfFrame();
        Texture2D screenshot = null;
        if (active)
        {
            try
            {
                string folder = Path.Combine(Application.persistentDataPath, "Photos");
                Directory.CreateDirectory(folder);
                string filename = "Kenjeran_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") + ".png";
                screenshot = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(folder, filename), screenshot.EncodeToPNG());
                notice = "Foto tersimpan: " + filename;
                Debug.Log("Photo Mode: " + Path.Combine(folder, filename));
            }
            catch (Exception ex)
            {
                notice = "Gagal menyimpan foto. Periksa Console.";
                Debug.LogWarning("Photo Mode: " + ex.Message);
            }
        }
        if (screenshot != null) Destroy(screenshot);
        noticeUntil = Time.unscaledTime + 5f;
        capturing = false;
        if (photoCanvas != null) photoCanvas.enabled = active;
    }

    void BuildOverlay()
    {
        var root = new GameObject("PhotoModeOverlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        photoCanvas = root.GetComponent<Canvas>();
        photoCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        photoCanvas.sortingOrder = 100;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        var panel = new GameObject("Controls", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(root.transform, false);
        var rt = (RectTransform)panel.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 30f);
        rt.sizeDelta = new Vector2(1430f, 150f);
        panel.GetComponent<Image>().color = new Color(0.02f, 0.06f, 0.12f, 0.78f);
        panel.GetComponent<Image>().raycastTarget = false;
        var text = new GameObject("Text", typeof(RectTransform));
        text.transform.SetParent(panel.transform, false);
        var tr = (RectTransform)text.transform;
        tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one;
        tr.offsetMin = new Vector2(12, 6); tr.offsetMax = new Vector2(-12, -6);
        controls = text.AddComponent<TextMeshProUGUI>();
        controls.fontSize = 27f;
        controls.alignment = TextAlignmentOptions.Center;
        controls.color = Color.white;
        controls.raycastTarget = false;
    }

    void OnDisable()
    {
        StopAllCoroutines();
        Exit();
        capturing = false;
    }

    void OnDestroy()
    {
        if (photoCanvas != null) Destroy(photoCanvas.gameObject);
    }
}
