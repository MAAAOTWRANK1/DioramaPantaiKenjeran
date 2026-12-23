using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Membuat rumah nelayan bisa dimasuki: tangga bisa dinaiki, pintu bisa dibuka (F),
/// dan bagian dalam diisi perabot. Dipasang saat Play, jadi tidak perlu Setup Scene.
/// Ukuran mengikuti BuildStiltHouse() di DioramaBuilders.cs.
/// </summary>
public static class HouseInterior
{
    const float W = 5.4f, D = 4.2f, FloorY = 1.5f, WallH = 2.5f;
    const float Top = FloorY + 0.06f;                 // permukaan lantai
    static readonly List<Material> made = new List<Material>();

    public static void Install()
    {
        made.RemoveAll(m => m == null);
        for (int i = 1; i <= 3; i++)
        {
            var house = GameObject.Find("RumahNelayan_" + i);
            if (house != null && house.transform.Find("Interior") == null) Build(house.transform);
        }
    }

    static void Build(Transform house)
    {
        var wallMat = Take(house, "Dinding");
        var woodDark = Take(house, "LisPapan");
        var doorMat = Take(house, "Pintu");
        var wood = Take(house, "Teras");
        if (wallMat == null || woodDark == null || doorMat == null || wood == null)
        {
            Debug.LogWarning("Bagian rumah tidak lengkap: " + house.name);
            return;
        }

        // Collider lama membungkus seluruh rumah sehingga tidak bisa dimasuki
        var old = house.GetComponent<BoxCollider>();
        if (old != null) old.enabled = false;
        // Rumah yang bisa dimasuki tidak boleh diputar/diskalakan, agar pemain tidak terjepit
        var info = house.GetComponent<Interactable>();
        if (info != null)
        {
            info.canTransform = false;
            info.description += " Naiki tangganya, arahkan ke pintu, lalu tekan F untuk masuk.";
        }

        house.gameObject.AddComponent<HouseZone>();
        var root = new GameObject("Interior").transform;
        root.SetParent(house, false);

        BuildShell(root, wallMat, woodDark, wood);
        BuildDoor(root, doorMat);
        BuildPorch(root, wood);
        BuildFurniture(root, wood, woodDark);
        MovePorchLamp(house);
    }

    // Sembunyikan mesh gabungan lama dan kembalikan materialnya
    static Material Take(Transform house, string part)
    {
        var t = house.Find(part);
        var r = t != null ? t.GetComponent<Renderer>() : null;
        if (r == null) return null;
        r.enabled = false;
        return r.sharedMaterial;
    }

    static void BuildShell(Transform root, Material wall, Material trim, Material wood)
    {
        float wy = Top + WallH / 2f;
        float side = W / 2f - 0.55f;                  // lebar dinding di kiri/kanan pintu
        float sx = 0.55f + side / 2f;

        Box(root, "DindingBelakang", new Vector3(0, wy, -D / 2f), new Vector3(W, WallH, 0.12f), wall);
        Box(root, "DindingKiri", new Vector3(-W / 2f, wy, 0), new Vector3(0.12f, WallH, D), wall);
        Box(root, "DindingKanan", new Vector3(W / 2f, wy, 0), new Vector3(0.12f, WallH, D), wall);
        Box(root, "DindingDepanKiri", new Vector3(-sx, wy, D / 2f), new Vector3(side, WallH, 0.12f), wall);
        Box(root, "DindingDepanKanan", new Vector3(sx, wy, D / 2f), new Vector3(side, WallH, 0.12f), wall);
        Box(root, "AtasPintu", new Vector3(0, Top + 2.25f, D / 2f), new Vector3(1.1f, 0.5f, 0.12f), wall);
        Box(root, "PlafonDalam", new Vector3(0, Top + WallH, 0), new Vector3(W, 0.06f, D), wood, false);

        // Lantai yang bisa diinjak (mesh lantai lama tetap dipakai sebagai tampilan)
        Solid(root, "LantaiRumah", new Vector3(0, FloorY, 0), new Vector3(W + 0.4f, 0.12f, D + 0.4f));

        for (int i = 0; i < 7; i++)
        {
            float y = FloorY + 0.3f + i * 0.35f;
            float front = y < Top + 2f ? side : W / 2f; // bilah bawah terputus di pintu
            float fx = W / 2f - front / 2f;
            Box(root, "Bilah", new Vector3(-fx, y, D / 2f + 0.07f), new Vector3(front, 0.03f, 0.02f), trim, false);
            Box(root, "Bilah", new Vector3(fx, y, D / 2f + 0.07f), new Vector3(front, 0.03f, 0.02f), trim, false);
            Box(root, "Bilah", new Vector3(0, y, -D / 2f - 0.07f), new Vector3(W, 0.03f, 0.02f), trim, false);
            Box(root, "Bilah", new Vector3(-W / 2f - 0.07f, y, 0), new Vector3(0.02f, 0.03f, D), trim, false);
            Box(root, "Bilah", new Vector3(W / 2f + 0.07f, y, 0), new Vector3(0.02f, 0.03f, D), trim, false);
        }
    }

