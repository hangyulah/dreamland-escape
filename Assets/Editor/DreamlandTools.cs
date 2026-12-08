using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 배치 모드 도구.
///   빌드:     Unity -batchmode -quit -projectPath ... -executeMethod DreamlandTools.BuildPlayer
///   스크린샷: Unity -batchmode -quit -projectPath ... -executeMethod DreamlandTools.CaptureShots -shotdir 경로
/// (스크린샷은 -nographics 없이 실행해야 렌더링된다)
/// </summary>
public static class DreamlandTools
{
    const string ScenePath = "Assets/Scenes/Prototype.unity";
    public const string BuildDir = "Builds/Win";

    [MenuItem("Dreamland/Build Player")]
    public static void BuildPlayer()
    {
        Directory.CreateDirectory(BuildDir);
        var opts = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = BuildDir + "/DreamlandEscape.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };
        var report = BuildPipeline.BuildPlayer(opts);
        Debug.Log("[Dreamland] Build result: " + report.summary.result + " errors=" + report.summary.totalErrors);
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            EditorApplication.Exit(1);
    }

    struct Shot
    {
        public string name; public Vector3 pos; public Vector3 look;
        public Shot(string n, Vector3 p, Vector3 l) { name = n; pos = p; look = l; }
    }

    // 플레이어 눈높이(1.6m) 시점 + 개요 샷
    static readonly Shot[] Shots =
    {
        new Shot("01_hospital_start",    new Vector3(0, 1.6f, -4.8f),    new Vector3(0, 1.4f, 6)),
        new Shot("02_hospital_board",    new Vector3(-2.6f, 1.6f, 1.0f), new Vector3(-5.8f, 1.7f, 2.0f)),
        new Shot("03_hospital_bed",      new Vector3(-1f, 1.6f, -5.2f),  new Vector3(4.2f, 0.9f, -3.5f)),
        new Shot("04_hospital_window",   new Vector3(-2f, 1.6f, -1.5f),  new Vector3(5.85f, 1.8f, -1.5f)),
        new Shot("05_hospital_hall",     new Vector3(0, 1.6f, 7.2f),     new Vector3(-1, 1.4f, 17)),
        new Shot("06_hospital_cabinet",  new Vector3(-2.6f, 1.6f, 12),   new Vector3(-5.2f, 1.3f, 12)),
        new Shot("07_hospital_keypad",   new Vector3(0.9f, 1.6f, 15.2f), new Vector3(2.3f, 1.4f, 17.65f)),
        new Shot("08_hospital_ward",     new Vector3(0, 1.6f, 19.2f),    new Vector3(0, 1.3f, 27)),
        new Shot("09_park_start",        new Vector3(100, 1.6f, -8),     new Vector3(100, 2f, 10)),
        new Shot("10_park_radio",        new Vector3(101.2f, 1.6f, 1.0f), new Vector3(103.9f, 1.2f, 3.0f)),
        new Shot("11_park_gate_arch",    new Vector3(100, 1.6f, 6),      new Vector3(100, 3.5f, 15)),
        new Shot("12_park_plaza",        new Vector3(100, 1.6f, 17.5f),  new Vector3(100, 1.8f, 33)),
        new Shot("13_park_ticket",       new Vector3(98.2f, 1.6f, 26),   new Vector3(95.65f, 0.55f, 28)),
        new Shot("14_park_court",        new Vector3(100, 1.6f, 47.5f),  new Vector3(103, 5.5f, 58)),
        new Shot("15_park_ferris",       new Vector3(100, 1.6f, 50),     new Vector3(106.5f, 8f, 59)),
        new Shot("17_hospital_stairs",   new Vector3(1.5f, 1.6f, 29.8f), new Vector3(-4.6f, 2.5f, 34f)),
        new Shot("18_hospital_ward2f",   new Vector3(0, 5.4f, 19f),      new Vector3(1.5f, 5.5f, 27f)),
        new Shot("19_finale_road",       new Vector3(50f, 1.6f, 2f),     new Vector3(50f, 2.5f, 38f)),
        new Shot("20_finale_exit",       new Vector3(50f, 1.6f, 24f),    new Vector3(50f, 2f, 40f)),
        new Shot("21_carousel_horses",   new Vector3(91f, 1.6f, 46f),    new Vector3(95f, 1.2f, 54f)),
        new Shot("22_carousel_south",    new Vector3(100f, 1.6f, 46f),   new Vector3(100f, 1.2f, 54f)),
        new Shot("23_carousel_east",     new Vector3(109f, 1.6f, 54f),   new Vector3(100f, 1.2f, 54f)),
        new Shot("24_carousel_north",    new Vector3(100f, 1.6f, 63f),   new Vector3(100f, 1.2f, 54f)),
        new Shot("25_carousel_west",     new Vector3(91f, 1.6f, 54f),    new Vector3(100f, 1.2f, 54f)),
        new Shot("26_safe_close",        new Vector3(2.8f, 5.4f, 35f),   new Vector3(5.3f, 4.3f, 35f)),
        new Shot("27_radio_close",       new Vector3(102.6f, 1.9f, 3f),  new Vector3(103.9f, 1.3f, 3f)),
        new Shot("28_booth_front",       new Vector3(101f, 1.6f, 3f),    new Vector3(106f, 1.7f, 3f)),
        new Shot("29_horse_close",       new Vector3(100f, 1.6f, 48.3f), new Vector3(100f, 1.2f, 51.4f)),
        new Shot("30_popcorn_front",  new Vector3(91.8f, 1.6f, -0.9f),  new Vector3(89.5f, 1.2f, -4f)),
        new Shot("31_popcorn_side",   new Vector3(95f, 1.6f, -4f),     new Vector3(89.5f, 1.2f, -4f)),
        new Shot("16_park_overview",  new Vector3(70, 26, -14),       new Vector3(100, 0, 30)),
    };

