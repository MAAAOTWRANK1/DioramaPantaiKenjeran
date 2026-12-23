using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Peta mini pojok kanan atas: kamera ortografis dari atas mengikuti pemain,
/// panah menunjukkan arah pandang. Tab untuk menampilkan / menyembunyikan.
/// Dibuat sepenuhnya saat runtime.
/// </summary>
public class MiniMap : MonoBehaviour
{
    public float orthoSize = 55f;
    public float height = 120f;
    public int resolution = 320;
    public float uiSize = 280f;

    Camera cam;
    RenderTexture rt;
    GameObject root;
    RectTransform arrow;
    Transform player;
    PlayerController pc;

    void Start()
    {
        pc = FindFirstObjectByType<PlayerController>();
        player = pc != null ? pc.transform : null;
        var canvas = FindFirstObjectByType<Canvas>();
        if (player == null || canvas == null) { enabled = false; return; }

        rt = new RenderTexture(resolution, resolution, 16) { name = "MiniMapRT" };
        var camGO = new GameObject("MiniMapCamera");
        camGO.transform.SetParent(transform, false);
        cam = camGO.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = orthoSize;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.10f, 0.30f, 0.42f);
        cam.targetTexture = rt;
        cam.nearClipPlane = 1f;
        cam.farClipPlane = height * 2f;
        cam.cullingMask = ~0;
        cam.allowHDR = false;
        var data = cam.GetUniversalAdditionalCameraData();
        data.renderPostProcessing = false;
        data.requiresDepthTexture = true;      // dibutuhkan shader air
        data.renderShadows = false;
        camGO.transform.rotation = Quaternion.Euler(90, 0, 0);

        root = new GameObject("PetaMini", typeof(RectTransform));
        root.transform.SetParent(canvas.transform, false);
        var r = (RectTransform)root.transform;
        r.anchorMin = r.anchorMax = new Vector2(1, 1);
        r.pivot = new Vector2(1, 1);
        r.anchoredPosition = new Vector2(-30, -80);
        r.sizeDelta = new Vector2(uiSize + 12, uiSize + 12);
        root.AddComponent<Image>().color = new Color(1, 1, 1, 0.9f);      // bingkai
        root.GetComponent<Image>().raycastTarget = false;

        var mapGO = new GameObject("Peta", typeof(RectTransform));
        mapGO.transform.SetParent(root.transform, false);
        var mr = (RectTransform)mapGO.transform;
        mr.anchorMin = mr.anchorMax = new Vector2(0.5f, 0.5f);
        mr.sizeDelta = new Vector2(uiSize, uiSize);
        var raw = mapGO.AddComponent<RawImage>();
        raw.texture = rt;
        raw.raycastTarget = false;

        var arrowGO = new GameObject("Panah", typeof(RectTransform));
        arrowGO.transform.SetParent(root.transform, false);
        arrow = (RectTransform)arrowGO.transform;
        arrow.anchorMin = arrow.anchorMax = new Vector2(0.5f, 0.5f);
        arrow.sizeDelta = new Vector2(30, 30);
        var img = arrowGO.AddComponent<Image>();
        img.sprite = MakeArrowSprite();
        img.color = new Color(1f, 0.85f, 0.1f);
        img.raycastTarget = false;
    }

    void LateUpdate()
    {
        if (cam == null) return;
        if (PhotoModeController.IsActive) { cam.enabled = false; return; }
        var kb = Keyboard.current;
        if (kb != null && kb.tabKey.wasPressedThisFrame) root.SetActive(!root.activeSelf);
        if (!root.activeSelf) { cam.enabled = false; return; }
        cam.enabled = true;

        cam.transform.position = new Vector3(player.position.x, height, player.position.z);
        cam.transform.rotation = Quaternion.Euler(90, 0, 0);     // utara (+Z) di atas peta
        arrow.localRotation = Quaternion.Euler(0, 0, -player.eulerAngles.y);
    }

    void OnDestroy()
    {
        if (rt != null) rt.Release();
    }

    static Sprite MakeArrowSprite()
    {
        int n = 64;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        var clear = new Color(0, 0, 0, 0);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                // segitiga menghadap atas dengan lekuk di dasar
                float fy = y / (float)(n - 1);
                float half = (1f - fy) * 0.45f + 0.0f;               // lebar mengecil ke atas
                float dx = Mathf.Abs(x / (float)(n - 1) - 0.5f);
                bool inside = fy > 0.08f && fy < 0.95f && dx < half * 0.9f && !(fy < 0.3f && dx < (0.3f - fy) * 0.5f);
                bool edge = inside && (dx > half * 0.9f - 0.05f || fy < 0.12f);
                tex.SetPixel(x, y, inside ? (edge ? new Color(0.1f, 0.1f, 0.1f, 1f) : Color.white) : clear);
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
    }
}
