using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

/// <summary>
/// Pembangun aset prosedural untuk Minggu 2: tanah pantai berkontur, perahu Madura,
/// rumah panggung, dermaga, mercusuar, nelayan, camar, dan kepiting.
/// Bagian dari DioramaSceneSetup (partial class), jadi bisa memakai helper-nya.
/// </summary>
public static partial class DioramaSceneSetup
{
    const string ProcSource = "Dibuat prosedural lewat kode (proyek ini)";

    // =====================================================================
    // Util mesh
    // =====================================================================

    class Boxes
    {
        readonly List<CombineInstance> list = new List<CombineInstance>();
        static Mesh cubeMesh;
        static Mesh Cube()
        {
            if (cubeMesh == null)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cubeMesh = g.GetComponent<MeshFilter>().sharedMesh;
                Object.DestroyImmediate(g);
            }
            return cubeMesh;
        }
        public void Add(Vector3 center, Vector3 size, Vector3 euler = default(Vector3))
        {
            list.Add(new CombineInstance { mesh = Cube(), transform = Matrix4x4.TRS(center, Quaternion.Euler(euler), size) });
        }
        public GameObject Build(string name, Transform parent, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var mesh = new Mesh { name = name };
            mesh.CombineMeshes(list.ToArray(), true, true);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }
    }

    /// Kerucut terpotong (silinder bila r0 == r1) dengan tutup atas.
    static Mesh Frustum(string name, float r0, float r1, float y0, float y1, int seg, bool capTop = true)
    {
        var v = new List<Vector3>();
        var uv = new List<Vector2>();
        var t = new List<int>();
        for (int i = 0; i <= seg; i++)
        {
            float a = i / (float)seg * Mathf.PI * 2f;
            float c = Mathf.Cos(a), s = Mathf.Sin(a);
            v.Add(new Vector3(c * r0, y0, s * r0)); uv.Add(new Vector2(i / (float)seg, 0));
            v.Add(new Vector3(c * r1, y1, s * r1)); uv.Add(new Vector2(i / (float)seg, 1));
        }
        for (int i = 0; i < seg; i++)
        {
            int a = i * 2;
            t.Add(a); t.Add(a + 1); t.Add(a + 2);
            t.Add(a + 2); t.Add(a + 1); t.Add(a + 3);
        }
        if (capTop)
        {
            int center = v.Count;
            v.Add(new Vector3(0, y1, 0)); uv.Add(new Vector2(0.5f, 0.5f));
            int ringStart = v.Count;
            for (int i = 0; i <= seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f;
                v.Add(new Vector3(Mathf.Cos(a) * r1, y1, Mathf.Sin(a) * r1)); uv.Add(new Vector2(0.5f, 0.5f));
            }
            for (int i = 0; i < seg; i++) { t.Add(center); t.Add(ringStart + i + 1); t.Add(ringStart + i); }
        }
        var m = new Mesh { name = name };
        m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0);
        m.RecalculateNormals(); m.RecalculateBounds();
        return m;
    }

    static GameObject MeshObj(string name, Transform parent, Mesh mesh, Material mat, Vector3 localPos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    static Mesh TriMesh(string name, Vector3 a, Vector3 b, Vector3 c)
    {
        var m = new Mesh { name = name };
        m.vertices = new[] { a, b, c };
        m.triangles = new[] { 0, 1, 2, 0, 2, 1 };       // dua sisi
        m.RecalculateNormals(); m.RecalculateBounds();
        return m;
    }

    /// Material dua sisi (aman untuk mesh prosedural).
    static Material PMat(string name, Color c, float smooth)
    {
        var m = Mat(name, c, smooth);
        m.SetFloat("_Cull", 0f);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Vector3 Ground(Vector3 p) => new Vector3(p.x, GroundY(p.x, p.z), p.z);

    // =====================================================================
    // Tanah pantai
    // =====================================================================

    /// Tinggi tanah: pantai datar, bukit pasir di belakang dan sisi jauh, lalu landai ke laut.
    /// Garis air (y = -0.2) ada di sekitar z = 26.
    public static float GroundY(float x, float z)
    {
        float micro = (Mathf.PerlinNoise(x * 0.35f + 100f, z * 0.35f + 100f) - 0.5f) * 0.05f;
        float back = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((-z - 28f) / 30f));
        float side = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Mathf.Abs(x) - 105f) / 60f));
        float amp = Mathf.Max(back, side);
        float n = Mathf.PerlinNoise(x * 0.02f + 7f, z * 0.02f + 3f) * 4f + Mathf.PerlinNoise(x * 0.08f, z * 0.08f) * 0.8f;
        float land = micro + amp * n;
        if (z < 14f) return land;
        if (z < 26f) return Mathf.Lerp(land, -0.2f, Mathf.SmoothStep(0f, 1f, (z - 14f) / 12f));
        return Mathf.Max(-0.2f - (z - 26f) * 0.12f, -9.2f);
    }

    static Mesh BuildGroundMesh()
    {
        const string path = "Assets/Materials/GroundGrid.asset";
        int nx = 120;
        var xs = new List<float>();
        for (int ix = 0; ix <= nx; ix++)
        {
            float s = ix / (float)nx * 2f - 1f;
            xs.Add(Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), 1.8f) * 1000f);
        }
        var zs = new List<float>();
        for (float z = -200f; z < 130f; z += 1.5f) zs.Add(z);
        for (int k = 0; k <= 40; k++) zs.Add(130f + 900f * Mathf.Pow(k / 40f, 1.8f));

        var verts = new Vector3[xs.Count * zs.Count];
        var uvs = new Vector2[verts.Length];
        for (int iz = 0; iz < zs.Count; iz++)
            for (int ix = 0; ix < xs.Count; ix++)
            {
                int i = iz * xs.Count + ix;
                verts[i] = new Vector3(xs[ix], GroundY(xs[ix], zs[iz]), zs[iz]);
                uvs[i] = new Vector2(xs[ix] * 0.05f, (zs[iz] - 12f) / 15f);
            }
        var tris = new List<int>();
        for (int iz = 0; iz < zs.Count - 1; iz++)
            for (int ix = 0; ix < xs.Count - 1; ix++)
            {
                int a = iz * xs.Count + ix, b = a + 1, c = a + xs.Count, d = c + 1;
                tris.Add(a); tris.Add(c); tris.Add(b);
                tris.Add(b); tris.Add(c); tris.Add(d);
            }
        var mesh = new Mesh { name = "GroundGrid", vertices = verts, uv = uvs };
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    static float TileNoise(float x, float y, float w, float h, float scale)
    {
        // Perlin yang bisa diulang tanpa sambungan: campur empat sampel yang digeser
        float f(float px, float py) => Mathf.PerlinNoise(px * scale + 31.7f, py * scale + 17.3f);
        return (f(x, y) * (w - x) * (h - y) + f(x - w, y) * x * (h - y) + f(x - w, y - h) * x * y + f(x, y - h) * (w - x) * y) / (w * h);
    }

    static Material GroundMaterial()
    {
        const string path = "Assets/Materials/PasirPantai.mat";
        // Gradasi pasir kering -> basah -> dasar laut (searah z)
        var grad = new Texture2D(4, 256, TextureFormat.RGBA32, false) { name = "PasirGradasi", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        Color dry = new Color(0.80f, 0.71f, 0.55f), damp = new Color(0.66f, 0.58f, 0.45f), wet = new Color(0.48f, 0.41f, 0.32f), bed = new Color(0.44f, 0.38f, 0.30f);
        for (int y = 0; y < 256; y++)
        {
            float v = y / 255f;
            Color c = v < 0.55f ? dry : v < 0.7f ? Color.Lerp(dry, damp, (v - 0.55f) / 0.15f)
                    : v < 0.88f ? Color.Lerp(damp, wet, (v - 0.7f) / 0.18f) : Color.Lerp(wet, bed, (v - 0.88f) / 0.12f);
            for (int x = 0; x < 4; x++) grad.SetPixel(x, y, c);
        }
        grad.Apply();
        // Detail butiran dan riak pasir (abu-abu sekitar 0.5, bisa diulang)
        int n = 256;
        var det = new Texture2D(n, n, TextureFormat.RGBA32, true) { name = "PasirDetail", wrapMode = TextureWrapMode.Repeat };
        var rnd = new System.Random(5);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float big = TileNoise(x, y, n, n, 0.02f);
                float mid = TileNoise(x, y, n, n, 0.09f);
                float grain = (float)rnd.NextDouble();
                float g = 0.5f + (big - 0.5f) * 0.25f + (mid - 0.5f) * 0.18f + (grain - 0.5f) * 0.14f;
                det.SetPixel(x, y, new Color(g, g, g, 1f));
            }
        det.Apply();
        AssetDatabase.DeleteAsset("Assets/Materials/PasirGradasi.asset");
        AssetDatabase.DeleteAsset("Assets/Materials/PasirDetail.asset");
        AssetDatabase.CreateAsset(grad, "Assets/Materials/PasirGradasi.asset");
        AssetDatabase.CreateAsset(det, "Assets/Materials/PasirDetail.asset");

        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.SetTexture("_BaseMap", grad);
        m.SetColor("_BaseColor", Color.white);
        m.SetTexture("_DetailAlbedoMap", det);
        m.SetTextureScale("_DetailAlbedoMap", new Vector2(14f, 9f));
        m.SetFloat("_DetailAlbedoMapScale", 1f);
        m.EnableKeyword("_DETAIL_MULX2");
        m.SetFloat("_Smoothness", 0.04f);
        EditorUtility.SetDirty(m);
        return m;
    }

    // =====================================================================
    // Perahu Madura
    // =====================================================================

    static float HullW(float u, float beam) => Mathf.Max(0.03f, beam * 0.5f * Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow(Mathf.Abs(u), 2.4f)), 0.7f));
    static float HullH(float u, float depth) => depth * (1f + 1.05f * Mathf.Pow(Mathf.Abs(u), 2.6f) * (u > 0f ? 1.3f : 1f));
    static float HullKeel(float u, float depth) => depth * 0.55f * Mathf.Pow(Mathf.Abs(u), 3f);

    /// Lambung dua ujung yang meninggi di haluan dan buritan. Submesh: 0 bawah, 1 tengah, 2 garis, 3 atas, 4 dek.
    static Mesh BuildHull(float length, float beam, float depth)
    {
        const int N = 28, M = 8;
        int ring = 2 * M + 1;
        var verts = new List<Vector3>();
        var sub = new List<int>[5];
        for (int i = 0; i < 5; i++) sub[i] = new List<int>();
        for (int i = 0; i <= N; i++)
        {
            float u = i / (float)N * 2f - 1f;
            float z = u * length * 0.5f;
            float w = HullW(u, beam), h = HullH(u, depth), k = HullKeel(u, depth);
            for (int j = 0; j < ring; j++)
            {
                int s = j < M ? M - j : j - M;
                float sign = j < M ? -1f : 1f;
                float a = s / (float)M * Mathf.PI * 0.5f;
                verts.Add(new Vector3(sign * w * Mathf.Sin(a), k + (h - k) * (1f - Mathf.Cos(a)), z));
            }
        }
        for (int i = 0; i < N; i++)
            for (int j = 0; j < ring - 1; j++)
            {
                int sLow = j < M ? M - j - 1 : j - M;
                int band = sLow < 3 ? 0 : sLow < 5 ? 1 : sLow < 6 ? 2 : 3;
                int a = i * ring + j, b = a + 1, c = a + ring, d = c + 1;
                sub[band].Add(a); sub[band].Add(b); sub[band].Add(c);
                sub[band].Add(b); sub[band].Add(d); sub[band].Add(c);
            }
        int deckStart = verts.Count;
        for (int i = 0; i <= N; i++)
        {
            float u = i / (float)N * 2f - 1f;
            float z = u * length * 0.5f;
            float wd = HullW(u, beam) * 0.9f;
            float yd = Mathf.Max(HullKeel(u, depth) + 0.08f, depth * 0.82f);
            verts.Add(new Vector3(-wd, yd, z));
            verts.Add(new Vector3(wd, yd, z));
        }
        for (int i = 0; i < N; i++)
        {
            int l0 = deckStart + i * 2, r0 = l0 + 1, l1 = l0 + 2, r1 = l0 + 3;
            sub[4].Add(l0); sub[4].Add(l1); sub[4].Add(r0);
            sub[4].Add(r0); sub[4].Add(l1); sub[4].Add(r1);
        }
        var mesh = new Mesh { name = "LambungMadura" };
        mesh.SetVertices(verts);
        mesh.subMeshCount = 5;
        for (int i = 0; i < 5; i++) mesh.SetTriangles(sub[i], i);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    /// Perahu nelayan bercat warna-warni khas Madura. Haluan di +Z.
    static Transform BuildMaduraBoat(Transform parent, string name, Vector3 pos, float yaw, float length,
        Color lower, Color mid, Color stripe, Color upper, bool sail, bool bob = true)
    {
        float beam = length * 0.27f, depth = length * 0.11f;
        float yd = depth * 0.82f;
        var root = new GameObject(name).transform;
        root.SetParent(parent, false);
        root.position = pos;
        root.rotation = Quaternion.Euler(0, yaw, 0);

        var hull = new GameObject("Lambung");
        hull.transform.SetParent(root, false);
        hull.AddComponent<MeshFilter>().sharedMesh = BuildHull(length, beam, depth);
        hull.AddComponent<MeshRenderer>().sharedMaterials = new[]
        {
            PMat(name + "_bawah", lower, 0.25f), PMat(name + "_tengah", mid, 0.3f),
            PMat(name + "_garis", stripe, 0.3f), PMat(name + "_atas", upper, 0.3f),
            PMat("KayuDek", new Color(0.55f, 0.38f, 0.22f), 0.15f)
        };

        // Mata di kedua sisi haluan (hiasan khas perahu nelayan)
        float eu = 0.78f;
        float ex = HullW(eu, beam) * 0.63f, ey = HullKeel(eu, depth) + (HullH(eu, depth) - HullKeel(eu, depth)) * 0.22f;
        float eyeD = depth * 0.5f;
        for (int side = -1; side <= 1; side += 2)
        {
            var white = Prim(PrimitiveType.Cylinder, "Mata", root, new Vector3(side * (ex + 0.03f), ey, eu * length * 0.5f), new Vector3(eyeD, 0.01f, eyeD), Mat("Putih", new Color(0.92f, 0.92f, 0.90f), 0.3f), false, local: true);
            white.transform.localRotation = Quaternion.Euler(0, 0, 90);
            var pupil = Prim(PrimitiveType.Cylinder, "Pupil", root, new Vector3(side * (ex + 0.045f), ey, eu * length * 0.5f), new Vector3(eyeD * 0.5f, 0.01f, eyeD * 0.5f), Mat("Hitam", new Color(0.05f, 0.05f, 0.06f), 0.3f), false, local: true);
            pupil.transform.localRotation = Quaternion.Euler(0, 0, 90);
        }

        // Tanduk haluan dan buritan
        var woodMat = Mat("Kayu", new Color(0.45f, 0.30f, 0.18f), 0.2f);
        Prim(PrimitiveType.Cube, "TandukHaluan", root, new Vector3(0, HullH(1f, depth) + depth * 0.25f, length * 0.5f - 0.1f), new Vector3(0.07f, depth * 0.9f, 0.16f), PMat(name + "_atas", upper, 0.3f), false, local: true).transform.localRotation = Quaternion.Euler(-18, 0, 0);
        Prim(PrimitiveType.Cube, "TandukBuritan", root, new Vector3(0, HullH(-1f, depth) + depth * 0.2f, -length * 0.5f + 0.08f), new Vector3(0.07f, depth * 0.7f, 0.14f), PMat(name + "_atas", upper, 0.3f), false, local: true).transform.localRotation = Quaternion.Euler(14, 0, 0);

        // Kabin buritan
        float cz = -0.42f * length * 0.5f * 2f * 0.5f;
        Prim(PrimitiveType.Cube, "Kabin", root, new Vector3(0, yd + depth * 0.45f, cz), new Vector3(beam * 0.6f, depth * 0.9f, length * 0.16f), PMat(name + "_atas", upper, 0.3f), false, local: true);
        Prim(PrimitiveType.Cube, "AtapKabin", root, new Vector3(0, yd + depth * 0.93f, cz), new Vector3(beam * 0.72f, 0.06f, length * 0.2f), PMat(name + "_garis", stripe, 0.3f), false, local: true);

        // Tiang, layar atau bendera
        float mastH = length * 0.5f;
        float mz = length * 0.1f;
        Prim(PrimitiveType.Cylinder, "Tiang", root, new Vector3(0, yd + mastH * 0.5f, mz), new Vector3(0.07f, mastH * 0.5f, 0.07f), woodMat, false, local: true);
        if (sail)
        {
            var sailMat = PMat("Layar", new Color(0.93f, 0.88f, 0.75f), 0.1f);
            MeshObj("Layar", root, TriMesh("Layar", new Vector3(0, yd + 0.3f, mz - 0.05f), new Vector3(0, yd + mastH * 0.96f, mz), new Vector3(0, yd + 0.3f, mz - length * 0.34f)), sailMat, Vector3.zero);
            var boom = Prim(PrimitiveType.Cylinder, "Gaff", root, new Vector3(0, yd + 0.3f, mz - length * 0.17f), new Vector3(0.04f, length * 0.17f, 0.04f), woodMat, false, local: true);
            boom.transform.localRotation = Quaternion.Euler(90, 0, 0);
        }
        else
        {
            Prim(PrimitiveType.Cube, "BenderaMerah", root, new Vector3(0, yd + mastH - 0.12f, mz - 0.28f), new Vector3(0.03f, 0.22f, 0.52f), Mat("Merah", new Color(0.75f, 0.12f, 0.10f), 0.3f), false, local: true);
            Prim(PrimitiveType.Cube, "BenderaPutih", root, new Vector3(0, yd + mastH - 0.34f, mz - 0.28f), new Vector3(0.03f, 0.22f, 0.52f), Mat("Putih", new Color(0.92f, 0.92f, 0.90f), 0.3f), false, local: true);
        }

        if (bob) root.gameObject.AddComponent<Bobbing>();
        Interact(root.gameObject, "Perahu Nelayan Madura",
            "Perahu kayu bercat warna-warni dengan mata di haluan, khas nelayan pesisir Madura dan Kenjeran.",
            true, ProcSource);
        return root;
    }

    // =====================================================================
    // Mercusuar
    // =====================================================================

    static Transform BuildLighthouse(Transform env, Vector3 pos, Material white, Material red, Material glass, Material wood,
        DayNightCycle dayNight, List<Light> nightLights, List<Renderer> windows)
    {
        var lh = new GameObject("Mercusuar").transform;
        lh.SetParent(env);
        lh.position = pos;
        float Rad(float y) => Mathf.Lerp(1.7f, 1.05f, (y + 6f) / 17.9f);
        float[] ys = { -6f, 3f, 5.5f, 8f, 10.5f, 11.9f };
        for (int i = 0; i < ys.Length - 1; i++)
            MeshObj("Pita_" + i, lh, Frustum("Pita", Rad(ys[i]), Rad(ys[i + 1]), ys[i], ys[i + 1], 24, false), i % 2 == 1 ? red : white, Vector3.zero);
        var col = new GameObject("Badan");
        col.transform.SetParent(lh, false);
        var cap = col.AddComponent<CapsuleCollider>();
        cap.center = new Vector3(0, 3f, 0); cap.height = 18f; cap.radius = 1.3f;

        // Galeri dan pagar
        MeshObj("Galeri", lh, Frustum("Galeri", 2.0f, 2.0f, 11.8f, 12.0f, 24), red, Vector3.zero);
        var rails = new Boxes();
        int posts = 14;
        for (int i = 0; i < posts; i++)
        {
            float a0 = i / (float)posts * Mathf.PI * 2f, a1 = (i + 1) / (float)posts * Mathf.PI * 2f;
            Vector3 p0 = new Vector3(Mathf.Cos(a0) * 1.9f, 0, Mathf.Sin(a0) * 1.9f), p1 = new Vector3(Mathf.Cos(a1) * 1.9f, 0, Mathf.Sin(a1) * 1.9f);
            rails.Add(p0 + new Vector3(0, 12.5f, 0), new Vector3(0.05f, 1f, 0.05f));
            Vector3 mid = (p0 + p1) * 0.5f + new Vector3(0, 13.0f, 0);
            float yaw = -Mathf.Atan2(p1.z - p0.z, p1.x - p0.x) * Mathf.Rad2Deg;
            rails.Add(mid, new Vector3((p1 - p0).magnitude, 0.05f, 0.05f), new Vector3(0, yaw, 0));
        }
        rails.Build("Pagar", lh, white);

        // Ruang lampu (kaca menyala saat malam) + tiang bingkai + atap
        var lantern = MeshObj("RumahLampu", lh, Frustum("Kaca", 0.95f, 0.85f, 12.0f, 13.4f, 16, false), glass, Vector3.zero);
        windows.Add(lantern.GetComponent<Renderer>());
        var frame = new Boxes();
        for (int i = 0; i < 8; i++)
        {
            float a = i / 8f * Mathf.PI * 2f;
            frame.Add(new Vector3(Mathf.Cos(a) * 0.92f, 12.7f, Mathf.Sin(a) * 0.92f), new Vector3(0.05f, 1.4f, 0.05f));
        }
        frame.Build("BingkaiLampu", lh, wood);
        MeshObj("Atap", lh, Frustum("Atap", 1.2f, 0.1f, 13.4f, 14.4f, 16), red, Vector3.zero);
        Prim(PrimitiveType.Sphere, "Puncak", lh, new Vector3(0, 14.5f, 0), Vector3.one * 0.22f, white, false, local: true);

        var pivot = new GameObject("LampPivot").transform;
        pivot.SetParent(lh, false);
        pivot.localPosition = new Vector3(0, 12.7f, 0);
        var rot = pivot.gameObject.AddComponent<Rotator>();
        rot.degreesPerSecond = 40f;
        rot.onlyAtNight = dayNight;
        var spotGO = new GameObject("SpotLight");
        spotGO.transform.SetParent(pivot, false);
        spotGO.transform.localRotation = Quaternion.Euler(8, 0, 0);
        var spot = spotGO.AddComponent<Light>();
        spot.type = LightType.Spot;
        spot.range = 120f; spot.spotAngle = 25f; spot.intensity = 30f;
        spot.color = new Color(1f, 0.95f, 0.8f);
        nightLights.Add(spot);

        Interact(lh.gameObject, "Mercusuar", "Menara lampu di ujung dermaga dengan pita merah-putih. Lampunya berputar menyapu laut saat malam.", false, ProcSource);
        return lh;
    }

    // =====================================================================
    // Dermaga
    // =====================================================================

    static Transform BuildDock(Transform env, Material wood, Material woodDark, Material glass, List<Light> nightLights, List<Renderer> windows)
    {
        var dock = new GameObject("Dermaga").transform;
        dock.SetParent(env);

        // Papan lantai (satu mesh gabungan) dan balok penyangga
        var boards = new Boxes();
        for (float z = 22.6f; z < 55f; z += 0.32f)
            boards.Add(new Vector3(0, 0.24f, z), new Vector3(3.0f, 0.12f, 0.28f));
        boards.Build("PapanLantai", dock, wood);
        var beams = new Boxes();
        beams.Add(new Vector3(-1.1f, 0.08f, 38.8f), new Vector3(0.2f, 0.16f, 32.4f));
        beams.Add(new Vector3(1.1f, 0.08f, 38.8f), new Vector3(0.2f, 0.16f, 32.4f));
        for (float z = 24f; z <= 55f; z += 4f) beams.Add(new Vector3(0, 0.05f, z), new Vector3(3.0f, 0.12f, 0.18f));
        beams.Build("Balok", dock, woodDark);

        // Lantai yang bisa diinjak + tanjakan masuk
        var floorCol = new GameObject("LantaiCollider");
        floorCol.transform.SetParent(dock, false);
        var bc = floorCol.AddComponent<BoxCollider>();
        bc.center = new Vector3(0, 0.15f, 38.8f); bc.size = new Vector3(3f, 0.3f, 32.4f);
        var ramp = Prim(PrimitiveType.Cube, "Tanjakan", dock, new Vector3(0, 0.14f, 19.5f), new Vector3(3f, 0.12f, 6.02f), wood, true, local: true);
        ramp.transform.localRotation = Quaternion.Euler(-3.05f, 0, 0);

        // Tiang pancang yang menembus air sampai dasar, dan tiang pagar
        var piles = new Boxes();
        var rails = new Boxes();
        for (float z = 26f; z <= 55f; z += 4f)
            for (int s = -1; s <= 1; s += 2)
            {
                Prim(PrimitiveType.Cylinder, "Tiang", dock, new Vector3(s * 1.4f, -4.55f, z), new Vector3(0.28f, 5.1f, 0.28f), woodDark, false, local: true);
                rails.Add(new Vector3(s * 1.45f, 0.85f, z), new Vector3(0.1f, 1.1f, 0.1f));
            }
        // Pagar: sisi kiri penuh, sisi kanan dengan celah untuk memancing
        rails.Add(new Vector3(-1.45f, 1.35f, 38.8f), new Vector3(0.08f, 0.08f, 32.4f));
        rails.Add(new Vector3(-1.45f, 0.95f, 38.8f), new Vector3(0.05f, 0.05f, 32.4f));
        rails.Add(new Vector3(1.45f, 1.35f, 33.3f), new Vector3(0.08f, 0.08f, 21.4f));
        rails.Add(new Vector3(1.45f, 0.95f, 33.3f), new Vector3(0.05f, 0.05f, 21.4f));
        rails.Add(new Vector3(1.45f, 1.35f, 54.0f), new Vector3(0.08f, 0.08f, 2.0f));
        rails.Build("Pagar", dock, woodDark);

        // Tiang tambat
        var bollards = new Boxes();
        for (float z = 30f; z <= 50f; z += 10f)
            for (int s = -1; s <= 1; s += 2)
                bollards.Add(new Vector3(s * 1.25f, 0.5f, z), new Vector3(0.18f, 0.4f, 0.18f));
        bollards.Build("TiangTambat", dock, woodDark);

        // Lampu dermaga
        float[] lampZ = { 30f, 42f, 53f };
        for (int i = 0; i < lampZ.Length; i++)
        {
            Prim(PrimitiveType.Cylinder, "TiangLampu", dock, new Vector3(-1.45f, 1.7f, lampZ[i]), new Vector3(0.07f, 1.7f, 0.07f), woodDark, false, local: true);
            var bulb = Prim(PrimitiveType.Sphere, "Lampu", dock, new Vector3(-1.45f, 3.5f, lampZ[i]), Vector3.one * 0.3f, glass, false, local: true);
            windows.Add(bulb.GetComponent<Renderer>());
            var l = new GameObject("CahayaLampu");
            l.transform.SetParent(dock, false);
            l.transform.localPosition = new Vector3(-1.4f, 3.4f, lampZ[i]);
            var light = l.AddComponent<Light>();
            light.type = LightType.Point; light.color = new Color(1f, 0.78f, 0.45f); light.range = 9f; light.intensity = 2.5f;
            nightLights.Add(light);
        }

        Interact(dock.gameObject, "Dermaga Kayu", "Tempat perahu nelayan Kenjeran bersandar dan menurunkan hasil tangkapan. Tiangnya tertancap sampai dasar laut.", false, ProcSource);
        // The ramp and deck already provide physical colliders and interaction raycast targets.
        // A whole-dock bounds collider would block the walkable entrance.
        return dock;
    }

    // =====================================================================
    // Rumah panggung
    // =====================================================================

    static Transform BuildStiltHouse(Transform env, string name, Vector3 pos, float yaw, int variant,
        Material wood, Material woodDark, Material glass, List<Light> nightLights, List<Renderer> windows)
    {
        Color[] wallC = { new Color(0.30f, 0.62f, 0.62f), new Color(0.92f, 0.78f, 0.38f), new Color(0.55f, 0.72f, 0.88f) };
        Color[] roofC = { new Color(0.62f, 0.26f, 0.18f), new Color(0.45f, 0.30f, 0.25f), new Color(0.35f, 0.40f, 0.45f) };
        var wallMat = PMat("DindingRumah_" + variant, wallC[variant % 3], 0.1f);
        var roofMat = PMat("AtapRumah_" + variant, roofC[variant % 3], 0.2f);
        var white = Mat("Putih", new Color(0.92f, 0.92f, 0.90f), 0.3f);

        float W = 5.4f, D = 4.2f, floorY = 1.5f, wallH = 2.5f;
        var h = new GameObject(name).transform;
        h.SetParent(env);
        h.position = pos;
        h.rotation = Quaternion.Euler(0, yaw, 0);

        // Tiang pancang
        for (int sx = -1; sx <= 1; sx++)
            for (int sz = -1; sz <= 1; sz += 2)
                Prim(PrimitiveType.Cylinder, "Tiang", h, new Vector3(sx * (W / 2f - 0.3f), 0.45f, sz * (D / 2f - 0.3f)), new Vector3(0.26f, 1.05f, 0.26f), woodDark, false, local: true);

        var frame = new Boxes();
        frame.Add(new Vector3(0, floorY - 0.14f, 0), new Vector3(W + 0.3f, 0.16f, 0.18f));
        for (int sx = -1; sx <= 1; sx++) frame.Add(new Vector3(sx * (W / 2f - 0.3f), floorY - 0.14f, 0), new Vector3(0.18f, 0.16f, D));
        frame.Build("Balok", h, woodDark);

        var floor = new Boxes();
        floor.Add(new Vector3(0, floorY, 0), new Vector3(W + 0.4f, 0.12f, D + 0.4f));
        floor.Add(new Vector3(0, floorY, D / 2f + 0.8f), new Vector3(W * 0.6f, 0.1f, 1.4f));          // teras
        floor.Build("Lantai", h, wood);

        // Dinding dan lis papan
        float wy = floorY + 0.06f + wallH / 2f;
        var walls = new Boxes();
        walls.Add(new Vector3(0, wy, -D / 2f), new Vector3(W, wallH, 0.12f));
        walls.Add(new Vector3(0, wy, D / 2f), new Vector3(W, wallH, 0.12f));
        walls.Add(new Vector3(-W / 2f, wy, 0), new Vector3(0.12f, wallH, D));
        walls.Add(new Vector3(W / 2f, wy, 0), new Vector3(0.12f, wallH, D));
        walls.Build("Dinding", h, wallMat);
        var bat = new Boxes();
        for (int i = 0; i < 7; i++)
        {
            float y = floorY + 0.3f + i * 0.35f;
            bat.Add(new Vector3(0, y, D / 2f + 0.07f), new Vector3(W + 0.04f, 0.03f, 0.02f));
            bat.Add(new Vector3(0, y, -D / 2f - 0.07f), new Vector3(W + 0.04f, 0.03f, 0.02f));
            bat.Add(new Vector3(W / 2f + 0.07f, y, 0), new Vector3(0.02f, 0.03f, D + 0.04f));
            bat.Add(new Vector3(-W / 2f - 0.07f, y, 0), new Vector3(0.02f, 0.03f, D + 0.04f));
        }
        bat.Build("LisPapan", h, woodDark);

        // Atap pelana + dinding segitiga + bubungan
        float baseY = floorY + 0.06f + wallH;
        float half = D / 2f + 0.5f;
        float ang = 28f;
        float rise = half * Mathf.Tan(ang * Mathf.Deg2Rad);
        float slope = half / Mathf.Cos(ang * Mathf.Deg2Rad);
        var roof = new Boxes();
        roof.Add(new Vector3(0, baseY + rise / 2f + 0.05f, -half / 2f), new Vector3(W + 0.9f, 0.1f, slope), new Vector3(-ang, 0, 0));
        roof.Add(new Vector3(0, baseY + rise / 2f + 0.05f, half / 2f), new Vector3(W + 0.9f, 0.1f, slope), new Vector3(ang, 0, 0));
        roof.Add(new Vector3(0, baseY + rise + 0.1f, 0), new Vector3(W + 1.0f, 0.12f, 0.22f));
        roof.Build("Atap", h, roofMat);
        float gz = D / 2f;
        for (int sx = -1; sx <= 1; sx += 2)
            MeshObj("Gevel", h, TriMesh("Gevel", new Vector3(sx * W / 2f, baseY, -gz), new Vector3(sx * W / 2f, baseY, gz), new Vector3(sx * W / 2f, baseY + rise * 0.82f, 0)), wallMat, Vector3.zero);

        // Pintu dan jendela
        var trim = new Boxes();
        var door = new Boxes();
        float fz = D / 2f + 0.07f;
        door.Add(new Vector3(0, floorY + 0.06f + 0.95f, fz), new Vector3(0.95f, 1.9f, 0.05f));
        trim.Add(new Vector3(-0.55f, floorY + 1.0f, fz + 0.01f), new Vector3(0.08f, 2.0f, 0.06f));
        trim.Add(new Vector3(0.55f, floorY + 1.0f, fz + 0.01f), new Vector3(0.08f, 2.0f, 0.06f));
        trim.Add(new Vector3(0, floorY + 2.04f, fz + 0.01f), new Vector3(1.2f, 0.08f, 0.06f));
        for (int sx = -1; sx <= 1; sx += 2)
        {
            Vector3 c = new Vector3(sx * 1.8f, floorY + 1.55f, fz);
            var q = Prim(PrimitiveType.Quad, "Jendela", h, c + new Vector3(0, 0, 0.005f), new Vector3(0.9f, 0.8f, 1f), glass, false, local: true);
            q.transform.localRotation = Quaternion.Euler(0, 180, 0);
            windows.Add(q.GetComponent<Renderer>());
            trim.Add(c + new Vector3(0, 0.44f, 0.02f), new Vector3(1.05f, 0.07f, 0.05f));
            trim.Add(c + new Vector3(0, -0.44f, 0.02f), new Vector3(1.05f, 0.07f, 0.05f));
            trim.Add(c + new Vector3(-0.5f, 0, 0.02f), new Vector3(0.07f, 0.9f, 0.05f));
            trim.Add(c + new Vector3(0.5f, 0, 0.02f), new Vector3(0.07f, 0.9f, 0.05f));
            trim.Add(c + new Vector3(0, 0, 0.02f), new Vector3(0.04f, 0.8f, 0.04f));
        }
        door.Build("Pintu", h, Mat("Hitam", new Color(0.05f, 0.05f, 0.06f), 0.3f));
        trim.Build("BingkaiJendela", h, white);

        // Teras: pagar, tangga, lampu gantung
        var porch = new Boxes();
        float pz = D / 2f + 1.45f;
        for (int sx = -1; sx <= 1; sx += 2)
            porch.Add(new Vector3(sx * W * 0.3f, floorY + 0.6f, pz), new Vector3(0.08f, 1.1f, 0.08f));
        porch.Add(new Vector3(0, floorY + 1.1f, pz), new Vector3(W * 0.6f, 0.06f, 0.06f));
        for (int i = 0; i < 4; i++)
            porch.Add(new Vector3(0, floorY - 0.2f - i * 0.375f, pz + 0.35f + i * 0.3f), new Vector3(1.2f, 0.1f, 0.3f));
        porch.Build("Teras", h, wood);
        var lampPole = Prim(PrimitiveType.Cylinder, "TiangLampuRumah", h, new Vector3(0, floorY + 1.6f, D / 2f + 0.9f), new Vector3(0.04f, 1.1f, 0.04f), woodDark, false, local: true);
        var lamp = Prim(PrimitiveType.Sphere, "LenteraRumah", h, new Vector3(0, floorY + 2.55f, D / 2f + 0.9f), Vector3.one * 0.25f, glass, false, local: true);
        windows.Add(lamp.GetComponent<Renderer>());
        var lg = new GameObject("LampuRumah");
        lg.transform.SetParent(h, false);
        lg.transform.localPosition = new Vector3(0, floorY + 2.4f, D / 2f + 1.1f);
        var light = lg.AddComponent<Light>();
        light.type = LightType.Point; light.color = new Color(1f, 0.75f, 0.45f); light.range = 10f; light.intensity = 3f;
        nightLights.Add(light);

        // Jemuran ikan asin di samping dan tong air
        var rack = new Boxes();
        float rx = W / 2f + 1.7f;
        rack.Add(new Vector3(rx, 0.7f, -0.9f), new Vector3(0.07f, 1.4f, 0.07f));
        rack.Add(new Vector3(rx, 0.7f, 0.9f), new Vector3(0.07f, 1.4f, 0.07f));
        rack.Add(new Vector3(rx, 1.35f, 0), new Vector3(0.05f, 0.05f, 2.0f));
        rack.Build("Jemuran", h, woodDark);
        var fish = new Boxes();
        for (int i = 0; i < 8; i++)
            fish.Add(new Vector3(rx, 1.15f, -0.8f + i * 0.23f), new Vector3(0.04f, 0.38f, 0.1f), new Vector3(0, 0, (i % 2) * 6f));
        fish.Build("IkanAsin", h, Mat("IkanAsin", new Color(0.72f, 0.74f, 0.78f), 0.4f));
        Prim(PrimitiveType.Cylinder, "TongAir", h, new Vector3(W / 2f - 0.6f, 0.45f, D / 2f + 0.9f), new Vector3(0.7f, 0.45f, 0.7f), PMat("TongBiru", new Color(0.15f, 0.35f, 0.75f), 0.3f), false, local: true);

        Interact(h.gameObject, "Rumah Nelayan", "Rumah panggung warga pesisir Kenjeran, dibangun di atas tiang agar aman dari pasang. Di sampingnya ada jemuran ikan asin, dan lampunya menyala otomatis saat malam.", true, ProcSource);
        return h;
    }

    // =====================================================================
    // Orang, camar, kepiting
    // =====================================================================

    static Fisherman BuildPerson(Transform parent, string name, Vector3 pos, float yaw, Color shirt, Color pants, Fisherman.Mode mode)
    {
        var skin = Mat("Kulit", new Color(0.72f, 0.52f, 0.38f), 0.2f);
        var shirtMat = Mat("Baju_" + name, shirt, 0.15f);
        var pantsMat = Mat("Celana_" + name, pants, 0.15f);
        var hatMat = PMat("Caping", new Color(0.85f, 0.75f, 0.45f), 0.1f);

        var root = new GameObject(name).transform;
        root.SetParent(parent, false);
        root.position = pos;
        root.rotation = Quaternion.Euler(0, yaw, 0);
        var body = new GameObject("Badan").transform;
        body.SetParent(root, false);
        body.localPosition = new Vector3(0, 0.9f, 0);       // titik pinggul

        Transform Limb(string n, Vector3 pivotPos, Vector3 size, Material m)
        {
            var p = new GameObject(n).transform;
            p.SetParent(body, false);
            p.localPosition = pivotPos;
            Prim(PrimitiveType.Cube, "Bentuk", p, new Vector3(0, -size.y / 2f, 0), size, m, false, local: true);
            return p;
        }
        var legL = Limb("KakiKiri", new Vector3(-0.1f, 0, 0), new Vector3(0.14f, 0.9f, 0.14f), pantsMat);
        var legR = Limb("KakiKanan", new Vector3(0.1f, 0, 0), new Vector3(0.14f, 0.9f, 0.14f), pantsMat);
        Prim(PrimitiveType.Cube, "Torso", body, new Vector3(0, 0.32f, 0), new Vector3(0.42f, 0.62f, 0.24f), shirtMat, false, local: true);
        var armL = Limb("LenganKiri", new Vector3(-0.28f, 0.58f, 0), new Vector3(0.1f, 0.55f, 0.1f), shirtMat);
        var armR = Limb("LenganKanan", new Vector3(0.28f, 0.58f, 0), new Vector3(0.1f, 0.55f, 0.1f), shirtMat);
        Prim(PrimitiveType.Sphere, "Kepala", body, new Vector3(0, 0.82f, 0), Vector3.one * 0.25f, skin, false, local: true);
        MeshObj("Caping", body, Frustum("Caping", 0.34f, 0.03f, 0f, 0.16f, 14), hatMat, new Vector3(0, 0.88f, 0));

        var f = root.gameObject.AddComponent<Fisherman>();
        f.mode = mode;
        f.body = body; f.armL = armL; f.armR = armR; f.legL = legL; f.legR = legR;
        return f;
    }

    static void AddRod(Fisherman f, Transform root, Vector3 bobberWorld, Material lineMat)
    {
        var woodMat = Mat("Kayu", new Color(0.45f, 0.30f, 0.18f), 0.2f);
        var pivot = new GameObject("Joran").transform;
        pivot.SetParent(f.body, false);
        pivot.localPosition = new Vector3(0.1f, 0.2f, 0.45f);
        pivot.localRotation = Quaternion.Euler(55f, 0, 0);
        Prim(PrimitiveType.Cylinder, "Batang", pivot, new Vector3(0, 1.2f, 0), new Vector3(0.025f, 1.2f, 0.025f), woodMat, false, local: true);
        var tip = new GameObject("UjungJoran").transform;
        tip.SetParent(pivot, false);
        tip.localPosition = new Vector3(0, 2.4f, 0);
        var bob = Prim(PrimitiveType.Sphere, "Pelampung", root.parent, bobberWorld, Vector3.one * 0.12f, Mat("Merah", new Color(0.75f, 0.12f, 0.10f), 0.3f), false);
        var lr = new GameObject("Senar").AddComponent<LineRenderer>();
        lr.transform.SetParent(root.parent, false);
        lr.useWorldSpace = true; lr.positionCount = 3; lr.widthMultiplier = 0.012f;
        lr.sharedMaterial = lineMat; lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        f.rodTip = tip; f.bobber = bob.transform; f.line = lr;
    }

    static GameObject BuildGull(Transform parent, string name, Material bodyMat, Material wingMat, Material beakMat, Vector3 center, float radius, float height, float speed, float phase)
    {
        var g = new GameObject(name).transform;
        g.SetParent(parent, false);
        g.position = center + new Vector3(radius, height, 0);
        Prim(PrimitiveType.Sphere, "Badan", g, Vector3.zero, new Vector3(0.14f, 0.12f, 0.42f), bodyMat, false, local: true);
        Prim(PrimitiveType.Sphere, "Kepala", g, new Vector3(0, 0.04f, 0.24f), Vector3.one * 0.1f, bodyMat, false, local: true);
        Prim(PrimitiveType.Cube, "Paruh", g, new Vector3(0, 0.03f, 0.31f), new Vector3(0.025f, 0.025f, 0.08f), beakMat, false, local: true);
        Prim(PrimitiveType.Cube, "Ekor", g, new Vector3(0, 0, -0.26f), new Vector3(0.1f, 0.01f, 0.14f), bodyMat, false, local: true);
        var wl = new GameObject("SayapKiri").transform; wl.SetParent(g, false); wl.localPosition = new Vector3(-0.05f, 0.02f, 0.04f);
        var wr = new GameObject("SayapKanan").transform; wr.SetParent(g, false); wr.localPosition = new Vector3(0.05f, 0.02f, 0.04f);
        Prim(PrimitiveType.Cube, "Sayap", wl, new Vector3(-0.3f, 0, 0), new Vector3(0.6f, 0.015f, 0.2f), bodyMat, false, local: true);
        Prim(PrimitiveType.Cube, "UjungSayap", wl, new Vector3(-0.66f, 0, -0.02f), new Vector3(0.14f, 0.012f, 0.14f), wingMat, false, local: true);
        Prim(PrimitiveType.Cube, "Sayap", wr, new Vector3(0.3f, 0, 0), new Vector3(0.6f, 0.015f, 0.2f), bodyMat, false, local: true);
        Prim(PrimitiveType.Cube, "UjungSayap", wr, new Vector3(0.66f, 0, -0.02f), new Vector3(0.14f, 0.012f, 0.14f), wingMat, false, local: true);
        var gull = g.gameObject.AddComponent<Gull>();
        gull.center = center; gull.radiusX = radius; gull.radiusZ = radius * 0.65f; gull.height = height;
        gull.speed = speed; gull.phase = phase; gull.wingL = wl; gull.wingR = wr;
        return g.gameObject;
    }

    static GameObject BuildCrab(Transform parent, string name, Vector3 pos, Material shell)
    {
        var c = new GameObject(name).transform;
        c.SetParent(parent, false);
        c.position = pos;
        c.rotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
        Prim(PrimitiveType.Sphere, "Cangkang", c, new Vector3(0, 0.05f, 0), new Vector3(0.2f, 0.09f, 0.15f), shell, false, local: true);
        for (int s = -1; s <= 1; s += 2)
        {
            Prim(PrimitiveType.Sphere, "Capit", c, new Vector3(s * 0.14f, 0.06f, 0.1f), new Vector3(0.07f, 0.05f, 0.09f), shell, false, local: true);
            Prim(PrimitiveType.Sphere, "Mata", c, new Vector3(s * 0.04f, 0.1f, 0.07f), Vector3.one * 0.03f, Mat("Hitam", new Color(0.05f, 0.05f, 0.06f), 0.3f), false, local: true);
            for (int i = 0; i < 3; i++)
                Prim(PrimitiveType.Cube, "Kaki", c, new Vector3(s * 0.13f, 0.03f, -0.04f + i * 0.04f), new Vector3(0.1f, 0.012f, 0.012f), shell, false, local: true).transform.localRotation = Quaternion.Euler(0, 0, s * -15f);
        }
        c.gameObject.AddComponent<Crab>();
        return c.gameObject;
    }
}
