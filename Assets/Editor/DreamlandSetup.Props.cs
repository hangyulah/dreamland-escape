using UnityEditor;
using UnityEngine;

// 추가 소품 모음: 방마다 "이야기가 있는" 잡동사니와 단서 강조 효과
public static partial class DreamlandSetup
{
    // ───────────────────────── 구역과 힌트 단서 ─────────────────────────
    static void MakeZone(string id, string displayName, Vector3 centerWorld, Vector3 size)
    {
        var go = new GameObject("Zone_" + id);
        go.transform.position = centerWorld;
        var z = go.AddComponent<Zone>();
        z.id = id;
        z.displayName = displayName;
        z.bounds = new Bounds(centerWorld, size);
    }

    /// <summary>해당 구역 + 무전 연결 이후에만 나타나는 단서 묶음으로 만든다.</summary>
    static void GateClue(Component target, string zoneId, bool needRadio = true, int needPuzzle = 0)
    {
        var zc = target.gameObject.AddComponent<ZoneClue>();
        zc.zoneId = zoneId;
        zc.needRadio = needRadio;
        zc.needPuzzle = needPuzzle;
    }

    static TextClue AddTextClue(GameObject go, string prompt, string text, string flag = "", bool needRadio = false, string locked = null)
    {
        var tc = go.AddComponent<TextClue>();
        tc.text = text;
        tc.flag = flag;
        tc.needRadio = needRadio;
        if (locked != null) tc.lockedText = locked;
        SetPrompt(tc, prompt);
        return tc;
    }

    /// <summary>바닥/탁자 위에 놓인 종이 단서 (함정으로도 쓴다).</summary>
    static GameObject PaperClue(Transform parent, Vector3 pos, float yaw, string prompt, string text, Color? tint = null)
    {
        var mat = M("plain", tint ?? new Color(0.88f, 0.84f, 0.7f), 1f, 0.1f);
        var go = B("PaperClue", parent, pos, new Vector3(0.34f, 0.015f, 0.25f), mat, true, new Vector3(0, yaw, 0));
        AddTextClue(go, prompt, text);
        return go;
    }