    static void BuildDoor(Transform root, Material mat)
    {
        var hinge = new GameObject("EngselPintu").transform;
        hinge.SetParent(root, false);
        hinge.localPosition = new Vector3(-0.53f, Top, D / 2f);

        var panel = Box(hinge, "DaunPintu", new Vector3(0.52f, 0.99f, 0), new Vector3(1.04f, 1.98f, 0.07f), mat);
        var knob = Box(hinge, "Gagang", new Vector3(0.9f, 0.95f, 0), new Vector3(0.07f, 0.07f, 0.18f), Make(new Color(0.85f, 0.68f, 0.25f)), false);
        knob.transform.SetParent(panel.transform, true);

        // Interactable sendiri supaya petunjuk muncul saat diarahkan ke pintu
        var it = panel.AddComponent<Interactable>();
        it.displayName = "Pintu (F: buka/tutup)";
        it.description = "Pintu rumah nelayan. Tekan F untuk membuka atau menutup.";
        it.assetSource = "Dibuat dari kode";
        it.canTransform = false;
        panel.AddComponent<HouseDoor>().hinge = hinge;
    }

    static void BuildPorch(Transform root, Material wood)
    {
        float pz = D / 2f + 1.45f;
        Solid(root, "LantaiTeras", new Vector3(0, FloorY, D / 2f + 0.8f), new Vector3(W * 0.6f, 0.12f, 1.4f));

        // Pagar teras dengan celah di depan tangga
        float edge = W * 0.3f, gap = 0.65f;
        for (int s = -1; s <= 1; s += 2)
        {
            Box(root, "TiangPagar", new Vector3(s * edge, FloorY + 0.6f, pz), new Vector3(0.08f, 1.1f, 0.08f), wood, false);
            Box(root, "TiangPagar", new Vector3(s * gap, FloorY + 0.6f, pz), new Vector3(0.08f, 1.1f, 0.08f), wood, false);
            Box(root, "PagarDepan", new Vector3(s * (edge + gap) / 2f, FloorY + 1.1f, pz), new Vector3(edge - gap, 0.06f, 0.06f), wood, false);
            Box(root, "PagarSamping", new Vector3(s * edge, FloorY + 1.1f, D / 2f + 0.8f), new Vector3(0.06f, 0.06f, 1.4f), wood, false);
            Solid(root, "BatasDepan", new Vector3(s * (edge + gap) / 2f, Top + 0.55f, pz), new Vector3(edge - gap, 1.1f, 0.08f));
            Solid(root, "BatasSamping", new Vector3(s * edge, Top + 0.55f, D / 2f + 0.8f), new Vector3(0.08f, 1.1f, 1.4f));
        }

        // Anak tangga (tampilan) + bidang miring tak terlihat agar mulus dinaiki
        for (int i = 0; i < 4; i++)
            Box(root, "AnakTangga", new Vector3(0, Top - 0.34f - i * 0.375f, pz + 0.2f + i * 0.4f), new Vector3(1.2f, 0.1f, 0.4f), wood, false);
        Vector3 a = new Vector3(0, Top, pz - 0.05f);
        Vector3 b = new Vector3(0, -0.05f, pz + 1.75f);
        var rot = Quaternion.LookRotation((b - a).normalized, Vector3.up);
        var ramp = Solid(root, "TanggaNaik", (a + b) / 2f - rot * Vector3.up * 0.06f, new Vector3(1.2f, 0.12f, Vector3.Distance(a, b)));
        ramp.transform.localRotation = rot;
    }

