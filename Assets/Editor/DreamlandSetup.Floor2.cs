using UnityEngine;

// 병원 2층: 병동 북쪽 문 → 계단실 → 2층 복도 → 2층 소아병동 (퍼즐 3 단서)
public static partial class DreamlandSetup
{
    public const float Floor2 = 3.8f;   // 2층 바닥 윗면 높이

    static void BuildHospitalFloor2(Transform root, Material wall, Material floor, Material ceil)
    {
        float F = Floor2;
        var g = Group("Stairs_Props", root, Vector3.zero);
        var concrete = M("concrete", new Color(1.1f, 1.1f, 1.15f), 0.5f, 0.2f);
        var rail = M("rust", new Color(0.55f, 0.6f, 0.6f), 0.6f, 0.5f, 0.6f);
        var dark = M("plain", new Color(0.06f, 0.06f, 0.07f), 1f, 0.4f);

        // 계단실 (북쪽 벽 막힘, 남쪽은 병동 북벽이 막아 줌)
        Shell("Stairwell", root, 0, 33, 12, 10, F + 3.5f, false, 0f, wall, floor, ceil);

        // 병동 1층 천장과 2층 바닥 사이의 띠 (벽 틈 메우기)
        B("Band_W", root, new Vector3(-6f, 3.65f, 23f), new Vector3(0.3f, 0.3f, 10f), wall, false);
        B("Band_E", root, new Vector3(6f, 3.65f, 23f), new Vector3(0.3f, 0.3f, 10f), wall, false);
        B("Band_S", root, new Vector3(0, 3.65f, 18f), new Vector3(12f, 0.3f, 0.3f), wall, false);
        B("Band_N", root, new Vector3(0, 3.65f, 28f), new Vector3(12f, 0.3f, 0.3f), wall, false);

        // 계단: 서쪽 벽을 따라 남→북으로 올라간다
        const int steps = 15;
        float rise = F / steps;
        for (int i = 0; i < steps; i++)
        {
            float h = (i + 1) * rise;
            B("Step", g, new Vector3(-4.6f, h / 2f, 29.2f + i * 0.5f), new Vector3(2.2f, h, 0.5f), concrete);
        }
        // 2층 바닥판: 계단 위쪽 참 + 계단실 전체
        B("Landing", g, new Vector3(-4.75f, F - 0.1f, 37.2f), new Vector3(2.5f, 0.2f, 1.6f), floor);
        B("Slab", g, new Vector3(1.3f, F - 0.1f, 33f), new Vector3(9.4f, 0.2f, 10f), floor);
        // 계단 옆 난간 (2층 바닥에서 계단 쪽으로 떨어지지 않게)
        B("Rail", g, new Vector3(-3.45f, F + 0.5f, 32.5f), new Vector3(0.08f, 1.0f, 7.6f), rail);
        for (int i = 0; i < 8; i++)
            B("RailPost", g, new Vector3(-3.45f, F + 0.5f, 29f + i * 1.0f), new Vector3(0.1f, 1.0f, 0.1f), rail, false);

        // 계단실 조명과 소품
        CeilingLight(g, new Vector3(1.3f, 3.42f, 33f), 1.0f, 0.6f, new Color(0.85f, 1f, 0.9f));
        CeilingLight(g, new Vector3(-4.6f, F + 3.1f, 33f), 1.2f, 0.9f, new Color(0.8f, 0.95f, 1f));
        CeilingLight(g, new Vector3(1.3f, F + 3.42f, 33f), 1.2f, 0.7f, new Color(0.9f, 1f, 0.9f));
        Window(g, new Vector3(5.85f, F + 1.8f, 33f), 90f);
        Window(g, new Vector3(-5.85f, F + 2.2f, 33f), -90f);
        AddLight("Fill_Stairs", g, new Vector3(1.5f, 2.6f, 31f), new Color(0.4f, 0.55f, 0.65f), 0.9f, 8f);
        AddLight("Fill_Stairs_Up", g, new Vector3(-1f, F + 2.6f, 35f), new Color(0.4f, 0.55f, 0.65f), 0.9f, 9f);
        Label("2F  >>", g, new Vector3(0, F + 2.5f, 37.8f), 0.05f, new Color(0.75f, 0.85f, 0.8f), Vector3.zero);
        B("SignPlate", g, new Vector3(0, F + 2.52f, 37.86f), new Vector3(1.4f, 0.34f, 0.02f), dark, false);
        Label("STAIRS", g, new Vector3(2.2f, 2.5f, 29.1f), 0.035f, new Color(0.75f, 0.85f, 0.8f), Vector3.zero);
        // 쓰러진 의자와 어질러진 종이
        Chair(g, new Vector3(2.5f, 0.3f, 31.5f), new Vector3(86f, 20f, 0f));
        var rng = new System.Random(77);
        var paper = M("plain", new Color(0.88f, 0.86f, 0.78f), 1f, 0.1f);
        for (int i = 0; i < 7; i++)
            B("Paper", g, new Vector3(Rand(rng, -2f, 5f), 0.01f, Rand(rng, 29.5f, 37.5f)), new Vector3(0.3f, 0.01f, 0.22f), paper, false, new Vector3(0, Rand(rng, 0, 180), 0));
        BuildDust(g, new Vector3(0, 1.7f, 33), new Vector3(11, 3, 9));

        // ───── 2층 병동 (1층 병동 바로 위) ─────
        var up = Group("Floor2_Ward", root, new Vector3(0, F, 0));
        Shell("Ward2F", up, 0, 23, 12, 10, 3.5f, true, 2.4f, wall, floor, ceil);

        CeilingLight(up, new Vector3(0, 3.42f, 21f), 1.1f, 0.9f, new Color(0.85f, 1f, 0.9f));
        CeilingLight(up, new Vector3(0, 3.42f, 25.5f), 0.6f, 0.2f, new Color(1f, 0.9f, 0.8f));
        Window(up, new Vector3(5.85f, 1.8f, 22f), 90f);
        Window(up, new Vector3(-5.85f, 1.8f, 22f), -90f);
        HospitalBed(up, new Vector3(-4.3f, 0, 20.4f), 0f);
        HospitalBed(up, new Vector3(-4.3f, 0, 25f), 0f);
        HospitalBed(up, new Vector3(4.3f, 0, 20.4f), 0f);
        PleatedCurtain(up, new Vector3(-4.3f, 0, 22.7f), 2.2f, 0f, true);
        PleatedCurtain(up, new Vector3(4.3f, 0, 22.7f), 2.2f, 0f, false);
        BedsideTable(up, new Vector3(-5.4f, 0, 21.4f), 90f);
        TeddyBear(up, new Vector3(-4.3f, 0.78f, 25.5f), 160f);
        IvStand(up, new Vector3(-2.6f, 0, 24.6f));
        Wheelchair(up, new Vector3(3.2f, 0, 19.6f), 200f);
        Poster(up, new Vector3(5.82f, 1.8f, 25.5f), 90f, new Color(0.85f, 0.75f, 0.9f), new Color(0.6f, 0.8f, 0.9f), 0.5f, 0.7f);
        AddLight("Fill_Ward2F", up, new Vector3(4.5f, 2.8f, 22f), new Color(0.45f, 0.55f, 0.7f), 0.9f, 9f);
        Label("WARD 2F", up, new Vector3(0, 2.9f, 18.3f), 0.04f, new Color(0.75f, 0.85f, 0.8f), Vector3.zero);
        B("SignPlate", up, new Vector3(0, 2.92f, 18.36f), new Vector3(1.4f, 0.32f, 0.02f), dark, false);
        // 하나의 침대 이름표
        Label("HANA", up, new Vector3(-5.3f, 1.35f, 25f), 0.025f, new Color(0.9f, 0.5f, 0.6f), new Vector3(0, 90, 0));

        // 하나의 그림 (진짜 단서: 2층 병동에서만, 병동 문이 열린 뒤에 보인다)
        var dg = Group("HanaDrawing", up, new Vector3(3.4f, 1.85f, 27.78f));
        var frame = M("wood", new Color(0.25f, 0.16f, 0.1f), 0.8f, 0.2f);
        B("Frame", dg, new Vector3(0, 0, 0.03f), new Vector3(1.8f, 1.4f, 0.08f), frame, false);
        var sheet = B("Paper", dg, Vector3.zero, new Vector3(1.6f, 1.2f, 0.03f), M("plain", new Color(0.97f, 0.93f, 0.8f), 1f, 0.05f));
        var squares = new Renderer[4];
        for (int i = 0; i < 4; i++)
            squares[i] = B("Square" + i, dg, new Vector3(-0.54f + i * 0.36f, -0.05f, -0.02f), new Vector3(0.28f, 0.34f, 0.02f),
                           M("plain", Palette.Colors[i], 1f, 0.05f), false).GetComponent<Renderer>();
        Label("HANA", dg, new Vector3(0.4f, -0.45f, -0.03f), 0.02f, new Color(0.7f, 0.2f, 0.3f), Vector3.zero);
        AddColorDrawing(sheet, "하나", false, squares);
        ClueSpot(dg, new Vector3(0, 1.0f, -1.8f), Vector3.zero, new Color(1f, 0.85f, 0.55f), 4.5f, 40f);
        Sparkle(dg, new Vector3(0, 0, -0.5f), new Color(1f, 0.85f, 0.5f, 0.9f), 0.6f);
        GateClue(dg, "ward2f", false);

        BuildDust(up, new Vector3(0, 1.7f, 23), new Vector3(11, 3, 9));

        MakeZone("stairs", "계단실", HospitalOrigin + new Vector3(0, 1.7f, 33), new Vector3(12, 4, 10));
        MakeZone("hall2f", "2층 복도", HospitalOrigin + new Vector3(0, F + 1.85f, 33), new Vector3(12, 3.7f, 10));
        MakeZone("ward2f", "2층 소아병동", HospitalOrigin + new Vector3(0, F + 1.85f, 23), new Vector3(12, 3.7f, 10));
    }

    static void AddColorDrawing(GameObject host, string artist, bool decoy, Renderer[] squares)
    {
        var cd = host.AddComponent<ColorDrawing>();
        cd.artist = artist;
        cd.decoy = decoy;
        cd.squares = squares;
        SetPrompt(cd, "그림 살펴보기");
    }
}
