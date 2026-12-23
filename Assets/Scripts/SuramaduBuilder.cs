using UnityEngine;

/// <summary>
/// BONUS Procedural Modeling: membangun Jembatan Suramadu dari primitive Unity lewat kode.
/// Jembatan utama cable-stayed: 2 bentang samping 192 m + bentang tengah 434 m,
/// 2 pylon berbentuk H setinggi ~140 m, kabel dari puncak pylon ke lantai jembatan.
/// Saat malam, lampu pylon dan tepi jembatan menyala dengan warna yang berganti.
///
/// Cara pakai: buat Empty "Suramadu" jauh di laut (misal 300-500 unit dari pantai),
/// pasang script ini, isi Day Night. Jembatan dibangun saat Play,
/// atau klik kanan komponen > "Build" untuk melihatnya di Editor.
/// Angka di bawah adalah ukuran nyata (meter); skala 0.1 = 1 unit Unity untuk 10 m.
/// Ketinggian lantai dan panjang jalan pendekat adalah penyederhanaan.
/// </summary>
public class SuramaduBuilder : MonoBehaviour
{
    [Header("Skala")]
    public float scale = 0.1f;

    [Header("Ukuran nyata (meter)")]
    public float mainSpan = 434f;        // bentang tengah
    public float sideSpan = 192f;        // bentang samping (kiri & kanan)
    public float pylonHeight = 140f;
    public float deckHeight = 35f;       // tinggi lantai dari muka air (perkiraan)
    public float deckWidth = 30f;
    public float deckThickness = 3f;
    public float approachLength = 500f;  // jalan pendekat tiap sisi (dipersingkat)
    public float approachEndHeight = 8f;
    public float pierSpacing = 40f;
    public int cablesPerSide = 10;       // kabel per sisi pylon, per baris
    public float pierDepth = 45f;        // tiang menembus air sampai dasar (meter)

    [Header("Tampilan")]
    public Material deckMaterial;
    public Material pylonMaterial;
    public Material cableMaterial;
    public float cableWidth = 0.08f;     // dalam unit Unity
    public DayNightCycle dayNight;
    public float lightCycleSpeed = 0.05f;
    public float lightIntensity = 3f;

    Material lampMaterial;
    Material pylonGlow;      // salinan material pylon yang ikut berpendar saat malam
    static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

    void Start() => Build();

    [ContextMenu("Build")]
    public void Build()
    {
        Clear();
        float s = scale;
        float L = mainSpan + 2f * sideSpan;          // panjang jembatan utama
        float pylonX = mainSpan / 2f;

        Material deckMat = deckMaterial ? deckMaterial : MakeMaterial(new Color(0.75f, 0.75f, 0.72f));
        Material pylonMat = pylonMaterial ? pylonMaterial : MakeMaterial(new Color(0.85f, 0.85f, 0.82f));
        Material cableMat = cableMaterial ? cableMaterial : MakeMaterial(new Color(0.95f, 0.95f, 0.95f));
        lampMaterial = MakeMaterial(Color.white);
        lampMaterial.EnableKeyword("_EMISSION");
        pylonGlow = new Material(pylonMat);
        pylonGlow.EnableKeyword("_EMISSION");

        // ---- 1. Lantai jembatan utama ----
        Box("Deck_Main", new Vector3(0, deckHeight, 0), new Vector3(L, deckThickness, deckWidth), 0f, deckMat);

        // Strip lampu di kedua tepi lantai
        for (int side = -1; side <= 1; side += 2)
            Box($"LampStrip_{side}", new Vector3(0, deckHeight + deckThickness / 2f + 0.5f, side * deckWidth / 2f),
                new Vector3(L, 2.5f, 1.5f), 0f, lampMaterial);

        // ---- 2. Jalan pendekat miring ke arah daratan ----
        for (int dir = -1; dir <= 1; dir += 2)
        {
            Vector3 a = new Vector3(dir * L / 2f, deckHeight, 0);
            Vector3 b = new Vector3(dir * (L / 2f + approachLength), approachEndHeight, 0);
            float len = Vector3.Distance(a, b);
            float angle = Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg;
            if (dir < 0) angle -= 180f;                // agar kubus tidak terbalik
            Box($"Deck_Approach_{dir}", (a + b) / 2f, new Vector3(len, deckThickness, deckWidth * 0.8f), angle, deckMat);

            // Tiang penyangga jalan pendekat (termasuk tiang di ujung daratan)
            Pier(dir * (L / 2f + approachLength), approachEndHeight, pylonMat);
            for (float d = pierSpacing; d < approachLength; d += pierSpacing)
            {
                float x = dir * (L / 2f + d);
                float h = Mathf.Lerp(deckHeight, approachEndHeight, d / approachLength);
                Pier(x, h, pylonMat);
            }
        }

        // ---- 3. Tiang penyangga bentang samping ----
        for (float x = pylonX + pierSpacing * 2f; x < L / 2f; x += pierSpacing * 2f)
        {
            Pier(x, deckHeight, pylonMat);
            Pier(-x, deckHeight, pylonMat);
        }

        // ---- 4. Dua pylon berbentuk H ----
        float legZ = deckWidth / 2f + 4f;
        float legSize = 8f;
        for (int p = -1; p <= 1; p += 2)
        {
            float x = p * pylonX;
            for (int side = -1; side <= 1; side += 2)
                Box($"Pylon_{p}_Leg_{side}", new Vector3(x, pylonHeight / 2f, side * legZ),
                    new Vector3(legSize, pylonHeight, legSize), 0f, pylonGlow);

            Box($"Pylon_{p}_BeamLow", new Vector3(x, deckHeight - 4f, 0), new Vector3(legSize, 6f, legZ * 2f), 0f, pylonMat);
            Box($"Pylon_{p}_BeamTop", new Vector3(x, pylonHeight * 0.88f, 0), new Vector3(legSize, 6f, legZ * 2f), 0f, pylonGlow);
            Box($"Pylon_{p}_Lamp", new Vector3(x, pylonHeight + 2f, 0), new Vector3(legSize + 2f, 4f, legZ * 2f + legSize), 0f, lampMaterial);

            // ---- 5. Kabel: pola kipas dari pylon ke lantai, dua arah, dua baris ----
            float spacing = (mainSpan / 2f - 10f) / cablesPerSide;
            for (int side = -1; side <= 1; side += 2)
            {
                float z = side * legZ;
                for (int i = 1; i <= cablesPerSide; i++)
                {
                    float topY = Mathf.Lerp(pylonHeight * 0.6f, pylonHeight * 0.85f, (float)i / cablesPerSide);
                    Vector3 top = new Vector3(x, topY, z);
                    // ke arah tengah dan ke arah bentang samping
                    Cable(top, new Vector3(x - p * i * spacing, deckHeight, z * 0.9f), cableMat);
                    Cable(top, new Vector3(x + p * i * spacing * (sideSpan / (mainSpan / 2f)), deckHeight, z * 0.9f), cableMat);
                }
            }
        }
    }

