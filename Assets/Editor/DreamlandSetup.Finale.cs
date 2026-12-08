using UnityEngine;

// 엔딩 무대: 병원(x=0)과 공원(x=100) 사이의 빈 땅에 만든 어두운 길. 두 사람이 양쪽에서 걸어와 만나고,
// 길 끝의 불 켜진 차(출구)로 함께 탈출한다.
public static partial class DreamlandSetup
{
    static void BuildFinale()
    {
        var root = new GameObject("Finale").transform;
        root.position = Vector3.zero;

        var asphalt = M("asphalt", new Color(1.0f, 1.0f, 1.1f), 0.3f, 0.35f);
        var grass = M("grass", new Color(0.7f, 0.78f, 0.62f), 0.22f, 0.05f);
        var line = M("plain", new Color(0.85f, 0.75f, 0.3f), 1f, 0.2f);

        B("Ground", root, new Vector3(50f, -0.1f, 20f), new Vector3(38f, 0.2f, 56f), grass);
        B("Road", root, new Vector3(50f, 0.01f, 20f), new Vector3(26f, 0.04f, 52f), asphalt, false);
        for (int i = 0; i < 12; i++)
            B("Dash", root, new Vector3(50f, 0.04f, -4f + i * 4f), new Vector3(0.2f, 0.01f, 1.8f), line, false);

        FenceLine(root, "Fence_W", new Vector3(36f, 0, -6f), new Vector3(36f, 0, 46f));
        FenceLine(root, "Fence_E", new Vector3(64f, 0, -6f), new Vector3(64f, 0, 46f));
        FenceLine(root, "Fence_S", new Vector3(36f, 0, -6f), new Vector3(64f, 0, -6f));

        var rng = new System.Random(88);
        for (int i = 0; i < 14; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            Tree(root, new Vector3(50f + side * Rand(rng, 16f, 22f), 0, -4f + i * 3.6f), Rand(rng, 7f, 11f));
        }
        LampPost(root, new Vector3(43f, 0, 11f), 0.3f);
        LampPost(root, new Vector3(57f, 0, 11f), 0.8f);
        LampPost(root, new Vector3(43f, 0, 22f), 0f);
        LampPost(root, new Vector3(57f, 0, 22f), 0.5f);
        BuildFog(root, new Vector3(50f, 0.7f, 20f), new Vector3(26f, 1.4f, 50f));

        // 길 끝: 불 켜진 차와 EXIT 아치
        BuildVan(root, new Vector3(50f, 0, 42f));
        var post = M("rust", new Color(0.4f, 0.42f, 0.46f), 0.6f, 0.4f, 0.5f);
        B("ExitPostL", root, new Vector3(44f, 2.5f, 33f), new Vector3(0.3f, 5f, 0.3f), post);
        B("ExitPostR", root, new Vector3(56f, 2.5f, 33f), new Vector3(0.3f, 5f, 0.3f), post);
        B("ExitBeam", root, new Vector3(50f, 5.1f, 33f), new Vector3(12.6f, 0.4f, 0.4f), post, false);
        var exitGlow = Glow(new Color(0.2f, 1f, 0.45f), 2.4f);
        B("ExitSign", root, new Vector3(50f, 4.4f, 32.8f), new Vector3(3.2f, 0.7f, 0.1f), exitGlow, false);
        Label("EXIT", root, new Vector3(50f, 4.4f, 32.7f), 0.14f, new Color(0.02f, 0.2f, 0.07f), Vector3.zero);
        AddLight("ExitGlow", root, new Vector3(50f, 3.5f, 31.5f), new Color(0.3f, 1f, 0.5f), 2.2f, 14f);
        // 탈출 지점 바닥 표시
        B("ExitPad", root, new Vector3(50f, 0.03f, 36f), new Vector3(9.5f, 0.01f, 7.5f), Glow(new Color(0.3f, 1f, 0.55f), 0.25f), false);

        // 두 사람이 마주 보는 시작 지점에 은은한 불빛
        AddLight("MeetLightA", root, new Vector3(40f, 3f, 6f), new Color(0.6f, 0.8f, 1f), 1.3f, 10f);
        AddLight("MeetLightB", root, new Vector3(60f, 3f, 6f), new Color(1f, 0.8f, 0.6f), 1.3f, 10f);
        AddLight("MeetLightMid", root, new Vector3(50f, 5f, 6f), new Color(0.8f, 0.85f, 1f), 1.2f, 14f);

        MakeZone("road", "어두운 길", new Vector3(50f, 3f, 20f), new Vector3(36f, 10f, 56f));
    }