    static void BuildFurniture(Transform root, Material wood, Material woodDark)
    {
        var cloth = Make(new Color(0.20f, 0.45f, 0.60f));
        var white = Make(new Color(0.90f, 0.88f, 0.82f));
        var mat = Make(new Color(0.72f, 0.58f, 0.30f));
        var clay = Make(new Color(0.62f, 0.32f, 0.20f));
        var net = Make(new Color(0.20f, 0.45f, 0.50f));

        // Dipan dan bantal di pojok kiri belakang
        Box(root, "Dipan", new Vector3(-1.75f, Top + 0.17f, -1.3f), new Vector3(1.7f, 0.34f, 1.3f), woodDark);
        Box(root, "Kasur", new Vector3(-1.75f, Top + 0.41f, -1.3f), new Vector3(1.62f, 0.14f, 1.22f), cloth, false);
        Box(root, "Bantal", new Vector3(-2.3f, Top + 0.54f, -1.3f), new Vector3(0.4f, 0.14f, 0.7f), white, false);

        // Meja makan dan dua bangku
        Box(root, "DaunMeja", new Vector3(1.5f, Top + 0.7f, -1.2f), new Vector3(1.2f, 0.08f, 0.8f), wood);
        for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
                Box(root, "KakiMeja", new Vector3(1.5f + sx * 0.52f, Top + 0.33f, -1.2f + sz * 0.32f), new Vector3(0.08f, 0.66f, 0.08f), woodDark, false);
        Box(root, "Bangku", new Vector3(0.6f, Top + 0.22f, -1.2f), new Vector3(0.4f, 0.44f, 0.4f), woodDark);
        Box(root, "Bangku", new Vector3(1.5f, Top + 0.22f, -0.35f), new Vector3(0.4f, 0.44f, 0.4f), woodDark);
        Box(root, "Piring", new Vector3(1.3f, Top + 0.76f, -1.2f), new Vector3(0.3f, 0.03f, 0.3f), white, false);
        Box(root, "Teko", new Vector3(1.8f, Top + 0.85f, -1.3f), new Vector3(0.2f, 0.22f, 0.2f), clay, false);

        // Rak dinding berisi guci
        Box(root, "Rak", new Vector3(2.48f, Top + 1.3f, 0.7f), new Vector3(0.28f, 0.06f, 1.4f), wood, false);
        for (int i = 0; i < 4; i++)
            Box(root, "Guci", new Vector3(2.48f, Top + 1.46f, 0.2f + i * 0.33f), new Vector3(0.18f, 0.26f, 0.18f), i % 2 == 0 ? clay : white, false);

        // Tikar, tempayan, dan gulungan jaring
        Box(root, "Tikar", new Vector3(0, Top + 0.012f, 0), new Vector3(1.8f, 0.015f, 1.3f), mat, false);
        Box(root, "Tempayan", new Vector3(2.25f, Top + 0.3f, 1.65f), new Vector3(0.5f, 0.6f, 0.5f), clay);
        Box(root, "Jaring", new Vector3(-2.2f, Top + 0.14f, 1.55f), new Vector3(0.6f, 0.28f, 0.7f), net);

        var lampGO = new GameObject("LampuDalam");
        lampGO.transform.SetParent(root, false);
        lampGO.transform.localPosition = new Vector3(0, Top + 2.15f, 0);
        var lamp = lampGO.AddComponent<Light>();
        lamp.type = LightType.Point;
        lamp.color = new Color(1f, 0.82f, 0.58f);
        lamp.range = 4.5f;
        lamp.intensity = 1.4f;
        lamp.shadows = LightShadows.None;
    }

    // Tiang lampu teras semula berada tepat di jalur menuju pintu
    static void MovePorchLamp(Transform house)
    {
        foreach (var part in new[] { "TiangLampuRumah", "LenteraRumah", "LampuRumah" })
        {
            var t = house.Find(part);
            if (t == null) continue;
            var p = t.localPosition;
            t.localPosition = new Vector3(1.35f, p.y, p.z);
            var col = t.GetComponent<Collider>();
            if (col != null) col.enabled = false;
        }
    }

    static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 size, Material mat, bool solid = true)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        if (!solid) Object.Destroy(go.GetComponent<Collider>());
        return go;
    }

    static GameObject Solid(Transform parent, string name, Vector3 pos, Vector3 size)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.AddComponent<BoxCollider>().size = size;
        return go;
    }

    static Material Make(Color color)
    {
        var existing = made.Find(m => m != null && m.color == color);
        if (existing != null) return existing;
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var mat = new Material(shader) { color = color };
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.1f);
        made.Add(mat);
        return mat;
    }
}