    // ───────────────────────── 단서 강조: 반짝이는 입자 ─────────────────────────
    static void Sparkle(Transform parent, Vector3 localPos, Color color, float radius = 0.35f)
    {
        var go = new GameObject("ClueSparkle");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.startLifetime = 2.6f;
        main.startSpeed = 0.12f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.06f);
        main.startColor = color;
        main.maxParticles = 40;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = ps.emission;
        emission.rateOverTime = 7f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = radius;
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                     new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(0f, 1f) });
        col.color = grad;
        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.y = 0.15f;

        var r = go.GetComponent<ParticleSystemRenderer>();
        var mat = new Material(Shader.Find("Legacy Shaders/Particles/Additive"));
        mat.SetTexture("_MainTex", TextureGen.Get("softdot"));
        r.sharedMaterial = mat;
    }

    /// <summary>단서를 위에서 비추는 스포트라이트 (원뿔형 빛으로 시선을 끈다).</summary>
    static void ClueSpot(Transform parent, Vector3 from, Vector3 to, Color color, float intensity = 3.5f, float angle = 38f)
    {
        var l = AddLight("ClueSpot", parent, from, color, intensity, Vector3.Distance(from, to) * 2.2f, LightType.Spot, false);
        l.spotAngle = angle;
        l.transform.rotation = Quaternion.LookRotation((to - from).normalized);
    }

    // ───────────────────────── VARCO 3D 모델 헬퍼 ─────────────────────────
    const string VarcoDir = "Assets/Models/Varco/";

    /// <summary>
    /// VARCO GLB 모델을 그룹 아래에 붙인다. height(또는 width)에 맞게 균일 스케일하고 바닥 중앙을 그룹 원점에 맞춘다.
    /// 모델이 없으면 false를 돌려주므로 호출쪽이 기존 프리미티브 소품으로 되돌아갈 수 있다.
    /// </summary>
    static bool Varco(string file, Transform g, float height, float width = 0f, bool collider = true, float modelYaw = 0f)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(VarcoDir + file + ".glb");
        if (asset == null) return false;
        var savedRot = g.localRotation;
        g.localRotation = Quaternion.identity;   // yaw 없이 측정해야 바운드가 정확하다 (끝에서 복원)
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        inst.name = file;
        inst.transform.SetParent(g, false);
        inst.transform.localRotation = Quaternion.Euler(0, modelYaw, 0);

        var rends = inst.GetComponentsInChildren<Renderer>();
        if (rends.Length == 0) { Object.DestroyImmediate(inst); g.localRotation = savedRot; return false; }
        var b = rends[0].bounds;
        foreach (var r in rends) b.Encapsulate(r.bounds);

        float s = width > 0f ? width / Mathf.Max(b.size.x, b.size.z) : height / b.size.y;
        inst.transform.localScale = Vector3.one * s;
        // 스케일 후 바운드 재계산 → 바닥 중앙을 원점으로
        b = rends[0].bounds;
        foreach (var r in rends) b.Encapsulate(r.bounds);
        var local = g.InverseTransformPoint(new Vector3(b.center.x, b.min.y, b.center.z));
        inst.transform.localPosition -= local;

        if (collider)
        {
            b = rends[0].bounds;
            foreach (var r in rends) b.Encapsulate(r.bounds);
            var bc = g.gameObject.AddComponent<BoxCollider>();
            bc.center = g.InverseTransformPoint(b.center);
            bc.size = b.size;   // g는 균일 스케일 1이라 월드 크기 = 로컬 크기 (yaw만 있으면 박스가 약간 커질 수 있음)
        }
        g.localRotation = savedRot;
        return true;
    }

    /// <summary>
    /// 이미 프리미티브로 만든 소품(퍼즐 컴포넌트·충돌체·조명이 붙은 그룹)의 겉모습만 VARCO 모델로 바꾼다.
    /// 충돌체가 있는 오브젝트는 렌더러만 떼고(상호작용 유지), 나머지 장식 오브젝트는 통째로 지운다.
    /// 모델 파일이 없으면 아무것도 바꾸지 않고 false를 돌려준다.
    /// </summary>
    static bool SwapVisual(Transform g, string file, float height, float width = 0f, float modelYaw = 180f)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(VarcoDir + file + ".glb") == null) return false;
        foreach (var r in g.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (r == null) continue;
            var go = r.gameObject;
            if (go.GetComponent<Collider>() != null)
            {
                var mf = go.GetComponent<MeshFilter>();
                Object.DestroyImmediate(r);
                if (mf != null) Object.DestroyImmediate(mf);
            }
            else Object.DestroyImmediate(go);
        }
        return Varco(file, g, height, width, false, modelYaw);
    }

    // ───────────────────────── 병원 소품 ─────────────────────────
    static void PleatedCurtain(Transform parent, Vector3 center, float width, float yaw, bool torn)
    {
        var g = Group("Curtain", parent, center, yaw);
        if (Varco("curtain", g, 2.4f, width + 0.1f, false)) return;
        var fabric = M("curtain", Color.white, 0.8f, 0.05f);
        var rail = M("plain", new Color(0.3f, 0.3f, 0.32f), 1f, 0.5f, 0.5f);
        B("Rail", g, new Vector3(0, 2.5f, 0), new Vector3(width + 0.1f, 0.04f, 0.04f), rail, false);
        int n = Mathf.RoundToInt(width / 0.28f);
        var rng = new System.Random(n * 7 + (int)(center.z * 10));
        for (int i = 0; i < n; i++)
        {
            float x = -width / 2f + (i + 0.5f) * (width / n);
            float h = (torn && i >= n - 2) ? 1.2f + (float)rng.NextDouble() * 0.5f : 2.25f;
            B("Fold", g, new Vector3(x, 2.45f - h / 2f, (i % 2 == 0 ? 0.05f : -0.05f)), new Vector3(width / n * 1.2f, h, 0.035f), fabric, false,
              new Vector3(0, Rand(rng, -9, 9), torn && i == n - 1 ? 8f : 0f));
        }
    }

    static void VendingMachine(Transform parent, Vector3 pos, float yaw)
    {
        var g = Group("VendingMachine", parent, pos, yaw);
        if (Varco("vending_machine", g, 1.9f, 0f, true, 0f)) return;   // 보정: yaw 0° = 앞면이 그룹 +z
        var body = M("rust", new Color(0.55f, 0.18f, 0.2f), 0.6f, 0.45f, 0.4f);
        var dark = M("plain", new Color(0.04f, 0.04f, 0.05f), 1f, 0.5f);
        B("Body", g, new Vector3(0, 0.95f, 0), new Vector3(1.0f, 1.9f, 0.9f), body);
        var glass = B("Glass", g, new Vector3(0, 1.15f, 0.46f), new Vector3(0.78f, 1.2f, 0.02f), Glow(new Color(0.5f, 0.85f, 1f), 1.1f), false);
        Color[] can = { new Color(0.9f, 0.2f, 0.2f), new Color(0.2f, 0.6f, 0.95f), new Color(0.95f, 0.8f, 0.25f), new Color(0.3f, 0.8f, 0.4f) };
        for (int row = 0; row < 4; row++)
            for (int c = 0; c < 4; c++)
                B("Can", g, new Vector3(-0.27f + c * 0.18f, 0.7f + row * 0.28f, 0.44f), new Vector3(0.11f, 0.2f, 0.02f), M("plain", can[(row + c) % 4], 1f, 0.6f), false);
        B("Slot", g, new Vector3(0, 0.25f, 0.46f), new Vector3(0.6f, 0.18f, 0.02f), dark, false);
        var l = AddLight("VendingGlow", g, new Vector3(0, 1.3f, 1.4f), new Color(0.5f, 0.85f, 1f), 1.4f, 6f);
        AddFlicker(glass, l, glass.GetComponent<Renderer>(), new Color(0.5f, 0.85f, 1f) * 1.1f, 0.9f);
    }

    static void ReceptionDesk(Transform parent, Vector3 pos, float yaw)
    {
        var g = Group("ReceptionDesk", parent, pos, yaw);
        var wood = M("wood", new Color(0.7f, 0.55f, 0.45f), 0.7f, 0.2f);
        var top = M("plain", new Color(0.55f, 0.58f, 0.55f), 1f, 0.5f);
        var dark = M("plain", new Color(0.05f, 0.05f, 0.06f), 1f, 0.5f);
        B("Front", g, new Vector3(0, 0.55f, 0), new Vector3(3.2f, 1.1f, 0.5f), wood);
        B("Top", g, new Vector3(0, 1.12f, 0), new Vector3(3.3f, 0.06f, 0.65f), top, false);
        B("Return", g, new Vector3(1.6f, 0.55f, 0.8f), new Vector3(0.5f, 1.1f, 1.4f), wood);
        var mon = B("Monitor", g, new Vector3(-0.7f, 1.45f, 0.1f), new Vector3(0.5f, 0.35f, 0.05f), dark, false, new Vector3(0, 12, 0));
        var scr = B("Screen", g, new Vector3(-0.7f, 1.45f, 0.07f), new Vector3(0.42f, 0.27f, 0.01f), Glow(new Color(0.3f, 1f, 0.55f), 0.7f), false, new Vector3(0, 12, 0));
        AddPulse(scr, new Color(0.3f, 1f, 0.55f), 0.1f, 1f, 6f);
        P(PrimitiveType.Cylinder, "Bell", g, new Vector3(0.5f, 1.17f, 0), new Vector3(0.12f, 0.03f, 0.12f), M("rust", new Color(1f, 0.85f, 0.5f), 1f, 0.8f, 0.8f), false);
        var paper = M("plain", new Color(0.88f, 0.86f, 0.78f), 1f, 0.1f);
        for (int i = 0; i < 5; i++)
            B("Paper", g, new Vector3(-1.3f + i * 0.5f, 1.16f, 0.1f), new Vector3(0.28f, 0.01f, 0.2f), paper, false, new Vector3(0, 15f * i - 20f, 0));
        // 뒤쪽 서류 선반
        B("Shelf", g, new Vector3(0, 1.7f, -0.9f), new Vector3(3.0f, 0.05f, 0.35f), wood, false);
        for (int i = 0; i < 9; i++)
            B("Binder", g, new Vector3(-1.3f + i * 0.31f, 1.9f, -0.9f), new Vector3(0.1f, 0.35f, 0.28f),
              M("plain", Color.HSVToRGB(0.08f + 0.1f * i % 1f, 0.4f, 0.45f), 1f, 0.2f), false);
    }

    static void WallClock(Transform parent, Vector3 pos, float yaw)
    {
        var g = Group("WallClock", parent, pos, yaw);
        var face = M("plain", new Color(0.85f, 0.85f, 0.8f), 1f, 0.3f);
        var dark = M("plain", new Color(0.05f, 0.05f, 0.05f), 1f, 0.4f);
        P(PrimitiveType.Cylinder, "Face", g, Vector3.zero, new Vector3(0.5f, 0.02f, 0.5f), face, false, new Vector3(90, 0, 0));
        P(PrimitiveType.Cylinder, "Rim", g, new Vector3(0, 0, 0.01f), new Vector3(0.54f, 0.015f, 0.54f), dark, false, new Vector3(90, 0, 0));
        B("HourHand", g, new Vector3(0.04f, 0.04f, -0.02f), new Vector3(0.025f, 0.15f, 0.01f), dark, false, new Vector3(0, 0, -60));
        B("MinuteHand", g, new Vector3(0.0f, 0.1f, -0.025f), new Vector3(0.02f, 0.22f, 0.01f), dark, false, new Vector3(0, 0, 8));
    }

    static void SinkAndMirror(Transform parent, Vector3 pos, float yaw)
    {
        var g = Group("Sink", parent, pos, yaw);
        var porcelain = M("plain", new Color(0.85f, 0.88f, 0.88f), 1f, 0.7f, 0.1f);
        var steel = M("plain", new Color(0.75f, 0.78f, 0.8f), 1f, 0.8f, 0.8f);
        B("Basin", g, new Vector3(0, 0.9f, 0), new Vector3(0.7f, 0.18f, 0.5f), porcelain);
        B("Pedestal", g, new Vector3(0, 0.45f, -0.05f), new Vector3(0.2f, 0.85f, 0.2f), porcelain, false);
        P(PrimitiveType.Cylinder, "Tap", g, new Vector3(0, 1.1f, -0.15f), new Vector3(0.04f, 0.1f, 0.04f), steel, false);
        B("Mirror", g, new Vector3(0, 1.75f, -0.24f), new Vector3(0.8f, 0.9f, 0.03f), M("plain", new Color(0.35f, 0.45f, 0.5f), 1f, 0.95f, 0.8f), false);
        B("MirrorCrackA", g, new Vector3(0.1f, 1.8f, -0.22f), new Vector3(0.015f, 0.8f, 0.01f), M("plain", new Color(0.8f, 0.9f, 1f), 1f, 0.5f), false, new Vector3(0, 0, 25));
        B("MirrorCrackB", g, new Vector3(-0.12f, 1.7f, -0.22f), new Vector3(0.012f, 0.6f, 0.01f), M("plain", new Color(0.8f, 0.9f, 1f), 1f, 0.5f), false, new Vector3(0, 0, -35));
    }

    static void MedCart(Transform parent, Vector3 pos, float yaw)
    {
        var g = Group("MedCart", parent, pos, yaw);
        if (Varco("medical_cart", g, 1.0f, 0f, true, 0f)) return;
        var steel = M("plain", new Color(0.75f, 0.8f, 0.8f), 1f, 0.6f, 0.6f);
        B("Tray1", g, new Vector3(0, 0.85f, 0), new Vector3(0.7f, 0.04f, 0.45f), steel);
        B("Tray2", g, new Vector3(0, 0.45f, 0), new Vector3(0.7f, 0.04f, 0.45f), steel, false);
        for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
            {
                P(PrimitiveType.Cylinder, "Post", g, new Vector3(0.32f * x, 0.45f, 0.2f * z), new Vector3(0.03f, 0.43f, 0.03f), steel, false);
                P(PrimitiveType.Sphere, "Wheel", g, new Vector3(0.32f * x, 0.05f, 0.2f * z), Vector3.one * 0.1f, M("plain", new Color(0.05f, 0.05f, 0.05f), 1f, 0.3f), false);
            }
        var glass = M("plain", new Color(0.6f, 0.8f, 0.7f), 1f, 0.9f, 0f, new Color(0.04f, 0.1f, 0.06f));
        for (int i = 0; i < 4; i++)
            P(PrimitiveType.Cylinder, "Vial", g, new Vector3(-0.25f + i * 0.14f, 0.95f, 0.05f), new Vector3(0.05f, 0.08f, 0.05f), glass, false);
        B("Syringe", g, new Vector3(0.15f, 0.89f, -0.12f), new Vector3(0.18f, 0.02f, 0.02f), M("plain", Color.white, 1f, 0.6f), false, new Vector3(0, 30, 0));
    }

    static void BedsideTable(Transform parent, Vector3 pos, float yaw)
    {
        var g = Group("BedsideTable", parent, pos, yaw);
        if (Varco("chest", g, 0.8f, 0f, true, 0f)) return;
        var mat = M("plain", new Color(0.78f, 0.8f, 0.76f), 1f, 0.35f, 0.1f);
        B("Body", g, new Vector3(0, 0.4f, 0), new Vector3(0.45f, 0.8f, 0.4f), mat);
        B("Drawer", g, new Vector3(0, 0.55f, 0.205f), new Vector3(0.38f, 0.25f, 0.01f), M("plain", new Color(0.5f, 0.52f, 0.5f), 1f, 0.3f), false);
        B("Handle", g, new Vector3(0, 0.55f, 0.22f), new Vector3(0.12f, 0.02f, 0.02f), M("plain", new Color(0.8f, 0.8f, 0.8f), 1f, 0.8f, 0.8f), false);
        P(PrimitiveType.Cylinder, "Cup", g, new Vector3(0.1f, 0.86f, 0), new Vector3(0.08f, 0.06f, 0.08f), M("plain", new Color(0.9f, 0.9f, 0.85f), 1f, 0.5f), false);
    }

    static void TeddyBear(Transform parent, Vector3 pos, float yaw)
    {
        var g = Group("Teddy", parent, pos, yaw);
        if (Varco("teddy_bear", g, 0.5f, 0f, false, 0f)) return;
        var fur = M("fabric", new Color(1.25f, 0.85f, 0.55f), 1f, 0.05f);
        var dark = M("plain", new Color(0.05f, 0.04f, 0.04f), 1f, 0.3f);
        P(PrimitiveType.Sphere, "Body", g, new Vector3(0, 0.18f, 0), new Vector3(0.32f, 0.36f, 0.3f), fur, false);
        P(PrimitiveType.Sphere, "Head", g, new Vector3(0, 0.46f, 0), Vector3.one * 0.24f, fur, false);
        P(PrimitiveType.Sphere, "EarL", g, new Vector3(-0.1f, 0.6f, 0), Vector3.one * 0.09f, fur, false);
        P(PrimitiveType.Sphere, "EarR", g, new Vector3(0.1f, 0.6f, 0), Vector3.one * 0.09f, fur, false);
        P(PrimitiveType.Sphere, "Snout", g, new Vector3(0, 0.43f, 0.11f), Vector3.one * 0.1f, M("fabric", new Color(1.4f, 1.1f, 0.8f), 1f, 0.05f), false);
        P(PrimitiveType.Sphere, "EyeL", g, new Vector3(-0.045f, 0.5f, 0.1f), Vector3.one * 0.03f, dark, false);
        P(PrimitiveType.Sphere, "EyeR", g, new Vector3(0.045f, 0.5f, 0.1f), Vector3.one * 0.03f, dark, false);
        P(PrimitiveType.Sphere, "ArmL", g, new Vector3(-0.2f, 0.2f, 0.04f), new Vector3(0.1f, 0.2f, 0.1f), fur, false);
        P(PrimitiveType.Sphere, "ArmR", g, new Vector3(0.2f, 0.2f, 0.04f), new Vector3(0.1f, 0.2f, 0.1f), fur, false);
    }

    static void Poster(Transform parent, Vector3 pos, float yaw, Color a, Color b, float w = 0.6f, float h = 0.85f)
    {
        var g = Group("Poster", parent, pos, yaw);
        B("Frame", g, Vector3.zero, new Vector3(w + 0.08f, h + 0.08f, 0.03f), M("plain", new Color(0.12f, 0.1f, 0.09f), 1f, 0.4f), false);
        B("Sheet", g, new Vector3(0, 0, -0.018f), new Vector3(w, h, 0.01f), M("plain", a, 1f, 0.15f), false);
        B("Shape", g, new Vector3(0, h * 0.12f, -0.026f), new Vector3(w * 0.55f, h * 0.35f, 0.008f), M("plain", b, 1f, 0.15f), false);
        B("TextBar", g, new Vector3(0, -h * 0.3f, -0.026f), new Vector3(w * 0.7f, h * 0.08f, 0.008f), M("plain", new Color(0.12f, 0.12f, 0.14f), 1f, 0.2f), false);
    }

    static void HangingCeilingTile(Transform parent, Vector3 pos)
    {
        var g = Group("HangingTile", parent, pos);
        var tile = M("ceiling", new Color(1.4f, 1.4f, 1.35f), 0.5f, 0.05f);
        B("Tile", g, new Vector3(0, 0, 0), new Vector3(1.1f, 0.04f, 1.1f), tile, false, new Vector3(0, 12, 28));
        B("Hole", g, new Vector3(0.45f, 0.22f, 0), new Vector3(0.9f, 0.02f, 1.1f), M("plain", new Color(0.02f, 0.02f, 0.02f), 1f, 0.1f), false);
        P(PrimitiveType.Cylinder, "Wire", g, new Vector3(-0.4f, 0.3f, 0), new Vector3(0.01f, 0.3f, 0.01f), M("plain", new Color(0.1f, 0.1f, 0.1f), 1f, 0.2f), false);
    }

    // ───────────────────────── 공원 소품 ─────────────────────────
    static void PosterBoard(Transform parent, Vector3 pos, float yaw)
    {
        var g = Group("PosterBoard", parent, pos, yaw);
        var wood = M("wood", new Color(0.55f, 0.45f, 0.38f), 0.6f, 0.1f);
        B("Board", g, new Vector3(0, 1.3f, 0), new Vector3(1.6f, 2.0f, 0.08f), wood);
        P(PrimitiveType.Cylinder, "LegL", g, new Vector3(-0.7f, 0.5f, 0.1f), new Vector3(0.08f, 0.5f, 0.08f), wood, false);
        P(PrimitiveType.Cylinder, "LegR", g, new Vector3(0.7f, 0.5f, 0.1f), new Vector3(0.08f, 0.5f, 0.08f), wood, false);
        Color[] c = { new Color(0.75f, 0.3f, 0.3f), new Color(0.3f, 0.55f, 0.7f), new Color(0.8f, 0.7f, 0.35f) };
        for (int i = 0; i < 3; i++)
            B("Sheet", g, new Vector3(-0.45f + i * 0.45f, 1.35f + (i == 1 ? 0.1f : -0.05f), -0.05f), new Vector3(0.36f, 0.6f, 0.01f),
              M("plain", c[i], 1f, 0.15f), false, new Vector3(0, 0, (i - 1) * 7f));
    }

    static void WarningTape(Transform parent, Vector3 a, Vector3 b)
    {
        var red = M("plain", new Color(0.8f, 0.12f, 0.1f), 1f, 0.3f);
        var white = M("plain", new Color(0.9f, 0.9f, 0.85f), 1f, 0.3f);
        var d = b - a;
        int n = Mathf.RoundToInt(d.magnitude / 0.35f);
        for (int i = 0; i < n; i++)
        {
            var p = Vector3.Lerp(a, b, (i + 0.5f) / n) + Vector3.down * 0.08f * Mathf.Sin((i + 0.5f) / n * Mathf.PI);
            var go = B("Tape", parent, p, new Vector3(0.36f, 0.12f, 0.01f), i % 2 == 0 ? red : white, false);
            go.transform.rotation = Quaternion.LookRotation(Vector3.Cross(d.normalized, Vector3.up), Vector3.up) * Quaternion.Euler(0, 0, 0);
        }
    }

    static void LeafPile(Transform parent, Vector3 pos, System.Random rng)
    {
        var leaf = M("grass", new Color(1.6f, 1.1f, 0.5f), 0.4f, 0.05f);
        for (int i = 0; i < 6; i++)
            P(PrimitiveType.Sphere, "Leaf", parent, pos + new Vector3(Rand(rng, -0.5f, 0.5f), 0.04f, Rand(rng, -0.5f, 0.5f)),
              new Vector3(Rand(rng, 0.3f, 0.6f), 0.08f, Rand(rng, 0.3f, 0.6f)), leaf, false);
    }

    static void Puddle(Transform parent, Vector3 pos, float radius)
    {
        P(PrimitiveType.Cylinder, "Puddle", parent, pos + new Vector3(0, 0.025f, 0), new Vector3(radius, 0.005f, radius * 0.7f),
          M("plain", new Color(0.12f, 0.17f, 0.24f), 1f, 0.95f, 0.2f), false);
    }

    static void Swing(Transform parent, Vector3 pos, float yaw)
    {
        var g = Group("SwingSet", parent, pos, yaw);
        if (Varco("swing", g, 2.5f, 0f, false, 180f)) return;
        var iron = M("rust", new Color(0.55f, 0.5f, 0.5f), 0.6f, 0.45f, 0.6f);
        Beam(g, new Vector3(-1.4f, 0, 0), new Vector3(-0.6f, 2.4f, 0), 0.1f, iron);
        Beam(g, new Vector3(1.4f, 0, 0), new Vector3(0.6f, 2.4f, 0), 0.1f, iron);
        B("Top", g, new Vector3(0, 2.4f, 0), new Vector3(1.4f, 0.1f, 0.1f), iron, false);
        Beam(g, new Vector3(-0.2f, 2.4f, 0), new Vector3(-0.22f, 0.45f, 0), 0.02f, iron);
        Beam(g, new Vector3(0.2f, 2.4f, 0), new Vector3(0.22f, 0.45f, 0), 0.02f, iron);
        B("Seat", g, new Vector3(0, 0.45f, 0), new Vector3(0.5f, 0.04f, 0.2f), M("wood", Color.white, 0.7f, 0.1f), false);
    }
}
