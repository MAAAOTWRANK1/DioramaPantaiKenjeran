using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using TMPro;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Membangun scene "Kenjeran" lengkap dengan satu klik:
/// menu Tools > Diorama Kenjeran > Setup Scene.
/// Semua objek dibuat dari primitive Unity sebagai placeholder.
/// Nanti ganti dengan aset Kenney/Quaternius tanpa mengubah script lain:
/// cukup taruh model di bawah objek yang sama.
/// </summary>
public static partial class DioramaSceneSetup
{
    const string ScenePath = "Assets/Scenes/Kenjeran.unity";
    const string Placeholder = "Placeholder dari primitive Unity (akan diganti aset)";

    [MenuItem("Tools/Diorama Kenjeran/Setup Scene")]
    public static void Setup()
    {
        if (Resources.Load<TMP_Settings>("TMP Settings") == null)
        {
            EditorUtility.DisplayDialog("TextMeshPro belum siap",
                "Impor dulu: Window > TextMeshPro > Import TMP Essential Resources, lalu jalankan menu ini lagi.", "OK");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        EnsureFolder("Assets/Scenes");
        EnsureFolder("Assets/Materials");
        EnsureFolder("Assets/Prefabs");
        EnsureTag("Water");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        // ---------- Material ----------
        Material sand = Mat("Pasir", new Color(0.80f, 0.71f, 0.55f), 0.1f);
        Material sea = Mat("Laut", new Color(0.10f, 0.42f, 0.58f), 0.95f);
        Material wood = Mat("Kayu", new Color(0.45f, 0.30f, 0.18f), 0.2f);
        Material wall = Mat("Dinding", new Color(0.86f, 0.80f, 0.68f), 0.1f);
        Material roof = Mat("Atap", new Color(0.55f, 0.20f, 0.15f), 0.2f);
        Material white = Mat("Putih", new Color(0.92f, 0.92f, 0.90f), 0.3f);
        Material red = Mat("Merah", new Color(0.75f, 0.12f, 0.10f), 0.3f);
        Material blue = Mat("Biru", new Color(0.15f, 0.35f, 0.75f), 0.3f);
        Material leaf = Mat("Daun", new Color(0.20f, 0.45f, 0.18f), 0.1f);
        Material stone = Mat("Batu", new Color(0.40f, 0.40f, 0.42f), 0.2f);
        Material window = Mat("Jendela", new Color(0.20f, 0.20f, 0.22f), 0.6f);
        window.EnableKeyword("_EMISSION");
        Material fireMat = ParticleMat("Api", new Color(1f, 0.55f, 0.15f, 1f), additive: true);
        Material splashMat = ParticleMat("Percikan", new Color(0.8f, 0.9f, 1f, 0.8f), additive: false);

        // ---------- Sistem: matahari + GameManager ----------
        Light sun = null;
        foreach (var root in scene.GetRootGameObjects())
            if (sun == null) sun = root.GetComponentInChildren<Light>();
        sun.name = "Sun";
        sun.shadows = LightShadows.Soft;

        var gm = new GameObject("GameManager");
        var dayNight = gm.AddComponent<DayNightCycle>();
        dayNight.sun = sun;
        dayNight.sunColor = SunGradient();
        dayNight.sunIntensity = new AnimationCurve(
            new Keyframe(0f, 0f), new Keyframe(0.23f, 0f), new Keyframe(0.3f, 0.8f), new Keyframe(0.5f, 1.2f));
        dayNight.hour = 9f;    // mulai pagi; tahan T untuk mempercepat ke senja dan malam
        var nightLights = new System.Collections.Generic.List<Light>();
        var windows = new System.Collections.Generic.List<Renderer>();

        // ---------- Lingkungan ----------
        var env = new GameObject("Environment").transform;

        // Tanah pantai berkontur: bukit pasir di belakang, pasir basah di tepi, lalu landai ke dasar laut
        var groundGO = new GameObject("Pasir");
        groundGO.transform.SetParent(env);
        var groundMesh = BuildGroundMesh();
        groundGO.AddComponent<MeshFilter>().sharedMesh = groundMesh;
        groundGO.AddComponent<MeshRenderer>().sharedMaterial = GroundMaterial();
        groundGO.AddComponent<MeshCollider>().sharedMesh = groundMesh;

        // Laut: grid padat di dekat pantai + shader air (ombak, buih, kedalaman, pantulan langit)
        var seaGO = new GameObject("Laut");
        seaGO.transform.SetParent(env);
        seaGO.transform.position = new Vector3(0, -0.2f, 530);
        seaGO.transform.localScale = new Vector3(200, 1, 100);
        seaGO.AddComponent<MeshFilter>().sharedMesh = BuildWaterMesh();
        var seaRenderer = seaGO.AddComponent<MeshRenderer>();
        seaRenderer.sharedMaterial = WaterMaterial();
        seaRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        seaRenderer.receiveShadows = false;
        seaGO.tag = "Water";
        var trigger = seaGO.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.center = new Vector3(0, -0.5f, 0);
        trigger.size = new Vector3(10, 1, 10);

        // Dermaga kayu dengan papan, pagar, tiang sampai dasar laut, dan lampu
        var woodDark = Mat("KayuGelap", new Color(0.30f, 0.20f, 0.12f), 0.15f);
        var dockWood = Mat("KayuDermaga", new Color(0.58f, 0.42f, 0.26f), 0.15f);
        var glassEmissive = window;
        BuildDock(env, dockWood, woodDark, glassEmissive, nightLights, windows);

        // Batas tak terlihat: garis pantai (dengan celah untuk dermaga) dan pagar dermaga
        var walls = new GameObject("BatasTakTerlihat").transform;
        walls.SetParent(env);
        Wall(walls, new Vector3(-51f, 1.25f, 27.8f), new Vector3(98.4f, 2.5f, 0.5f));
        Wall(walls, new Vector3(51f, 1.25f, 27.8f), new Vector3(98.4f, 2.5f, 0.5f));
        Wall(walls, new Vector3(-1.6f, 1.25f, 41.65f), new Vector3(0.2f, 2.5f, 27.7f));
        Wall(walls, new Vector3(1.6f, 1.25f, 41.65f), new Vector3(0.2f, 2.5f, 27.7f));
        Wall(walls, new Vector3(-100f, 1.25f, 0f), new Vector3(0.5f, 2.5f, 61f));
        Wall(walls, new Vector3(100f, 1.25f, 0f), new Vector3(0.5f, 2.5f, 61f));
        Wall(walls, new Vector3(0f, 1.25f, -30f), new Vector3(200f, 2.5f, 0.5f));

        // Rumah nelayan: tiga rumah panggung dengan warna berbeda
        float[] houseX = { -30f, -18f, -6f };
        float[] houseYaw = { 4f, -5f, 2f };
        for (int i = 0; i < houseX.Length; i++)
            BuildStiltHouse(env, $"RumahNelayan_{i + 1}", Ground(new Vector3(houseX[i], 0, -10)), houseYaw[i], i, dockWood, woodDark, window, nightLights, windows);

        // Perahu Madura bercat warna-warni, ditambatkan dekat dermaga
        BuildMaduraBoat(env, "Perahu_1", new Vector3(6.5f, 0.3f, 43f), 14f, 8f,
            new Color(0.10f, 0.20f, 0.45f), new Color(1f, 0.82f, 0.20f), new Color(0.85f, 0.15f, 0.15f), new Color(0.95f, 0.95f, 0.92f), false);
        BuildMaduraBoat(env, "Perahu_2", new Vector3(-6.5f, 0.3f, 50f), -18f, 6.4f,
            new Color(0.08f, 0.30f, 0.25f), new Color(0.25f, 0.85f, 0.40f), new Color(1f, 0.85f, 0.25f), new Color(0.95f, 0.95f, 0.92f), false);
        BuildMaduraBoat(env, "Perahu_3", new Vector3(-5.5f, 0.3f, 35f), 72f, 4.8f,
            new Color(0.35f, 0.08f, 0.10f), new Color(0.95f, 0.35f, 0.30f), new Color(0.95f, 0.95f, 0.92f), new Color(0.15f, 0.35f, 0.75f), false);
        // Perahu ditarik ke pasir di sebelah kanan
        var beached = BuildMaduraBoat(env, "Perahu_Darat", Ground(new Vector3(29f, 0, 4f)) + new Vector3(0, 0.15f, 0), 70f, 7f,
            new Color(0.12f, 0.12f, 0.35f), new Color(0.95f, 0.55f, 0.15f), new Color(0.15f, 0.55f, 0.85f), new Color(0.95f, 0.95f, 0.92f), false, false);
        // Perahu layar berlayar pelan di antara pantai dan Suramadu
        var voyage = new GameObject("PerahuLayar").transform;
        voyage.SetParent(env);
        var vg = voyage.gameObject.AddComponent<Voyage>();
        vg.pointA = new Vector3(70f, 0.3f, 110f);
        vg.pointB = new Vector3(105f, 0.3f, 330f);
        BuildMaduraBoat(voyage, "PerahuLayar_Badan", Vector3.zero, 0f, 7.5f,
            new Color(0.10f, 0.25f, 0.40f), new Color(1f, 0.72f, 0.15f), new Color(0.90f, 0.20f, 0.20f), new Color(0.95f, 0.95f, 0.92f), true).localPosition = Vector3.zero;

        // Pelampung di laut
        Vector3[] buoys = { new Vector3(12, -0.1f, 55), new Vector3(-14, -0.1f, 62), new Vector3(16, -0.1f, 70) };
        for (int i = 0; i < buoys.Length; i++)
        {
            var bu = new GameObject($"Pelampung_{i + 1}").transform;
            bu.SetParent(env);
            bu.position = buoys[i];
            if (Model(i == 1 ? "Watercraft/buoy-flag" : "Watercraft/buoy", bu, Vector3.zero, 1.6f, true) != null)
                bu.gameObject.AddComponent<Bobbing>().rollAngle = 8f;
        }

        // Mercusuar di ujung dermaga (menara meruncing, pita merah-putih, pagar galeri)
        BuildLighthouse(env, new Vector3(0, 0, 57.5f), white, red, window, woodDark, dayNight, nightLights, windows);

        // Pohon kelapa
        Vector3[] palms = { new Vector3(-40, 0, 15), new Vector3(20, 0, 10), new Vector3(35, 0, -5), new Vector3(-25, 0, 20) };
        for (int i = 0; i < palms.Length; i++)
            MakePalm(env, $"PohonKelapa_{i + 1}", Ground(palms[i]), i, wood, leaf, i == 1);

        // Hiasan pantai: batu dan semak
        Vector3[] rocks = { new Vector3(-8, 0, 26), new Vector3(10, 0, 27), new Vector3(25, 0, 24), new Vector3(-35, 0, 25), new Vector3(40, 0, 20) };
        for (int i = 0; i < rocks.Length; i++)
            Model(i % 2 == 0 ? "Survival/rock-sand-a" : "Survival/rock-sand-b", env, Ground(rocks[i]) + new Vector3(0, -0.05f, 0), 1.2f + i * 0.2f, false, i * 70f);
        Vector3[] bushes = { new Vector3(-33, 0, -4), new Vector3(-21, 0, -4), new Vector3(-9, 0, -4), new Vector3(-27, 0, -16), new Vector3(30, 0, 5) };
        for (int i = 0; i < bushes.Length; i++)
            Model(i % 2 == 0 ? "Nature/plant_bush" : "Nature/plant_bushSmall", env, Ground(bushes[i]), 1.5f, true, i * 50f);

        // Papan penunjuk
        var sign = new GameObject("PapanPenunjuk").transform;
        sign.SetParent(env);
        sign.position = Ground(new Vector3(-3f, 0, 22f));
        if (Model("Survival/signpost", sign, Vector3.zero, 2f, true, 200f) != null)
            Interact(sign.gameObject, "Pantai Kenjeran", "Selamat datang di Pantai Kenjeran, Kecamatan Bulak, Surabaya. Dari sini Jembatan Suramadu terlihat di kejauhan.", false, "Kenney Survival Kit (CC0)");

        // Peti ikan
        var crates = new GameObject("PetiIkan").transform;
        crates.SetParent(env);
        crates.position = Ground(new Vector3(3f, 0, 21f));
        bool crateModels = Model("Survival/box-large", crates, Vector3.zero, 1f, true) != null;
        if (crateModels)
        {
            Model("Survival/box", crates, new Vector3(1.1f, 0, 0.2f), 0.7f, true, 20f);
            Model("Survival/box-open", crates, new Vector3(0.2f, 0, 1.2f), 0.7f, true, -15f);
            Model("Survival/barrel", crates, new Vector3(-1f, 0, 0.3f), 1f, true);
            Model("Survival/bucket", crates, new Vector3(-0.6f, 0, 1.1f), 0.45f, true);
            Model("Survival/fish-large", crates, new Vector3(0f, 1.02f, 0f), 0.8f, false, 30f);
            Model("Survival/fish", crates, new Vector3(0.25f, 0.75f, 1.2f), 0.45f, false, -40f);
        }
        else
        {
            Prim(PrimitiveType.Cube, "Peti1", crates, new Vector3(0, 0.4f, 0), Vector3.one * 0.8f, wood, true, local: true);
            Prim(PrimitiveType.Cube, "Peti2", crates, new Vector3(0.9f, 0.4f, 0.2f), Vector3.one * 0.8f, wood, true, local: true);
            Prim(PrimitiveType.Cube, "Peti3", crates, new Vector3(0.4f, 1.2f, 0.1f), Vector3.one * 0.8f, wood, true, local: true);
        }
        Interact(crates.gameObject, "Peti Ikan", "Hasil tangkapan nelayan siap dibawa ke Sentra Ikan Bulak.", true,
            crateModels ? "Kenney Survival Kit (CC0)" : Placeholder);

        // Api unggun + partikel
        var fire = new GameObject("ApiUnggun").transform;
        fire.SetParent(env);
        fire.position = new Vector3(-12, 0, 8);
        bool fireModel = Model("Survival/campfire-pit", fire, Vector3.zero, 1.6f, false) != null;
        if (fireModel)
            Model("Survival/campfire-fishing-stand", fire, new Vector3(0.2f, 0, 0), 1.4f, true);
        else
        {
            var log1 = Prim(PrimitiveType.Cylinder, "Kayu1", fire, new Vector3(0, 0.15f, 0), new Vector3(0.25f, 0.6f, 0.25f), wood, true, local: true);
            log1.transform.localRotation = Quaternion.Euler(90, 30, 0);
            var log2 = Prim(PrimitiveType.Cylinder, "Kayu2", fire, new Vector3(0, 0.15f, 0), new Vector3(0.25f, 0.6f, 0.25f), wood, false, local: true);
            log2.transform.localRotation = Quaternion.Euler(90, -30, 0);
        }
        var flames = FireParticles(fireMat);
        flames.transform.SetParent(fire, false);
        flames.transform.localPosition = new Vector3(0, 0.2f, 0);
        var fireLightGO = new GameObject("CahayaApi");
        fireLightGO.transform.SetParent(fire, false);
        fireLightGO.transform.localPosition = new Vector3(0, 1f, 0);
        var fireLight = fireLightGO.AddComponent<Light>();
        fireLight.type = LightType.Point;
        fireLight.color = new Color(1f, 0.5f, 0.2f);
        fireLight.range = 8f;
        fireLight.intensity = 2f;
        Interact(fire.gameObject, "Api Unggun", "Nelayan membakar ikan dan menghangatkan diri sebelum melaut malam hari. Efek api memakai Particle System.", false,
            fireModel ? "Kenney Survival Kit (CC0)" : Placeholder);

        // Jembatan Suramadu (prosedural)
        var sura = new GameObject("Suramadu");
        sura.transform.position = new Vector3(-35, 0, 220);              // pangkal di pantai sebelah kiri, ujung jauh di laut
        sura.transform.rotation = Quaternion.Euler(0, -68f, 0);        // memanjang dari kiri pantai ke arah laut, sedikit miring ke kanan
        var builder = sura.AddComponent<SuramaduBuilder>();
        builder.scale = 0.25f;
        builder.cableWidth = 0.25f;
        builder.lightIntensity = 5f;
        builder.dayNight = dayNight;

        // ---------- Kehidupan: nelayan, camar, kepiting ----------
        var life = new GameObject("Kehidupan").transform;
        life.SetParent(env);
        var lineMat = Mat("Putih", new Color(0.92f, 0.92f, 0.90f), 0.3f);
        var angler = BuildPerson(life, "Nelayan_Memancing", new Vector3(1.0f, 0.3f, 49f), 90f, new Color(0.85f, 0.25f, 0.20f), new Color(0.20f, 0.25f, 0.40f), Fisherman.Mode.Memancing);
        AddRod(angler, angler.transform, new Vector3(5.2f, -0.15f, 49f), lineMat);
        Interact(angler.gameObject, "Nelayan Memancing", "Nelayan duduk di tepi dermaga menunggu ikan menyambar. Perhatikan pelampung merahnya yang sesekali tenggelam.", false, ProcSource);
        var walker = BuildPerson(life, "Nelayan_Berjalan", new Vector3(-24f, 0, 18f), 90f, new Color(0.20f, 0.55f, 0.45f), new Color(0.55f, 0.45f, 0.30f), Fisherman.Mode.BerjalanBolakBalik);
        walker.pointA = Ground(new Vector3(-24f, 0, 18f)); walker.pointB = Ground(new Vector3(24f, 0, 17f));
        Interact(walker.gameObject, "Nelayan", "Nelayan menyusuri pantai memeriksa perahu dan jaringnya.", false, ProcSource);
        var mender = BuildPerson(life, "Nelayan_Jaring", Ground(new Vector3(-14f, 0, 0f)), 200f, new Color(0.95f, 0.80f, 0.25f), new Color(0.25f, 0.25f, 0.30f), Fisherman.Mode.MemperbaikiJaring);
        Prim(PrimitiveType.Cube, "Jaring", life, Ground(new Vector3(-14.2f, 0, -0.9f)) + new Vector3(0, 0.04f, 0), new Vector3(1.8f, 0.05f, 1.3f), PMat("Jaring", new Color(0.20f, 0.45f, 0.50f), 0.1f), false);
        Interact(mender.gameObject, "Nelayan Memperbaiki Jaring", "Menambal jaring adalah pekerjaan sehari-hari nelayan sebelum berangkat melaut.", false, ProcSource);

        var gullBody = PMat("CamarPutih", new Color(0.95f, 0.95f, 0.95f), 0.2f);
        var gullTip = PMat("CamarUjung", new Color(0.18f, 0.18f, 0.20f), 0.2f);
        var beak = PMat("CamarParuh", new Color(1f, 0.65f, 0.15f), 0.2f);
        for (int i = 0; i < 7; i++)
            BuildGull(life, $"Camar_{i + 1}", gullBody, gullTip, beak, new Vector3(Random.Range(-20f, 20f), 0, Random.Range(25f, 70f)),
                Random.Range(18f, 40f), Random.Range(14f, 30f), Random.Range(0.18f, 0.32f) * (i % 2 == 0 ? 1f : -1f), Random.Range(0f, 6.28f));
        var crabShell = PMat("Kepiting", new Color(0.85f, 0.25f, 0.18f), 0.3f);
        for (int i = 0; i < 9; i++)
            BuildCrab(life, $"Kepiting_{i + 1}", Ground(new Vector3(Random.Range(-45f, 45f), 0, Random.Range(2f, 20f))), crabShell);

        dayNight.nightLights = nightLights.ToArray();
        dayNight.emissiveWindows = windows.ToArray();

        // ---------- Atmosfer: langit, cuaca, audio ----------
        var skyMat = SkyMaterial();
        var rainPS = MakeRain(ParticleMat("Hujan", new Color(0.75f, 0.85f, 1f, 0.35f), false));
        var weather = gm.AddComponent<WeatherController>();
        weather.dayNight = dayNight;
        weather.rain = rainPS;
        var skyCtl = gm.AddComponent<SkyController>();
        skyCtl.sun = sun;
        skyCtl.weather = weather;
        skyCtl.skyMaterial = skyMat;
        gm.AddComponent<TourGuide>();       // tur berpemandu + toast pengaturan
        gm.AddComponent<MiniMap>();         // peta mini (Tab)
        gm.AddComponent<GameMenu>();        // layar judul, jeda, pengaturan
        var audio = gm.AddComponent<AmbientAudio>();
        audio.dayNight = dayNight;
        audio.weather = weather;
        EnableDepthTexture();

        // ---------- Player + kamera ----------
        var player = new GameObject("Player");
        player.transform.position = new Vector3(0, 0.1f, 20);
        var cc = player.AddComponent<CharacterController>();
        cc.height = 1.8f;
        cc.center = new Vector3(0, 0.9f, 0);
        cc.radius = 0.4f;
        cc.stepOffset = 0.4f;
        var pc = player.AddComponent<PlayerController>();

        Camera cam = Camera.main;
        cam.transform.SetParent(player.transform, false);
        cam.transform.localPosition = new Vector3(0, 1.6f, 0);
        cam.transform.localRotation = Quaternion.identity;
        cam.farClipPlane = 3000f;
        pc.cameraPivot = cam.transform;
        cam.clearFlags = CameraClearFlags.Skybox;
        weather.player = player.transform;
        audio.player = player.transform;
        cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        cam.GetUniversalAdditionalCameraData().requiresDepthTexture = true;   // untuk kedalaman dan buih air

        // Bloom agar lampu malam berpendar
        var profilePath = "Assets/Settings/KenjeranVolume.asset";
        AssetDatabase.DeleteAsset(profilePath);   // dibuat ulang agar pengaturan bloom terbaru dipakai
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
        if (profile == null)
        {
            EnsureFolder("Assets/Settings");
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(0.6f);
            bloom.threshold.Override(1.1f);
            bloom.clamp.Override(3f);       // batasi kecerlangan agar tidak berkedip/silau
            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);
            AssetDatabase.CreateAsset(profile, profilePath);
            // Simpan Bloom dan Tonemapping di dalam file profile; tanpa ini referensinya jadi kosong
            foreach (var component in profile.components)
                AssetDatabase.AddObjectToAsset(component, profile);
        }
        var volGO = new GameObject("GlobalVolume");
        var vol = volGO.AddComponent<Volume>();
        vol.isGlobal = true;
        vol.sharedProfile = profile;
        var interaction = cam.gameObject.AddComponent<InteractionController>();
        var thrower = cam.gameObject.AddComponent<StoneThrower>();

        // Prefab percikan + batu
        var splashGO = SplashParticles(splashMat);
        var splashPrefab = PrefabUtility.SaveAsPrefabAsset(splashGO, "Assets/Prefabs/Percikan.prefab");
        Object.DestroyImmediate(splashGO);

        var stoneGO = Prim(PrimitiveType.Sphere, "Batu", null, Vector3.zero, Vector3.one * 0.2f, stone, true);
        stoneGO.AddComponent<Rigidbody>().mass = 0.5f;
        var splash = stoneGO.AddComponent<Splash>();
        splash.splashPrefab = splashPrefab.GetComponent<ParticleSystem>();
        var stonePrefab = PrefabUtility.SaveAsPrefabAsset(stoneGO, "Assets/Prefabs/Batu.prefab");
        Object.DestroyImmediate(stoneGO);
        thrower.stonePrefab = stonePrefab.GetComponent<Rigidbody>();

        // ---------- UI ----------
        var ui = BuildUI(dayNight, pc);
        ui.weather = weather;
        interaction.ui = ui;
        thrower.ui = ui;
        player.tag = "Player";

        // ---------- Misi: kumpulkan 5 ikan ----------
        var mission = gm.AddComponent<FishMission>();
        mission.ui = ui;
        mission.counterText = Text("MissionText", ui.transform, "Misi: kumpulkan ikan 0/5", 30, TextAlignmentOptions.TopRight,
            new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-30, -25), new Vector2(700, 60));
        mission.counterText.color = new Color(1f, 0.9f, 0.4f);
        Vector3[] fishSpots = { new Vector3(0, 1.1f, 36), new Vector3(0, 1.1f, 52), new Vector3(-20, 1f, 12),
                                new Vector3(18, 1f, 16), new Vector3(-12, 1f, -3) };
        mission.target = fishSpots.Length;
        for (int i = 0; i < fishSpots.Length; i++)
        {
            var f = new GameObject($"IkanMisi_{i + 1}");
            f.transform.position = fishSpots[i];
            var col = f.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 0.9f;
            if (Model("Survival/fish-large", f.transform, Vector3.zero, 0.9f, false) == null)
                Prim(PrimitiveType.Sphere, "Ikan", f.transform, Vector3.zero, new Vector3(0.3f, 0.3f, 0.8f), blue, false, local: true);
            var glowGO = new GameObject("Kilau");
            glowGO.transform.SetParent(f.transform, false);
            var glow = glowGO.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.85f, 0.3f);
            glow.range = 3f;
            glow.intensity = 2f;
            var pick = f.AddComponent<FishPickup>();
            pick.mission = mission;
            pick.pickupEffect = splashPrefab.GetComponent<ParticleSystem>();
        }

        // ---------- Simpan ----------
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("Scene Kenjeran selesai dibuat: " + ScenePath);
    }

    // =====================================================================
    // Objek
    // =====================================================================

    static void MakeBoat(Transform parent, string name, Vector3 pos, string model, float length, Material hull, Material trim, Material wood, Color paint)
    {
        var b = new GameObject(name).transform;
        b.SetParent(parent);
        b.position = pos;
        var boat = Model(model, b, Vector3.zero, length, false, 0f);
        if (boat != null)
        {
            Tint(boat, paint, name);
            // Tiang dengan bendera merah putih
            Bounds bb = RenderBounds(boat);
            float top = bb.max.y - pos.y;
            Vector3 mast = new Vector3(0, top, -length * 0.3f);
            Prim(PrimitiveType.Cylinder, "TiangBendera", b, mast + new Vector3(0, 0.9f, 0), new Vector3(0.06f, 0.9f, 0.06f), wood, false, local: true);
            Prim(PrimitiveType.Cube, "BenderaMerah", b, mast + new Vector3(0, 1.6f, 0.35f), new Vector3(0.03f, 0.25f, 0.6f), Mat("Merah", new Color(0.75f, 0.12f, 0.10f), 0.3f), false, local: true);
            Prim(PrimitiveType.Cube, "BenderaPutih", b, mast + new Vector3(0, 1.35f, 0.35f), new Vector3(0.03f, 0.25f, 0.6f), Mat("Putih", new Color(0.92f, 0.92f, 0.90f), 0.3f), false, local: true);
            b.gameObject.AddComponent<Bobbing>();
            Interact(b.gameObject, "Perahu Nelayan", "Perahu yang dipakai nelayan Kenjeran melaut di Selat Madura.", true, "Kenney Watercraft Kit (CC0)");
            return;
        }
        Prim(PrimitiveType.Cube, "Lambung", b, new Vector3(0, 0.2f, 0), new Vector3(2f, 0.8f, 6f), hull, true, local: true);
        Prim(PrimitiveType.Cube, "Lis", b, new Vector3(0, 0.65f, 0), new Vector3(2.1f, 0.15f, 6.1f), trim, false, local: true);
        Prim(PrimitiveType.Cube, "Kabin", b, new Vector3(0, 1.1f, -1.2f), new Vector3(1.4f, 1f, 1.6f), trim, false, local: true);
        Prim(PrimitiveType.Cylinder, "Tiang", b, new Vector3(0, 2f, 1f), new Vector3(0.12f, 1.5f, 0.12f), wood, false, local: true);
        b.gameObject.AddComponent<Bobbing>();
        Interact(b.gameObject, "Perahu Nelayan", "Perahu kayu yang dipakai nelayan Kenjeran melaut di Selat Madura.", true);
    }

    static void MakePalm(Transform parent, string name, Vector3 pos, int variant, Material wood, Material leaf, bool interactable)
    {
        var p = new GameObject(name).transform;
        p.SetParent(parent);
        p.position = pos;
        string[] models = { "Nature/tree_palmTall", "Nature/tree_palmBend", "Nature/tree_palmDetailedTall", "Nature/tree_palm" };
        if (Model(models[variant % models.Length], p, Vector3.zero, 8f + variant * 0.7f, true, variant * 80f) != null)
        {
            if (interactable)
                Interact(p.gameObject, "Pohon Kelapa", "Pohon khas pesisir yang memberi teduh di pinggir pantai.", true, "Kenney Nature Kit (CC0)");
            else AddBounds(p.gameObject);
            return;
        }
        var trunk = Prim(PrimitiveType.Cylinder, "Batang", p, new Vector3(0, 3.5f, 0), new Vector3(0.4f, 3.5f, 0.4f), wood, true, local: true);
        trunk.transform.localRotation = Quaternion.Euler(0, 0, 4);
        for (int i = 0; i < 6; i++)
        {
            var l = Prim(PrimitiveType.Cube, "Daun", p, new Vector3(0, 7f, 0), new Vector3(0.6f, 0.08f, 3.5f), leaf, false, local: true);
            l.transform.localRotation = Quaternion.Euler(25, i * 60f, 0);
            l.transform.localPosition += l.transform.localRotation * new Vector3(0, 0, 1.6f);
        }
        if (interactable)
            Interact(p.gameObject, "Pohon Kelapa", "Pohon khas pesisir yang memberi teduh di pinggir pantai.", true);
    }

    static GameObject FireParticles(Material mat)
    {
        var go = new GameObject("PartikelApi");
        go.transform.rotation = Quaternion.Euler(-90, 0, 0);
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.1f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1f, 2f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.3f, 0.6f);
        main.startColor = new Color(1f, 0.6f, 0.2f);
        main.loop = true;
        var em = ps.emission;
        em.rateOverTime = 25f;
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Cone;
        sh.angle = 10f;
        sh.radius = 0.25f;
        var col = ps.colorOverLifetime;
        col.enabled = true;
        col.color = new ParticleSystem.MinMaxGradient(Fade(new Color(1f, 0.8f, 0.3f), new Color(0.8f, 0.2f, 0.05f)));
        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 0.2f));
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
        return go;
    }

    static GameObject SplashParticles(Material mat)
    {
        var go = new GameObject("Percikan");
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = false;
        main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.2f);
        main.gravityModifier = 1f;
        main.startColor = new Color(0.85f, 0.93f, 1f, 0.9f);
        var em = ps.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, 40) });
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Cone;
        sh.angle = 25f;
        sh.radius = 0.1f;
        var col = ps.colorOverLifetime;
        col.enabled = true;
        col.color = new ParticleSystem.MinMaxGradient(Fade(Color.white, Color.white));
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
        return go;
    }

    // =====================================================================
    // UI
    // =====================================================================

    static UIManager BuildUI(DayNightCycle dayNight, PlayerController player)
    {
        var canvasGO = new GameObject("Canvas", typeof(RectTransform));
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGO.AddComponent<GraphicRaycaster>();

        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<InputSystemUIInputModule>();

        var t = canvasGO.transform;

        // HUD
        var clock = Text("ClockText", t, "16:00  Siang   [H] Bantuan", 30, TextAlignmentOptions.TopLeft,
            new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -25), new Vector2(1200, 60));
        var prompt = Text("PromptText", t, "", 26, TextAlignmentOptions.Bottom,
            new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 80), new Vector2(1200, 60));
        var cross = Panel("Crosshair", t, new Color(1, 1, 1, 0.8f),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(8, 8));
        cross.GetComponent<Image>().raycastTarget = false;

        // Panel info (kanan)
        var info = Panel("InfoPanel", t, new Color(0, 0, 0, 0.7f),
            new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-30, 0), new Vector2(520, 320));
        var infoTitle = Text("InfoTitle", info.transform, "Judul", 34, TextAlignmentOptions.TopLeft,
            new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -20), new Vector2(-40, 50));
        infoTitle.fontStyle = FontStyles.Bold;
        var infoBody = Text("InfoBody", info.transform, "Deskripsi", 24, TextAlignmentOptions.TopLeft,
            new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -30), new Vector2(-40, -100));

        // Panel bantuan (tengah)
        var help = Panel("HelpPanel", t, new Color(0.02f, 0.06f, 0.12f, 0.9f),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900, 700));
        var helpTitle = Text("HelpTitle", help.transform, "Diorama Pantai Kenjeran", 44, TextAlignmentOptions.Top,
            new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(-60, 60));
        helpTitle.fontStyle = FontStyles.Bold;
        Text("HelpBody", help.transform,
            "W A S D / panah + mouse : berjalan dan melihat\n" +
            "Shift / Space : berlari / melompat      [ ] : sensitivitas mouse\n" +
            "G : tur berpemandu (N lanjut, B kembali)      Tab : peta mini\n" +
            "Klik kiri pada objek : info objek\n" +
            "Q / E : putar objek      Scroll : ubah ukuran      R : reset ukuran\n" +
            "Klik kanan : lempar batu ke laut\n" +
            "T (tahan) : percepat waktu, lihat Suramadu menyala saat malam\n" +
            "C : ganti cuaca (cerah, berawan, hujan)      M : musik on/off\n" +
            "H : bantuan      Esc / Start : jeda dan pengaturan      Gamepad: stik, A lompat\n\n" +
            "Misi: kumpulkan 5 ikan yang tercecer untuk nelayan!",
            25, TextAlignmentOptions.TopLeft,
            new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(-100, -260));

        var btn = Panel("TombolTutup", help.transform, new Color(0.15f, 0.45f, 0.85f, 1f),
            new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(260, 70));
        var button = btn.AddComponent<Button>();
        Text("Label", btn.transform, "Mulai Jelajah", 30, TextAlignmentOptions.Center,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

        var ui = canvasGO.AddComponent<UIManager>();
        ui.dayNight = dayNight;
        ui.player = player;
        ui.clockText = clock;
        ui.promptText = prompt;
        ui.infoPanel = info;
        ui.infoTitle = infoTitle;
        ui.infoBody = infoBody;
        ui.helpPanel = help;
        ui.showHelpOnStart = false;         // layar judul (GameMenu) yang tampil pertama
        UnityEventTools.AddPersistentListener(button.onClick, new UnityAction(ui.CloseHelp));
        return ui;
    }

    static TextMeshProUGUI Text(string name, Transform parent, string content, float size, TextAlignmentOptions align,
        Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 sizeDelta)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = pivot;
        rt.anchoredPosition = pos; rt.sizeDelta = sizeDelta;
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = content;
        tmp.fontSize = size;
        tmp.alignment = align;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
        return tmp;
    }

    static GameObject Panel(string name, Transform parent, Color color,
        Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 sizeDelta)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = pivot;
        rt.anchoredPosition = pos; rt.sizeDelta = sizeDelta;
        go.AddComponent<Image>().color = color;
        return go;
    }

    // =====================================================================
    // Helper
    // =====================================================================

    static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale,
        Material mat, bool keepCollider, bool local = false)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        if (parent != null) go.transform.SetParent(parent, false);
        if (local || parent == null) go.transform.localPosition = pos; else go.transform.position = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    // ---------- Model Kenney ----------
    const string KenneyRoot = "Assets/Models/Kenney/";

    /// Memasang model FBX Kenney, diskalakan ke ukuran target (tinggi atau panjang terbesar).
    /// Mengembalikan null kalau file tidak ada, supaya placeholder dipakai sebagai cadangan.
    static GameObject Model(string path, Transform parent, Vector3 localPos, float size, bool byHeight, float yRot = 0f)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(KenneyRoot + path + ".fbx");
        if (prefab == null) return null;
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.Euler(0, yRot, 0);
        var rs = go.GetComponentsInChildren<Renderer>();
        if (rs.Length > 0)
        {
            Bounds b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            float cur = byHeight ? b.size.y : Mathf.Max(b.size.x, b.size.z);
            if (cur > 0.0001f) go.transform.localScale *= size / cur;
        }
        FixMaterials(go);
        return go;
    }

    /// Material FBX yang bukan URP (tampil pink) diganti material URP Lit dengan tekstur dan warna yang sama.
    static void FixMaterials(GameObject go)
    {
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            var mats = r.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < mats.Length; i++)
            {
                var m = mats[i];
                if (m == null || (m.shader != null && m.shader.name.StartsWith("Universal Render Pipeline"))) continue;
                string safe = string.Join("_", m.name.Split(System.IO.Path.GetInvalidFileNameChars()));
                string path = $"Assets/Materials/Kenney_{safe}.mat";
                var nm = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (nm == null)
                {
                    nm = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    if (m.HasProperty("_MainTex") && m.mainTexture != null) nm.SetTexture("_BaseMap", m.mainTexture);
                    if (m.HasProperty("_Color")) nm.color = m.color;
                    nm.SetFloat("_Smoothness", 0.2f);
                    AssetDatabase.CreateAsset(nm, path);
                }
                mats[i] = nm;
                changed = true;
            }
            if (changed) r.sharedMaterials = mats;
        }
    }

    static Bounds RenderBounds(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>();
        Bounds b = rs.Length > 0 ? rs[0].bounds : new Bounds(go.transform.position, Vector3.zero);
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    /// Cat ulang model: salinan material dengan warna dikalikan (tekstur tetap terlihat).
    static void Tint(GameObject go, Color paint, string key)
    {
        int n = 0;
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null) continue;
                string path = $"Assets/Materials/Cat_{key}_{n++}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null)
                {
                    m = new Material(mats[i]);
                    AssetDatabase.CreateAsset(m, path);
                }
                else m.CopyPropertiesFromMaterial(mats[i]);
                m.color = paint;
                EditorUtility.SetDirty(m);
                mats[i] = m;
            }
            r.sharedMaterials = mats;
        }
    }

    static void Wall(Transform parent, Vector3 pos, Vector3 size)
    {
        var w = new GameObject("Batas");
        w.transform.SetParent(parent, false);
        w.transform.position = pos;
        w.AddComponent<BoxCollider>().size = size;
    }

    static void Interact(GameObject go, string title, string desc, bool canTransform, string source = Placeholder)
    {
        var it = go.AddComponent<Interactable>();
        it.displayName = title;
        it.description = desc;
        it.assetSource = source;
        it.canTransform = canTransform;
        if (go.GetComponentInChildren<Collider>() == null) AddBounds(go);
    }

    // BoxCollider pembungkus seluruh anak, agar objek mudah diklik
    static void AddBounds(GameObject go)
    {
        var renderers = go.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return;
        Bounds b = renderers[0].bounds;
        foreach (var r in renderers) b.Encapsulate(r.bounds);
        var box = go.AddComponent<BoxCollider>();
        box.center = go.transform.InverseTransformPoint(b.center);
        Vector3 s = go.transform.lossyScale;
        box.size = new Vector3(b.size.x / s.x, b.size.y / s.y, b.size.z / s.z);
        box.isTrigger = false;
    }

    static Material Mat(string name, Color color, float smooth)
    {
        string path = $"Assets/Materials/{name}.mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null)
        {
            existing.color = color;
            existing.SetFloat("_Smoothness", smooth);
            EditorUtility.SetDirty(existing);
            return existing;
        }
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = color };
        m.SetFloat("_Smoothness", smooth);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static Material ParticleMat(string name, Color color, bool additive)
    {
        string path = $"Assets/Materials/{name}.mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) return existing;
        var m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Surface", 1f);                       // transparan
        m.SetFloat("_Blend", additive ? 2f : 0f);         // 2 = additive, 0 = alpha
        m.SetOverrideTag("RenderType", "Transparent");
        m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        m.SetInt("_DstBlend", additive ? (int)BlendMode.One : (int)BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite", 0);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)RenderQueue.Transparent;
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static Gradient SunGradient()
    {
        var night = new Color(0.10f, 0.15f, 0.35f);
        var dusk = new Color(1f, 0.50f, 0.25f);
        var g = new Gradient();
        g.SetKeys(
            new[] {
                new GradientColorKey(night, 0f), new GradientColorKey(dusk, 0.26f),
                new GradientColorKey(new Color(1f, 0.96f, 0.9f), 0.5f),
                new GradientColorKey(dusk, 0.74f), new GradientColorKey(night, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        return g;
    }

    static Gradient Fade(Color from, Color to)
    {
        var g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(from, 0f), new GradientColorKey(to, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        return g;
    }

    // =====================================================================
    // Air, langit, hujan
    // =====================================================================

    /// Grid 161x161 yang rapat dekat pantai dan renggang di kejauhan, dalam koordinat lokal Plane (-5..5).
    static Mesh BuildWaterMesh()
    {
        const string path = "Assets/Materials/WaterGrid.asset";
        int nx = 160, nz = 160;
        var verts = new Vector3[(nx + 1) * (nz + 1)];
        for (int iz = 0; iz <= nz; iz++)
        {
            float u = iz / (float)nz;
            float wz = 20f + 1010f * Mathf.Pow(u, 2.2f);       // z dunia: 20..1030
            float lz = (wz - 530f) / 100f;
            for (int ix = 0; ix <= nx; ix++)
            {
                float sx = ix / (float)nx * 2f - 1f;
                float wx = Mathf.Sign(sx) * Mathf.Pow(Mathf.Abs(sx), 2f) * 1000f;   // x dunia: -1000..1000
                verts[iz * (nx + 1) + ix] = new Vector3(wx / 200f, 0f, lz);
            }
        }
        var tris = new int[nx * nz * 6];
        int t = 0;
        for (int iz = 0; iz < nz; iz++)
            for (int ix = 0; ix < nx; ix++)
            {
                int a = iz * (nx + 1) + ix, b = a + 1, c = a + (nx + 1), d = c + 1;
                tris[t++] = a; tris[t++] = c; tris[t++] = b;
                tris[t++] = b; tris[t++] = c; tris[t++] = d;
            }
        var mesh = new Mesh { name = "WaterGrid", vertices = verts, triangles = tris };
        mesh.RecalculateNormals();
        mesh.bounds = new Bounds(new Vector3(0, 0, 0), new Vector3(10, 4, 10));
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    /// Dasar laut: landai dari z=30 (y=0) sampai z=105 (y=-9), lalu datar.
    static Mesh BuildSeabedMesh()
    {
        const string path = "Assets/Materials/SeabedGrid.asset";
        int nx = 20, nz = 120;
        var verts = new Vector3[(nx + 1) * (nz + 1)];
        for (int iz = 0; iz <= nz; iz++)
        {
            float u = iz / (float)nz;
            float wz = 30f + 1000f * u * u;
            float y = -Mathf.Min((wz - 30f) * 0.12f, 9f);
            for (int ix = 0; ix <= nx; ix++)
                verts[iz * (nx + 1) + ix] = new Vector3((ix / (float)nx * 2f - 1f) * 1000f, y, wz);
        }
        var tris = new int[nx * nz * 6];
        int t = 0;
        for (int iz = 0; iz < nz; iz++)
            for (int ix = 0; ix < nx; ix++)
            {
                int a = iz * (nx + 1) + ix, b = a + 1, c = a + (nx + 1), d = c + 1;
                tris[t++] = a; tris[t++] = c; tris[t++] = b;
                tris[t++] = b; tris[t++] = c; tris[t++] = d;
            }
        var mesh = new Mesh { name = "SeabedGrid", vertices = verts, triangles = tris };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    static Material WaterMaterial()
    {
        const string path = "Assets/Materials/LautAir.mat";
        var shader = Shader.Find("Kenjeran/Water");
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(shader);
            AssetDatabase.CreateAsset(m, path);
        }
        m.shader = shader;
        m.renderQueue = (int)RenderQueue.Transparent;
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material SkyMaterial()
    {
        const string path = "Assets/Materials/LangitKenjeran.mat";
        var shader = Shader.Find("Kenjeran/Sky");
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(shader);
            AssetDatabase.CreateAsset(m, path);
        }
        m.shader = shader;
        EditorUtility.SetDirty(m);
        return m;
    }

    /// Hujan: partikel memanjang yang jatuh dari kotak 40x40 m di atas pemain.
    static ParticleSystem MakeRain(Material mat)
    {
        var go = new GameObject("Hujan");
        go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = true;
        main.playOnAwake = true;
        main.startLifetime = 0.55f;
        main.startSpeed = 28f;
        main.startSize = 0.04f;
        main.maxParticles = 6000;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var em = ps.emission;
        em.rateOverTime = 0f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(40f, 40f, 1f);
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Stretch;
        r.lengthScale = 2.5f;
        r.velocityScale = 0.02f;
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        ps.Play();
        return ps;
    }

    /// Aktifkan Depth Texture di semua URP asset proyek (dibutuhkan shader air).
    static void EnableDepthTexture()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset"))
        {
            string assetPath = AssetDatabase.GUIDToAssetPath(guid);
            if (!assetPath.StartsWith("Assets/")) continue;          // jangan ubah aset bawaan paket (immutable)
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(assetPath);
            if (asset == null) continue;
            var so = new SerializedObject(asset);
            var prop = so.FindProperty("m_RequireDepthTexture");
            if (prop != null && !prop.boolValue)
            {
                prop.boolValue = true;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(asset);
            }
        }
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int slash = path.LastIndexOf('/');
        AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
    }

    static void EnsureTag(string tag)
    {
        var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
        if (assets == null || assets.Length == 0) return;
        var tm = new SerializedObject(assets[0]);
        var tags = tm.FindProperty("tags");
        for (int i = 0; i < tags.arraySize; i++)
            if (tags.GetArrayElementAtIndex(i).stringValue == tag) return;
        tags.InsertArrayElementAtIndex(tags.arraySize);
        tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = tag;
        tm.ApplyModifiedProperties();
    }
}
