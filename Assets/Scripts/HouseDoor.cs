using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Pintu rumah: arahkan pandangan ke pintu lalu tekan F. Pintu berayun ke dalam.</summary>
public sealed class HouseDoor : MonoBehaviour
{
    public Transform hinge;
    public float openAngle = 95f;
    public float speed = 180f;      // derajat per detik
    public float reach = 3f;

    bool open;
    float angle;

    void Update()
    {
        var kb = Keyboard.current;
        var cam = Camera.main;
        if (kb != null && cam != null && kb.fKey.wasPressedThisFrame &&
            Cursor.lockState == CursorLockMode.Locked && !GameMenu.Blocking && !PhotoModeController.IsActive)
        {
            var ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            if (Physics.Raycast(ray, out var hit, reach, ~0, QueryTriggerInteraction.Ignore) && hit.collider.gameObject == gameObject)
                open = !open;
        }
        angle = Mathf.MoveTowards(angle, open ? openAngle : 0f, speed * Time.deltaTime);
        if (hinge != null) hinge.localRotation = Quaternion.Euler(0f, angle, 0f);
    }
}
