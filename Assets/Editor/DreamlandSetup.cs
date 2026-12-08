using System.IO;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

/// <summary>
/// 메뉴 Dreamland > Build Prototype Scene 으로 프로토타입 씬/프리팹을 (재)생성한다.
/// 배치 모드:  Unity -batchmode -quit -projectPath ... -executeMethod DreamlandSetup.BuildAll
/// 병원/공원 레이아웃은 DreamlandSetup.Hospital.cs / DreamlandSetup.Park.cs 참고.
/// </summary>
public static partial class DreamlandSetup
{
    const string ScenePath = "Assets/Scenes/Prototype.unity";
    const string PlayerPrefabPath = "Assets/Prefabs/Player.prefab";
    const string PrefabListPath = "Assets/Prefabs/DreamlandNetworkPrefabs.asset";
    const string ProfilePath = "Assets/Settings/DreamlandPostFx.asset";

    // 병원은 원점, 공원은 x=100 에 배치 (서로 보이지 않는 거리)
    static readonly Vector3 HospitalOrigin = Vector3.zero;
    static readonly Vector3 ParkOrigin = new Vector3(100, 0, 0);

    [MenuItem("Dreamland/Build Prototype Scene")]
    public static void BuildAll()
    {
        Directory.CreateDirectory("Assets/Scenes");
        Directory.CreateDirectory("Assets/Prefabs");
        Directory.CreateDirectory("Assets/Materials");
        Directory.CreateDirectory("Assets/Settings");

        var playerPrefab = BuildPlayerPrefab();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        BuildAtmosphere();
        BuildNetwork(playerPrefab);
        BuildHospital();
        BuildPark();
        BuildFinale();

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

        PlayerSettings.runInBackground = true;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.productName = "Dreamland Escape";

        AssetDatabase.SaveAssets();
        Debug.Log("[Dreamland] Prototype scene built: " + ScenePath);
    }

    // ───────────────────────── 플레이어 프리팹 ─────────────────────────
    static GameObject BuildPlayerPrefab()
    {
        var root = new GameObject("Player");

        var cc = root.AddComponent<CharacterController>();
        cc.height = 1.8f;
        cc.radius = 0.35f;
        cc.center = new Vector3(0, 0.9f, 0);

        var body = new GameObject("Body");
        body.transform.SetParent(root.transform, false);
        BuildAvatars(body.transform);

        var camGo = new GameObject("PlayerCamera");
        camGo.transform.SetParent(root.transform, false);
        camGo.transform.localPosition = new Vector3(0, 1.6f, 0);
        var cam = camGo.AddComponent<Camera>();
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 600f;
        cam.fieldOfView = 70f;
        camGo.AddComponent<AudioListener>();
        ConfigureCamera(cam);
        camGo.SetActive(false);

        root.AddComponent<NetworkObject>();
        // 각자 자기 위치를 소유한다 (평소엔 서로 다른 맵이라 안 보이고, 엔딩에서 만난다)
        var nt = root.AddComponent<Unity.Netcode.Components.NetworkTransform>();
        nt.AuthorityMode = Unity.Netcode.Components.NetworkTransform.AuthorityModes.Owner;
        nt.SyncScaleX = nt.SyncScaleY = nt.SyncScaleZ = false;
        nt.SyncRotAngleX = nt.SyncRotAngleZ = false;
        var pc = root.AddComponent<PlayerController>();
        var so = new SerializedObject(pc);
        so.FindProperty("cam").objectReferenceValue = cam;
        so.ApplyModifiedPropertiesWithoutUndo();

        var prefab = PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    // ───────────────────────── 네트워크 / HUD ─────────────────────────
    static void BuildNetwork(GameObject playerPrefab)
    {
        var netGo = new GameObject("NetworkManager");
        var nm = netGo.AddComponent<NetworkManager>();
        var utp = netGo.AddComponent<UnityTransport>();
        nm.NetworkConfig.NetworkTransport = utp;
        nm.NetworkConfig.PlayerPrefab = playerPrefab;

        var list = ScriptableObject.CreateInstance<NetworkPrefabsList>();
        list.Add(new NetworkPrefab { Prefab = playerPrefab });
        AssetDatabase.CreateAsset(list, PrefabListPath);
        nm.NetworkConfig.Prefabs.NetworkPrefabsLists.Add(list);

        new GameObject("GameHUD").AddComponent<GameHUD>();

        var pmGo = new GameObject("PuzzleManager");
        pmGo.AddComponent<NetworkObject>();
        pmGo.AddComponent<PuzzleManager>();

        // 접속 전 화면용 카메라 (플레이어 스폰 시 비활성화됨)
        var lobby = new GameObject("LobbyCamera", typeof(Camera), typeof(AudioListener));
        lobby.tag = "MainCamera";
        var lc = lobby.GetComponent<Camera>();
        lc.farClipPlane = 600f;
        ConfigureCamera(lc);
        // 접속 메뉴 뒤로 보이는 풍경: 안개 낀 놀이공원 광장에서 관람차를 올려다본다
        lobby.transform.position = ParkOrigin + new Vector3(2f, 2.2f, 36f);
        lobby.transform.rotation = Quaternion.LookRotation(new Vector3(6f, 7.5f, 25f) - new Vector3(2f, 2.2f, 0f));
    }

    // ───────────────────────── 분위기: 달빛 · 안개 · 후처리 ─────────────────────────
    static void BuildAtmosphere()
    {
        // 밤하늘 (낮은 노출의 절차적 스카이박스)
        var sky = new Material(Shader.Find("Skybox/Procedural"));
        sky.SetColor("_SkyTint", new Color(0.18f, 0.22f, 0.5f));
        sky.SetColor("_GroundColor", new Color(0.015f, 0.02f, 0.04f));
        sky.SetFloat("_Exposure", 0.22f);
        sky.SetFloat("_AtmosphereThickness", 0.55f);
        sky.SetFloat("_SunSize", 0.035f);
        sky.SetFloat("_SunSizeConvergence", 8f);
        AssetDatabase.CreateAsset(sky, "Assets/Materials/NightSky.mat");
        RenderSettings.skybox = sky;

        var moon = new GameObject("Moonlight").AddComponent<Light>();
        moon.type = LightType.Directional;
        moon.color = new Color(0.5f, 0.58f, 0.85f);
        moon.intensity = 1.0f;   // 공원 전경이 너무 어두워 0.6 → 1.0
        moon.shadows = LightShadows.Soft;
        moon.shadowStrength = 0.9f;
        moon.transform.rotation = Quaternion.Euler(38, -35, 0);
        RenderSettings.sun = moon;

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.25f, 0.29f, 0.41f);

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.007f;
        RenderSettings.fogColor = new Color(0.09f, 0.12f, 0.2f);

        BuildNightSky();

        var profile = BuildPostProfile();
        var vol = new GameObject("PostFxVolume").AddComponent<PostProcessVolume>();
        vol.isGlobal = true;
        vol.priority = 1;
        vol.sharedProfile = profile;
    }