    void Update()
    {
        if (lampMaterial == null) return;
        bool night = dayNight != null && dayNight.IsNight;
        Color c = night
            ? Color.HSVToRGB(Mathf.Repeat(Time.time * lightCycleSpeed, 1f), 0.6f, 1f) * lightIntensity
            : Color.black;
        lampMaterial.SetColor(EmissionColor, c);
        if (pylonGlow != null) pylonGlow.SetColor(EmissionColor, c * 0.35f);
    }

    // ---------- helper ----------

    void Box(string name, Vector3 posMeters, Vector3 sizeMeters, float zAngle, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(transform, false);
        go.transform.localPosition = posMeters * scale;
        go.transform.localRotation = Quaternion.Euler(0, 0, zAngle);
        go.transform.localScale = sizeMeters * scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        RemoveCollider(go);
    }

    void Pier(float x, float height, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = "Pier";
        go.transform.SetParent(transform, false);
        // cylinder Unity tingginya 2 unit, jadi skala y = setengah tinggi
        // tiang turun sampai pierDepth di bawah muka air agar tidak melayang di perairan dangkal
        go.transform.localPosition = new Vector3(x, (height - pierDepth) / 2f, 0) * scale;
        go.transform.localScale = new Vector3(5f, (height + pierDepth) / 2f, 5f) * scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        RemoveCollider(go);
    }

    void Cable(Vector3 fromMeters, Vector3 toMeters, Material mat)
    {
        var go = new GameObject("Cable");
        go.transform.SetParent(transform, false);
        var lr = go.AddComponent<LineRenderer>();
        lr.useWorldSpace = false;
        lr.positionCount = 2;
        lr.SetPosition(0, fromMeters * scale);
        lr.SetPosition(1, toMeters * scale);
        lr.widthMultiplier = cableWidth;
        lr.sharedMaterial = mat;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    static void RemoveCollider(GameObject go)
    {
        var col = go.GetComponent<Collider>();
        if (col == null) return;
        if (Application.isPlaying) Destroy(col); else DestroyImmediate(col);
    }

    static Material MakeMaterial(Color color)
    {
        Shader sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh == null) sh = Shader.Find("Standard");
        var m = new Material(sh) { color = color };
        return m;
    }

    void Clear()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            var child = transform.GetChild(i).gameObject;
            if (Application.isPlaying) Destroy(child); else DestroyImmediate(child);
        }
    }
}
