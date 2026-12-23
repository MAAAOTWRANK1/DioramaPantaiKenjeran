using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Loads original procedural mesh data (Unity local metres) from Resources.
/// Each decorative group is batched by material. Only deliberate solid parts
/// receive box colliders, rather than a single bounding box for a complex.
/// </summary>
public sealed class LandmarkBuilder : MonoBehaviour
{
    [Serializable] sealed class ModelData { public GroupData[] groups; }
    [Serializable] sealed class GroupData
    {
        public string name, title, description;
        public MeshData[] meshes;
        public ColliderData[] colliders;
        public LabelData[] labels;
        public LightData[] lights;
    }
    [Serializable] sealed class MeshData
    {
        public string material;
        public float[] color, vertices;
        public int[] triangles;
    }
    [Serializable] sealed class ColliderData { public float[] position, size; public float yaw; }
    [Serializable] sealed class LabelData { public string text; public float[] position; public float width, height; }
    [Serializable] sealed class LightData { public float[] position; }

    readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
    readonly List<Mesh> meshes = new List<Mesh>();
    readonly List<Light> lamps = new List<Light>();
    DayNightCycle cycle;
    bool lastNight;

    public static void Install()
    {
        var environment = GameObject.Find("Environment");
        if (environment == null || environment.transform.Find("LandmarkTambahan") != null) return;
        var root = new GameObject("LandmarkTambahan");
        root.transform.SetParent(environment.transform, false);
        var builder = root.AddComponent<LandmarkBuilder>();
        builder.Build("SentraIkanBulak", new Vector3(-50f, .02f, -2f), 0f);
        builder.Build("SanggarAgung", new Vector3(72f, .02f, -2f), 0f);
        builder.cycle = FindFirstObjectByType<DayNightCycle>();
        builder.ApplyLights(builder.cycle != null && builder.cycle.IsNight);
    }

    static Vector3 V(float[] v) => new Vector3(v[0], v[1], v[2]);

    void Build(string modelName, Vector3 position, float yaw)
    {
        var asset = Resources.Load<TextAsset>("Landmarks/" + modelName);
        if (asset == null) { Debug.LogError("Landmark data missing: " + modelName); return; }
        var model = JsonUtility.FromJson<ModelData>(asset.text);
        if (model == null || model.groups == null) { Debug.LogError("Invalid landmark data: " + modelName); return; }

        var building = new GameObject(modelName).transform;
        building.SetParent(transform, false);
        building.position = position;
        building.rotation = Quaternion.Euler(0f, yaw, 0f);

        foreach (var data in model.groups)
        {
            var group = new GameObject(data.name).transform;
            group.SetParent(building, false);
            if (!string.IsNullOrEmpty(data.title))
            {
                var info = group.gameObject.AddComponent<Interactable>();
                info.displayName = data.title;
                info.description = data.description;
                info.assetSource = "Model prosedural original (interpretasi low-poly)";
                info.canTransform = false;
            }
            foreach (var md in data.meshes)
            {
                var verts = new Vector3[md.vertices.Length / 3];
                for (int i = 0; i < verts.Length; ++i)
                    verts[i] = new Vector3(md.vertices[i * 3], md.vertices[i * 3 + 1], md.vertices[i * 3 + 2]);
                var mesh = new Mesh { name = data.name + "_" + md.material };
                if (verts.Length > 65535) mesh.indexFormat = IndexFormat.UInt32;
                mesh.vertices = verts;
                mesh.triangles = md.triangles;
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                meshes.Add(mesh);
                var obj = new GameObject(md.material);
                obj.transform.SetParent(group, false);
                obj.AddComponent<MeshFilter>().sharedMesh = mesh;
                obj.AddComponent<MeshRenderer>().sharedMaterial = GetMaterial(md);
            }
            // Only actual structural features are solid. Never encapsulate an entire building.
            foreach (var cd in data.colliders)
            {
                var obj = new GameObject("Solid");
                obj.transform.SetParent(group, false);
                obj.transform.localPosition = V(cd.position);
                obj.transform.localRotation = Quaternion.Euler(0f, cd.yaw, 0f);
                obj.AddComponent<BoxCollider>().size = V(cd.size);
            }
            foreach (var ld in data.labels) MakeLabel(group, ld);
            foreach (var ld in data.lights)
            {
                var obj = new GameObject("LampuMalam");
                obj.transform.SetParent(group, false);
                obj.transform.localPosition = V(ld.position);
                var light = obj.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(1f, .77f, .48f);
                light.range = 7f;
                light.intensity = 2f;
                light.shadows = LightShadows.None;
                lamps.Add(light);
                light.enabled = false;
            }
        }
    }

    Material GetMaterial(MeshData data)
    {
        if (materials.TryGetValue(data.material, out var mat)) return mat;
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        mat = new Material(shader) { name = "Landmark_" + data.material };
        mat.color = new Color(data.color[0], data.color[1], data.color[2], 1f);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", data.material == "glass" ? .68f : .16f);
        if (data.material == "lantern")
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", Color.black);
        }
        materials.Add(data.material, mat);
        return mat;
    }

    static void MakeLabel(Transform parent, LabelData data)
    {
        var obj = new GameObject("Tulisan", typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = V(data.position);
        // TextMeshPro faces its local -Z; signs here face the +Z entrance.
        obj.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        var txt = obj.AddComponent<TextMeshPro>();
        var font = TMP_Settings.defaultFontAsset;
        if (font == null) font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        if (font != null) txt.font = font;
        txt.text = data.text;
        txt.color = Color.white;
        txt.fontStyle = FontStyles.Bold;
        txt.alignment = TextAlignmentOptions.Center;
        txt.textWrappingMode = TextWrappingModes.NoWrap;
        txt.enableAutoSizing = true;
        txt.fontSizeMin = data.height * 3f;
        txt.fontSizeMax = data.height * 12f;
        txt.fontSize = data.height * 10f;
        txt.rectTransform.sizeDelta = new Vector2(data.width, data.height * 1.5f);
    }

    void Update()
    {
        if (cycle != null && cycle.IsNight != lastNight) ApplyLights(cycle.IsNight);
    }

    void ApplyLights(bool night)
    {
        lastNight = night;
        foreach (var lamp in lamps) if (lamp != null) lamp.enabled = night;
        if (materials.TryGetValue("lantern", out var mat))
            mat.SetColor("_EmissionColor", night ? new Color(1f, .55f, .18f) * 1.4f : Color.black);
    }

    void OnDestroy()
    {
        foreach (var mesh in meshes) if (mesh != null) Destroy(mesh);
        foreach (var mat in materials.Values) if (mat != null) Destroy(mat);
    }
}
