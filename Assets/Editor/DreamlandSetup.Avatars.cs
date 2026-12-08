using UnityEngine;

// 두 명의 사람 캐릭터 (도형으로 만든 로우폴리 인간형).
// 로컬 +z 가 정면. 발바닥이 y=0.
public static partial class DreamlandSetup
{
    struct Outfit
    {
        public Color skin, hair, top, bottom, shoes, accent;
        public bool hood, ponytail, backpack, gown;
    }

    const float AvatarModelYaw = 0f;

    static void BuildAvatars(Transform body)
    {
        // A: 폐병원에서 깨어난 환자 — 환자복(연한 민트), 짧은 갈색 머리, 손목 밴드
        BuildAvatar(body, "Avatar_A", new Outfit
        {
            skin = new Color(0.93f, 0.78f, 0.66f), hair = new Color(0.25f, 0.16f, 0.1f),
            top = new Color(0.62f, 0.85f, 0.8f), bottom = new Color(0.55f, 0.78f, 0.75f),
            shoes = new Color(0.85f, 0.85f, 0.85f), accent = new Color(0.95f, 0.95f, 1f), gown = true
        });
        // B: 폐놀이공원에서 깨어난 아이 — 노란 후드, 청바지, 까만 머리 + 분홍 머리핀, 배낭
        BuildAvatar(body, "Avatar_B", new Outfit
        {
            skin = new Color(0.85f, 0.65f, 0.5f), hair = new Color(0.06f, 0.05f, 0.07f),
            top = new Color(0.95f, 0.78f, 0.2f), bottom = new Color(0.22f, 0.3f, 0.55f),
            shoes = new Color(0.9f, 0.3f, 0.35f), accent = new Color(1f, 0.45f, 0.65f),
            hood = true, ponytail = true, backpack = true
        });
    }

