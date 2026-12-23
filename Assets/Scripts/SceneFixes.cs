using UnityEngine;

/// <summary>
/// Perbaikan tata letak dan collider scene Kenjeran, diterapkan saat Play.
/// </summary>
public static class SceneFixes
{
    public static void Install()
    {
        var env = GameObject.Find("Environment");
        if (env == null) return;

        // Jembatan dijauhkan dari Sentra Ikan Bulak
        var bridge = GameObject.Find("Suramadu");
        if (bridge != null)
        {
            var p = bridge.transform.position;
            bridge.transform.position = new Vector3(-35f, p.y, p.z);
        }

        // Semak yang menembus perahu di darat dipindah ke samping
        foreach (Transform child in env.transform)
            if (child.name.StartsWith("plant_bush") &&
                Vector2.Distance(new Vector2(child.position.x, child.position.z), new Vector2(30f, 5f)) < 1.5f)
                child.position = new Vector3(37f, child.position.y, 9f);

        // Collider lama terlalu besar sehingga terasa ada dinding tak terlihat
        for (int i = 1; i <= 4; i++)
        {
            var palm = env.transform.Find("PohonKelapa_" + i);
            if (!DisableBox(palm)) continue;
            var trunk = palm.gameObject.AddComponent<CapsuleCollider>();
            trunk.radius = 0.4f;
            trunk.height = 4f;
            trunk.center = new Vector3(0f, 2f, 0f);
        }

        Replace(env.transform.Find("ApiUnggun"), new Vector3(0f, 0.4f, 0f), new Vector3(1.5f, 0.8f, 1.5f));
        Replace(env.transform.Find("Kehidupan/Nelayan_Memancing"), new Vector3(0f, 0.7f, 0f), new Vector3(0.8f, 1.4f, 0.8f));

        // Objek yang diputar: kotak dihitung ulang mengikuti arah objeknya
        foreach (var name in new[] { "Perahu_1", "Perahu_2", "Perahu_3", "Perahu_Darat", "PerahuLayar/PerahuLayar_Badan" })
            Fit(env.transform.Find(name));
    }

    static bool DisableBox(Transform t)
    {
        var box = t != null ? t.GetComponent<BoxCollider>() : null;
        if (box == null || !box.enabled) return false;
        box.enabled = false;
        return true;
    }

    static void Replace(Transform t, Vector3 center, Vector3 size)
    {
        var box = t != null ? t.GetComponent<BoxCollider>() : null;
        if (box == null) return;
        box.center = center;
        box.size = size;
    }

    static void Fit(Transform root)
    {
        var box = root != null ? root.GetComponent<BoxCollider>() : null;
        if (box == null) return;
        var bounds = new Bounds();
        bool first = true;
        foreach (var filter in root.GetComponentsInChildren<MeshFilter>())
        {
            if (filter.sharedMesh == null) continue;
            var b = filter.sharedMesh.bounds;
            for (int i = 0; i < 8; i++)
            {
                var corner = b.center + Vector3.Scale(b.extents,
                    new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                var p = root.InverseTransformPoint(filter.transform.TransformPoint(corner));
                if (first) { bounds = new Bounds(p, Vector3.zero); first = false; }
                else bounds.Encapsulate(p);
            }
        }
        if (first) return;
        box.center = bounds.center;
        box.size = bounds.size;
    }
}