    /// <summary>안개에 가려지지 않는 달과 별 (공원 위 하늘).</summary>
    static void BuildNightSky()
    {
        var sky = new GameObject("NightSky").transform;
        var center = ParkOrigin + new Vector3(0, 0, 25);

        var moonMat = new Material(Shader.Find("Dreamland/SkyGlow"));
        moonMat.SetColor("_Color", new Color(0.85f, 0.42f, 0.38f));
        var moon = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        moon.name = "Moon";
        Object.DestroyImmediate(moon.GetComponent<Collider>());
        moon.transform.SetParent(sky, false);
        moon.transform.position = center + new Vector3(-55f, 115f, 200f);
        moon.transform.localScale = Vector3.one * 24f;
        moon.GetComponent<Renderer>().sharedMaterial = moonMat;
        moon.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        var starMat = new Material(Shader.Find("Dreamland/SkyGlow"));
        starMat.SetColor("_Color", new Color(1.3f, 1.4f, 1.9f));
        var rng = new System.Random(99);
        for (int i = 0; i < 260; i++)
        {
            float az = (float)rng.NextDouble() * Mathf.PI * 2f;
            float el = Mathf.Lerp(0.12f, 1.35f, (float)rng.NextDouble());
            var dir = new Vector3(Mathf.Cos(az) * Mathf.Cos(el), Mathf.Sin(el), Mathf.Sin(az) * Mathf.Cos(el));
            var star = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            star.name = "Star";
            Object.DestroyImmediate(star.GetComponent<Collider>());
            star.transform.SetParent(sky, false);
            star.transform.position = center + dir * 330f;
            star.transform.localScale = Vector3.one * Rand(rng, 0.8f, 2.2f);
            star.GetComponent<Renderer>().sharedMaterial = starMat;
            star.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    static PostProcessProfile BuildPostProfile()
    {
        var profile = ScriptableObject.CreateInstance<PostProcessProfile>();

        var bloom = profile.AddSettings<Bloom>();
        bloom.enabled.Override(true);
        bloom.intensity.Override(1.1f);
        bloom.threshold.Override(0.85f);
        bloom.softKnee.Override(0.6f);
        bloom.diffusion.Override(8f);

        var vig = profile.AddSettings<Vignette>();
        vig.enabled.Override(true);
        vig.intensity.Override(0.34f);
        vig.smoothness.Override(0.5f);

        var cg = profile.AddSettings<ColorGrading>();
        cg.enabled.Override(true);
        cg.tonemapper.Override(Tonemapper.ACES);
        cg.temperature.Override(-8f);
        cg.saturation.Override(-8f);
        cg.contrast.Override(14f);
        cg.postExposure.Override(1.15f);

        var ao = profile.AddSettings<AmbientOcclusion>();
        ao.enabled.Override(true);
        ao.mode.Override(AmbientOcclusionMode.ScalableAmbientObscurance);
        ao.intensity.Override(1.4f);
        ao.radius.Override(0.7f);

        var grain = profile.AddSettings<Grain>();
        grain.enabled.Override(true);
        grain.intensity.Override(0.28f);
        grain.size.Override(0.9f);

        var ca = profile.AddSettings<ChromaticAberration>();
        ca.enabled.Override(true);
        ca.intensity.Override(0.035f);

        AssetDatabase.CreateAsset(profile, ProfilePath);
        foreach (var s in profile.settings) AssetDatabase.AddObjectToAsset(s, profile);
        AssetDatabase.SaveAssets();
        return profile;
    }

    /// <summary>카메라를 HDR + 후처리 레이어로 설정 (플레이어 카메라와 스크린샷 카메라 공용).</summary>
    public static void ConfigureCamera(Camera cam)
    {
        cam.allowHDR = true;
        cam.clearFlags = CameraClearFlags.Skybox;

        var layer = cam.gameObject.AddComponent<PostProcessLayer>();
        var resources = AssetDatabase.LoadAssetAtPath<PostProcessResources>(
            "Packages/com.unity.postprocessing/PostProcessing/PostProcessResources.asset");
        layer.Init(resources);
        layer.volumeTrigger = cam.transform;
        layer.volumeLayer = ~0;
        layer.antialiasingMode = PostProcessLayer.Antialiasing.SubpixelMorphologicalAntialiasing;
    }

    // ───────────────────────── 머티리얼 / 프리미티브 헬퍼 ─────────────────────────
    /// <summary>월드 타일링 셰이더 머티리얼. 같은 파라미터면 같은 에셋을 재사용한다.</summary>
    static Material M(string tex, Color tint, float scale = 0.5f, float smooth = 0.15f, float metal = 0f, Color? emission = null)
    {
        var em = emission ?? Color.black;
        string key = $"{tex}_{ColorUtility.ToHtmlStringRGB(tint)}_{scale:0.##}_{smooth:0.##}_{metal:0.##}_{ColorUtility.ToHtmlStringRGBA(em)}";
        string path = $"Assets/Materials/{key}.mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) return existing;

        var mat = new Material(Shader.Find("Dreamland/WorldTiled"));
        mat.SetTexture("_MainTex", TextureGen.Get(tex));
        mat.SetColor("_Color", tint);
        mat.SetFloat("_Scale", scale);
        mat.SetFloat("_Glossiness", smooth);
        mat.SetFloat("_Metallic", metal);
        mat.SetColor("_Emission", em);
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    static Material Glow(Color color, float intensity = 2f) =>
        M("plain", color * 0.4f, 1f, 0.3f, 0f, color * intensity);

    static GameObject P(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat,
                        bool collider = true, Vector3? euler = null)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        if (euler.HasValue) go.transform.localEulerAngles = euler.Value;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static GameObject B(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat,
                        bool collider = true, Vector3? euler = null) =>
        P(PrimitiveType.Cube, name, parent, pos, scale, mat, collider, euler);

    static Transform Group(string name, Transform parent, Vector3 pos, float yaw = 0f)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = pos;
        t.localEulerAngles = new Vector3(0, yaw, 0);
        return t;
    }

    static Light AddLight(string name, Transform parent, Vector3 pos, Color color, float intensity, float range,
                          LightType type = LightType.Point, bool shadows = false)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        var l = go.AddComponent<Light>();
        l.type = type;
        l.color = color;
        l.intensity = intensity;
        l.range = range;
        l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
        return l;
    }

    static void AddFlicker(GameObject host, Light light, Renderer glow, Color glowColor, float instability)
    {
        var f = host.AddComponent<Flicker>();
        var so = new SerializedObject(f);
        so.FindProperty("target").objectReferenceValue = light;
        so.FindProperty("glowRenderer").objectReferenceValue = glow;
        so.FindProperty("glowColor").colorValue = glowColor;
        so.FindProperty("instability").floatValue = instability;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void AddPulse(GameObject go, Color color, float min = 0.1f, float max = 1.0f, float speed = 1.6f)
    {
        var p = go.AddComponent<PulseGlow>();
        var so = new SerializedObject(p);
        so.FindProperty("color").colorValue = color;
        so.FindProperty("min").floatValue = min;
        so.FindProperty("max").floatValue = max;
        so.FindProperty("speed").floatValue = speed;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void AddRotator(GameObject go, Vector3 axis, float dps)
    {
        var r = go.AddComponent<Rotator>();
        var so = new SerializedObject(r);
        so.FindProperty("axis").vector3Value = axis;
        so.FindProperty("degreesPerSecond").floatValue = dps;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void Spawn(string name, Vector3 pos)
    {
        var go = new GameObject(name);
        go.transform.position = pos;
    }

    static void SetPrompt(Interactable target, string text)
    {
        var so = new SerializedObject(target);
        so.FindProperty("prompt").stringValue = text;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetDoorTrigger(SlidingDoor door, SlidingDoor.Trigger trigger)
    {
        var so = new SerializedObject(door);
        so.FindProperty("trigger").enumValueIndex = (int)trigger;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static TextMesh Label(string text, Transform parent, Vector3 pos, float size, Color color, Vector3? euler = null)
    {
        var go = new GameObject("Label_" + text);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        if (euler.HasValue) go.transform.localEulerAngles = euler.Value;
        var tm = go.AddComponent<TextMesh>();
        tm.text = text;
        tm.characterSize = size;
        tm.fontSize = 64;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = Color.white;
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        tm.font = font;
        // 깊이 검사를 하는 전용 셰이더 (기본 텍스트 셰이더는 벽 너머로 글자가 비친다). HDR 색이라 발광 글자도 가능.
        var mat = new Material(Shader.Find("Dreamland/Text3D"));
        mat.SetTexture("_MainTex", font.material.mainTexture);
        mat.SetColor("_Color", color);
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return tm;
    }

    /// <summary>벽·바닥·천장으로 이루어진 방. gapN: &lt;0 북쪽 벽 없음, 0 막힘, &gt;0 그 폭만큼 문틀.</summary>
    static void Shell(string name, Transform parent, float cx, float cz, float w, float d, float h,
                      bool wallSouth, float gapN, Material wallMat, Material floorMat, Material ceilMat)
    {
        var g = Group(name, parent, new Vector3(cx, 0, cz));
        const float t = 0.3f;
        B("Floor", g, new Vector3(0, -0.1f, 0), new Vector3(w, 0.2f, d), floorMat);
        B("Ceiling", g, new Vector3(0, h + 0.1f, 0), new Vector3(w, 0.2f, d), ceilMat);
        B("Wall_W", g, new Vector3(-w / 2f, h / 2f, 0), new Vector3(t, h, d), wallMat);
        B("Wall_E", g, new Vector3(w / 2f, h / 2f, 0), new Vector3(t, h, d), wallMat);
        if (wallSouth) B("Wall_S", g, new Vector3(0, h / 2f, -d / 2f), new Vector3(w, h, t), wallMat);
        if (gapN == 0f) B("Wall_N", g, new Vector3(0, h / 2f, d / 2f), new Vector3(w, h, t), wallMat);
        else if (gapN > 0f)
        {
            float seg = (w - gapN) / 2f;
            float off = gapN / 2f + seg / 2f;
            B("Wall_N_L", g, new Vector3(-off, h / 2f, d / 2f), new Vector3(seg, h, t), wallMat);
            B("Wall_N_R", g, new Vector3(off, h / 2f, d / 2f), new Vector3(seg, h, t), wallMat);
            B("Wall_N_Top", g, new Vector3(0, h - 0.15f, d / 2f), new Vector3(gapN, 0.3f, t), wallMat);
        }

        // 걸레받이 (몰딩)
        var trim = M("wood", new Color(0.4f, 0.38f, 0.34f), 0.6f, 0.1f);
        B("Trim_W", g, new Vector3(-w / 2f + 0.17f, 0.1f, 0), new Vector3(0.05f, 0.2f, d - 0.3f), trim, false);
        B("Trim_E", g, new Vector3(w / 2f - 0.17f, 0.1f, 0), new Vector3(0.05f, 0.2f, d - 0.3f), trim, false);
        if (wallSouth) B("Trim_S", g, new Vector3(0, 0.1f, -d / 2f + 0.17f), new Vector3(w - 0.3f, 0.2f, 0.05f), trim, false);
    }
}