    static GameObject AvatarPart(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Color color, Vector3? euler = null)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        if (euler.HasValue) go.transform.localEulerAngles = euler.Value;
        go.GetComponent<Renderer>().sharedMaterial = M("plain", color, 1f, 0.15f);
        return go;
    }

    static void BuildAvatar(Transform parent, string name, Outfit o)
    {
        var root = new GameObject(name).transform;
        root.SetParent(parent, false);

        // VARCO 여자아이 모델 (정지 자세). 모델이 있으면 도형 아바타 대신 쓴다.
        if (Varco("girl_walk", root, 1.65f, 0f, false, AvatarModelYaw) || Varco("girl_a", root, 1.65f, 0f, false, AvatarModelYaw))
        {
            if (name == "Avatar_B") TintModel(root, new Color(0.92f, 0.78f, 0.62f), 9);
            root.gameObject.AddComponent<AvatarAnimator>();
            root.gameObject.SetActive(false);
            return;
        }

        // 다리 (엉덩이 높이에 피벗)
        foreach (int s in new[] { -1, 1 })
        {
            var leg = new GameObject(s < 0 ? "LegL" : "LegR").transform;
            leg.SetParent(root, false);
            leg.localPosition = new Vector3(0.11f * s, 0.86f, 0);
            AvatarPart(PrimitiveType.Capsule, "Thigh", leg, new Vector3(0, -0.3f, 0), new Vector3(0.17f, 0.34f, 0.17f), o.gown ? o.skin : o.bottom);
            AvatarPart(PrimitiveType.Capsule, "Shin", leg, new Vector3(0, -0.62f, 0), new Vector3(0.14f, 0.2f, 0.14f), o.gown ? o.skin : o.bottom);
            AvatarPart(PrimitiveType.Cube, "Shoe", leg, new Vector3(0, -0.82f, 0.04f), new Vector3(0.15f, 0.08f, 0.26f), o.shoes);
        }

        // 몸통 (환자복은 길게, 후드티는 짧게)
        float torsoH = o.gown ? 0.82f : 0.58f;
        AvatarPart(PrimitiveType.Cube, "Torso", root, new Vector3(0, o.gown ? 1.06f : 1.18f, 0), new Vector3(0.42f, torsoH, 0.23f), o.top);
        if (o.gown) AvatarPart(PrimitiveType.Cube, "GownHem", root, new Vector3(0, 0.78f, 0), new Vector3(0.46f, 0.12f, 0.27f), o.top);

        // 팔 (어깨 피벗)
        foreach (int s in new[] { -1, 1 })
        {
            var arm = new GameObject(s < 0 ? "ArmL" : "ArmR").transform;
            arm.SetParent(root, false);
            arm.localPosition = new Vector3(0.28f * s, 1.42f, 0);
            AvatarPart(PrimitiveType.Capsule, "Upper", arm, new Vector3(0, -0.22f, 0), new Vector3(0.13f, 0.26f, 0.13f), o.top);
            AvatarPart(PrimitiveType.Capsule, "Lower", arm, new Vector3(0, -0.5f, 0), new Vector3(0.11f, 0.2f, 0.11f), o.gown ? o.skin : o.top);
            AvatarPart(PrimitiveType.Sphere, "Hand", arm, new Vector3(0, -0.72f, 0), Vector3.one * 0.11f, o.skin);
            if (s > 0) AvatarPart(PrimitiveType.Cylinder, "Band", arm, new Vector3(0, -0.66f, 0), new Vector3(0.13f, 0.02f, 0.13f), o.accent);
        }

        // 머리
        AvatarPart(PrimitiveType.Sphere, "Neck", root, new Vector3(0, 1.5f, 0), new Vector3(0.1f, 0.1f, 0.1f), o.skin);
        AvatarPart(PrimitiveType.Sphere, "Head", root, new Vector3(0, 1.64f, 0), new Vector3(0.27f, 0.3f, 0.28f), o.skin);
        var eye = new Color(0.05f, 0.05f, 0.07f);
        AvatarPart(PrimitiveType.Sphere, "EyeL", root, new Vector3(-0.055f, 1.66f, 0.125f), Vector3.one * 0.035f, eye);
        AvatarPart(PrimitiveType.Sphere, "EyeR", root, new Vector3(0.055f, 1.66f, 0.125f), Vector3.one * 0.035f, eye);
        AvatarPart(PrimitiveType.Sphere, "Mouth", root, new Vector3(0, 1.585f, 0.13f), new Vector3(0.05f, 0.012f, 0.02f), new Color(0.55f, 0.2f, 0.2f));

        // 머리카락 / 후드 / 머리핀
        AvatarPart(PrimitiveType.Sphere, "HairTop", root, new Vector3(0, 1.72f, -0.02f), new Vector3(0.3f, 0.2f, 0.31f), o.hair);
        AvatarPart(PrimitiveType.Sphere, "HairBack", root, new Vector3(0, 1.64f, -0.07f), new Vector3(0.29f, 0.3f, 0.2f), o.hair);
        if (o.hood)
            AvatarPart(PrimitiveType.Sphere, "Hood", root, new Vector3(0, 1.5f, -0.1f), new Vector3(0.3f, 0.16f, 0.18f), o.top);
        if (o.ponytail)
        {
            AvatarPart(PrimitiveType.Capsule, "Ponytail", root, new Vector3(0, 1.6f, -0.2f), new Vector3(0.08f, 0.14f, 0.08f), o.hair, new Vector3(-25, 0, 0));
            AvatarPart(PrimitiveType.Sphere, "Clip", root, new Vector3(0.12f, 1.72f, 0.1f), Vector3.one * 0.05f, o.accent);
        }
        if (o.backpack)
        {
            AvatarPart(PrimitiveType.Cube, "Backpack", root, new Vector3(0, 1.2f, -0.2f), new Vector3(0.32f, 0.4f, 0.14f), new Color(0.85f, 0.25f, 0.3f));
            AvatarPart(PrimitiveType.Cube, "BackpackPocket", root, new Vector3(0, 1.1f, -0.28f), new Vector3(0.22f, 0.16f, 0.04f), new Color(0.95f, 0.8f, 0.3f));
        }

        root.gameObject.AddComponent<AvatarAnimator>();
        root.gameObject.SetActive(false);
    }
}