    static void BuildVan(Transform parent, Vector3 pos)
    {
        var g = Group("EscapeVan", parent, pos);
        var body = M("plain", new Color(0.8f, 0.82f, 0.85f), 1f, 0.55f, 0.3f);
        var dark = M("plain", new Color(0.05f, 0.05f, 0.06f), 1f, 0.6f, 0.3f);
        // 앞(길 쪽)이 -z
        var vanModel = Group("VanModel", g, Vector3.zero);
        if (Varco("van", vanModel, 0f, 6.8f, true, 180f))   // 보정: 180°에서 앞면(전조등)이 -z
        {
            var vs = AddLight("Headlights", g, new Vector3(0, 1.0f, -3.9f), new Color(1f, 0.96f, 0.85f), 6f, 38f, LightType.Spot, true);
            vs.spotAngle = 62f;
            vs.transform.localRotation = Quaternion.Euler(4f, 180f, 0f);
            AddLight("Interior", g, new Vector3(0, 1.6f, 1.5f), new Color(1f, 0.85f, 0.55f), 2.2f, 8f);
            return;
        }
        Object.DestroyImmediate(vanModel.gameObject);
        B("Body", g, new Vector3(0, 1.15f, 0), new Vector3(2.4f, 1.7f, 5.6f), body);
        B("Hood", g, new Vector3(0, 0.85f, -3.1f), new Vector3(2.3f, 0.9f, 1.4f), body);
        B("Windshield", g, new Vector3(0, 1.55f, -2.82f), new Vector3(2.1f, 0.8f, 0.08f), M("plain", new Color(0.2f, 0.3f, 0.4f), 1f, 0.8f, 0.2f), false, new Vector3(-25f, 0, 0));
        foreach (int sx in new[] { -1, 1 })
            foreach (float z in new[] { -2.2f, 2.0f })
                P(PrimitiveType.Cylinder, "Wheel", g, new Vector3(1.2f * sx, 0.42f, z), new Vector3(0.84f, 0.12f, 0.84f), dark, false, new Vector3(0, 0, 90));
        var lamp = Glow(new Color(1f, 0.97f, 0.85f), 7f);
        foreach (int sx in new[] { -1, 1 })
            P(PrimitiveType.Sphere, "Headlight", g, new Vector3(0.8f * sx, 0.95f, -3.85f), new Vector3(0.4f, 0.3f, 0.2f), lamp, false);
        var spot = AddLight("Headlights", g, new Vector3(0, 1.0f, -3.9f), new Color(1f, 0.96f, 0.85f), 6f, 38f, LightType.Spot, true);
        spot.spotAngle = 62f;
        spot.transform.localRotation = Quaternion.Euler(4f, 180f, 0f);
        // 열린 뒷문과 안쪽 불빛
        B("BackDoorL", g, new Vector3(-1.4f, 1.15f, 3.3f), new Vector3(0.08f, 1.6f, 1.1f), body, false, new Vector3(0, -65f, 0));
        B("BackDoorR", g, new Vector3(1.4f, 1.15f, 3.3f), new Vector3(0.08f, 1.6f, 1.1f), body, false, new Vector3(0, 65f, 0));
        AddLight("Interior", g, new Vector3(0, 1.6f, 1.5f), new Color(1f, 0.85f, 0.55f), 2.2f, 8f);
    }
}