    /// <summary>지정한 박스(-box minX maxX minZ maxZ)와 겹치는 충돌체를 로그로 찍는다 (봇이 막히는 원인 찾기용).</summary>
    public static void ListColliders()
    {
        EditorSceneManager.OpenScene(ScenePath);
        var box = new Bounds(new Vector3(50f, 1f, 32f), new Vector3(8f, 2f, 10f));
        foreach (var c in Object.FindObjectsByType<Collider>(FindObjectsSortMode.None))
            if (c.enabled && c.bounds.Intersects(box))
                Debug.Log($"[COLL] {GetPath(c.transform)} {c.GetType().Name} center={c.bounds.center} size={c.bounds.size}");
    }

    /// <summary>플레이어 프리팹의 아바타 A/B를 켜서 앞/옆/뒤에서 찍는다 (방향 확인용).</summary>
    public static void CaptureAvatars()
    {
        string outDir = ArgOr("-shotdir", "Shots");
        Directory.CreateDirectory(outDir);
        EditorSceneManager.OpenScene(ScenePath);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab");
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        inst.transform.position = new Vector3(0, 0, 0);
        var body = inst.transform.Find("Body");
        int idx = 0;
        foreach (var an in inst.GetComponentsInChildren<Animation>(true))
            Debug.Log($"[AVATAR] Animation on {an.name} clip={(an.clip ? an.clip.name + " len=" + an.clip.length : "none")}");
        foreach (var n in new[] { "Avatar_A", "Avatar_B" })
        {
            body.Find("Avatar_A").gameObject.SetActive(n == "Avatar_A");
            body.Find("Avatar_B").gameObject.SetActive(n == "Avatar_B");
            foreach (var dir in new[] { new Vector3(0, 0, 3.5f), new Vector3(3.5f, 0, 0), new Vector3(0, 0, -3.5f) })
            {
                var go = new GameObject("ShotCam");
                var cam = go.AddComponent<Camera>();
                cam.fieldOfView = 40f; cam.nearClipPlane = 0.05f;
                DreamlandSetup.ConfigureCamera(cam);
                go.transform.position = new Vector3(0, 1.0f, 0) + dir;
                go.transform.rotation = Quaternion.LookRotation((new Vector3(0, 0.9f, 0) - go.transform.position).normalized);
                var rt = new RenderTexture(640, 720, 24);
                cam.targetTexture = rt; cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(640, 720, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 640, 720), 0, 0); tex.Apply();
                File.WriteAllBytes(Path.Combine(outDir, $"avatar_{n}_{idx++}.png"), tex.EncodeToPNG());
                RenderTexture.active = null;
                Object.DestroyImmediate(tex); rt.Release(); Object.DestroyImmediate(rt); Object.DestroyImmediate(go);
            }
        }
        Object.DestroyImmediate(inst);
    }

    /// <summary>플레이어 눈높이에서 각 목마를 조준했을 때 실제로 맞는 첫 충돌체를 찍는다 (E 상호작용이 되는지 확인용).</summary>
    public static void TestHorseRays()
    {
        EditorSceneManager.OpenScene(ScenePath);
        Physics.SyncTransforms();
        foreach (var h in Object.FindObjectsByType<HorseSeat>(FindObjectsSortMode.None))
        {
            var col = h.GetComponent<Collider>();
            var target = col != null ? col.bounds.center : h.transform.position;
            string res = "";
            foreach (var d in new[] { new Vector3(0, 0, -1), new Vector3(-1, 0, 0), new Vector3(1, 0, 0), new Vector3(0, 0, 1) })
            {
                var from = target + d.normalized * 2.4f; from.y = 1.6f;
                var dir = (target - from).normalized;
                if (Physics.Raycast(from, dir, out var hit, 3f, ~0, QueryTriggerInteraction.Ignore))
                {
                    var it = hit.collider.GetComponentInParent<Interactable>();
                    res += $" [{d}: {GetPath(hit.collider.transform)} d={hit.distance:F1} interact={(it != null)}]";
                }
                else res += $" [{d}: NOHIT]";
            }
            Debug.Log($"[HORSE] idx={h.ColorIndex} pos={target} col={(col ? col.GetType().Name + " " + col.bounds.size : "none")}{res}");
        }
    }

    /// <summary>모든 상호작용 물체를 눈높이에서 조준해 보고, 사방 중 몇 방향에서 실제로 맞는지 센다 (0이면 E를 누를 수 없는 물체).</summary>
    public static void AuditInteractables()
    {
        EditorSceneManager.OpenScene(ScenePath);
        Physics.SyncTransforms();
        foreach (var it in Object.FindObjectsByType<Interactable>(FindObjectsSortMode.None))
        {
            var cols = it.GetComponentsInChildren<Collider>();
            if (cols.Length == 0) { Debug.Log($"[INT] NOCOLLIDER {GetPath(it.transform)}"); continue; }
            var b = cols[0].bounds; foreach (var c in cols) b.Encapsulate(c.bounds);
            int ok = 0, total = 0; string blockers = "";
            foreach (var d in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
            {
                var from = b.center + d * (Mathf.Max(b.extents.x, b.extents.z) + 1.4f); from.y = 1.6f;
                var aim = new Vector3(b.center.x, Mathf.Clamp(1.6f, b.min.y + 0.05f, b.max.y - 0.05f), b.center.z);
                total++;
                if (Physics.Raycast(from, (aim - from).normalized, out var hit, 3f, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (hit.collider.GetComponentInParent<Interactable>() == it) ok++;
                    else blockers += GetPath(hit.collider.transform) + "; ";
                }
            }
            if (ok < total) Debug.Log($"[INT] {ok}/{total} {GetPath(it.transform)} blockedBy={blockers}");
        }
    }

    /// <summary>납작한 원통에 붙은 캡슐 콜라이더(실제보다 훨씬 큰 투명 벽)를 찾는다.</summary>
    public static void AuditColliders()
    {
        EditorSceneManager.OpenScene(ScenePath);
        foreach (var c in Object.FindObjectsByType<CapsuleCollider>(FindObjectsSortMode.None))
        {
            var ls = c.transform.lossyScale;
            float r = c.radius * Mathf.Max(ls.x, ls.z);
            float h = Mathf.Max(c.height * ls.y, 2f * r);   // 캡슐은 높이가 지름보다 작아질 수 없다
            float visualH = c.height * ls.y;
            if (h > visualH * 1.5f + 0.3f)
                Debug.Log($"[CAP] {GetPath(c.transform)} colliderH={h:F1} visualH={visualH:F1} r={r:F1}");
        }
    }

    public static void DumpAudio() => GameAudio.DumpWavs(ArgOr("-shotdir", "Shots/audio"));

    static string GetPath(Transform t)
    {
        string p = t.name;
        while (t.parent != null) { t = t.parent; p = t.name + "/" + p; }
        return p;
    }

    [MenuItem("Dreamland/Capture Shots")]
    public static void CaptureShots()
    {
        string outDir = ArgOr("-shotdir", "Shots");
        Directory.CreateDirectory(outDir);
        EditorSceneManager.OpenScene(ScenePath);

        foreach (var s in Shots)
        {
            var go = new GameObject("ShotCam");
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = 68f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 400f;
            DreamlandSetup.ConfigureCamera(cam);   // HDR + 후처리 (플레이어 카메라와 동일)
            go.transform.position = s.pos;
            go.transform.rotation = Quaternion.LookRotation((s.look - s.pos).normalized);

            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.Render();

            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(outDir, s.name + ".png"), tex.EncodeToPNG());

            RenderTexture.active = null;
            Object.DestroyImmediate(tex);
            rt.Release();
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(go);
        }
        Debug.Log("[Dreamland] Shots captured: " + Path.GetFullPath(outDir));
    }

    static string ArgOr(string key, string fallback)
    {
        var args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
            if (args[i] == key) return args[i + 1];
        return fallback;
    }
}
