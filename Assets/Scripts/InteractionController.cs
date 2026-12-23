using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Raycast dari tengah layar. Jika mengenai Interactable:
///  - tampilkan prompt
///  - klik kiri  : panel info
///  - Q / E      : ROTASI objek
///  - scroll     : SKALA objek (dibatasi min/max)
///  - R          : kembalikan skala awal
/// Pasang pada Main Camera.
/// </summary>
public class InteractionController : MonoBehaviour
{
    public float reach = 6f;
    public float rotateSpeed = 90f;      // derajat per detik
    public float scaleStep = 0.1f;       // per satu klik scroll
    public LayerMask interactMask = ~0;
    public UIManager ui;

    Camera cam;
    Interactable current;
    PlayerController player;
    ObjectHighlight highlight;

    void Start()
    {
        cam = GetComponent<Camera>();
        player = GetComponentInParent<PlayerController>();
        highlight = GetComponent<ObjectHighlight>();
        if (highlight == null) highlight = gameObject.AddComponent<ObjectHighlight>();
    }

    void ClearFocus()
    {
        if (ui != null && current != null) ui.ShowPrompt(null);
        current = null;
        if (highlight != null) highlight.Clear();
    }

    void OnDisable() => ClearFocus();

    void Update()
    {
        if (cam == null || GameMenu.Blocking || (ui != null && ui.IsHelpOpen) ||
            (player != null && player.externalControl) || Cursor.lockState != CursorLockMode.Locked)
        {
            ClearFocus();
            return;
        }

        Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        Interactable hit = null;
        if (Physics.Raycast(ray, out RaycastHit info, reach, interactMask, QueryTriggerInteraction.Ignore))
            hit = info.collider.GetComponentInParent<Interactable>();

        // Saat berada di dalam rumah atau teras, rumah itu tidak disorot
        if (hit != null && hit.TryGetComponent(out HouseZone zone) && zone.Contains(cam.transform.position))
            hit = null;

        if (hit != current)
        {
            current = hit;
            highlight?.SetTarget(current);
            ui?.ShowPrompt(current != null
                ? $"{current.displayName}  [Klik] info" + (current.canTransform ? "  [Q/E] putar  [Scroll] skala" : "")
                : null);
        }
        if (current == null) return;

        var kb = Keyboard.current;
        var mouse = Mouse.current;

        if (kb == null || mouse == null) return;

        if (mouse.leftButton.wasPressedThisFrame && Cursor.lockState == CursorLockMode.Locked)
            ui?.ShowInfo(current);

        if (!current.canTransform) return;

        // ROTASI pada sumbu Y dunia
        float dir = 0f;
        if (kb.qKey.isPressed) dir -= 1f;
        if (kb.eKey.isPressed) dir += 1f;
        if (dir != 0f) current.transform.Rotate(Vector3.up, dir * rotateSpeed * Time.deltaTime, Space.World);

        // SKALA seragam, relatif terhadap skala awal
        float scroll = mouse.scroll.ReadValue().y;
        if (Mathf.Abs(scroll) > 0.01f)
        {
            float factor = current.transform.localScale.x / current.originalScale.x;
            factor = Mathf.Clamp(factor + Mathf.Sign(scroll) * scaleStep, current.minScale, current.maxScale);
            current.transform.localScale = current.originalScale * factor;
        }

        if (kb.rKey.wasPressedThisFrame) current.transform.localScale = current.originalScale;
    }
}
