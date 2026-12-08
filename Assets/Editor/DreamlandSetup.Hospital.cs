using UnityEngine;

// 폐병원 (플레이어 A): 시작 병실 → 복도(진료 기록·번호 자물쇠) → 병실(퍼즐 3 무대)
public static partial class DreamlandSetup
{
    static void BuildHospital()
    {
        var root = new GameObject("Hospital").transform;
        root.position = HospitalOrigin;

        var wall = M("wallpaper", new Color(1.4f, 1.4f, 1.4f), 0.45f, 0.1f);
        var floor = M("tile", new Color(1.5f, 1.5f, 1.5f), 0.5f, 0.5f);
        var ceil = M("ceiling", new Color(1.5f, 1.5f, 1.45f), 0.5f, 0.05f);
        var doorMat = M("wood", new Color(0.7f, 0.45f, 0.35f), 0.8f, 0.25f);

        Shell("Room1", root, 0, 0, 12, 12, 3.5f, true, 2f, wall, floor, ceil);
        Shell("Hall", root, 0, 12, 12, 12, 3.5f, false, 2f, wall, floor, ceil);
        Shell("Ward", root, 0, 23, 12, 10, 3.5f, false, 2.4f, wall, floor, ceil);   // 북쪽에 계단실로 가는 통로

        // ── 문 두 개 (무전 연결 / 병실 번호) ──
        var hDoor = BuildDoor("HospitalDoor", root, new Vector3(0, 1.6f, 6), doorMat);
        hDoor.AddComponent<SlidingDoor>();
        var wDoor = BuildDoor("WardDoor", root, new Vector3(0, 1.6f, 18), doorMat);
        SetDoorTrigger(wDoor.AddComponent<SlidingDoor>(), SlidingDoor.Trigger.Patient);

        BuildHospitalRoom1(root);
        BuildHospitalHall(root);
        BuildHospitalWard(root);
        BuildHospitalFloor2(root, wall, floor, ceil);
        BuildPuzzle45Hospital(root);

        Spawn("SpawnHospital", HospitalOrigin + new Vector3(0, 0.1f, -3f));

        MakeZone("room1", "격리 병실", HospitalOrigin + new Vector3(0, 1.7f, 0), new Vector3(12, 4, 12));
        MakeZone("hall", "접수 복도", HospitalOrigin + new Vector3(0, 1.7f, 12), new Vector3(12, 4, 12));
        MakeZone("ward", "3병동", HospitalOrigin + new Vector3(0, 1.7f, 23), new Vector3(12, 4, 10));
    }

    // 무전이 연결되면 불이 들어오는 공원 안내도 + 보호자 메모 (플레이어 A가 읽고 B에게 전한다)
    static void BuildParkMapBoard(Transform g)
    {
        var grp = Group("ParkMapBoard", g, new Vector3(5.76f, 1.75f, 3.6f));
        var paperMat = M("plain", new Color(0.82f, 0.78f, 0.62f), 1f, 0.1f);
        var board = B("MapBoard", grp, Vector3.zero, new Vector3(0.06f, 0.95f, 1.5f), paperMat);
        AddTextClue(board, "안내도 읽기",
            "[ 드림랜드 안내도 ]\n\n" +
            "   [ 회전목마 · 관람차 ]\n            ↑\n" +
            "   [ 분수 광장 ]\n            ↑\n" +
            "   [ 매표소 · 입구 ]\n\n" +
            "보호자 메모:\n\"우리 아이는 분수 소리를 좋아했어요. 늘 그 근처 의자에 앉아서 이름표를 만지작거렸죠.\"\n\n" +
            "(안내도와 메모를 상대에게 전하자)", "parkmap", true, "전원이 나가 있어 읽을 수 없다.");
        var blue = Glow(new Color(0.35f, 0.55f, 0.9f), 0.4f);
        var green = M("plain", new Color(0.35f, 0.5f, 0.35f), 1f, 0.1f);
        B("MapEntry", grp, new Vector3(-0.04f, -0.3f, 0), new Vector3(0.01f, 0.2f, 1.1f), green, false);
        B("MapPlaza", grp, new Vector3(-0.04f, 0f, 0), new Vector3(0.01f, 0.2f, 1.1f), green, false);
        B("MapFountain", grp, new Vector3(-0.045f, 0f, 0), new Vector3(0.01f, 0.1f, 0.1f), blue, false);
        B("MapCourt", grp, new Vector3(-0.04f, 0.3f, 0), new Vector3(0.01f, 0.2f, 1.1f), green, false);
        Label("PARK MAP", grp, new Vector3(-0.05f, 0.4f, 0), 0.02f, new Color(0.12f, 0.08f, 0.05f), new Vector3(0, 90, 0));
        AddLight("MapGlow", grp, new Vector3(-0.8f, 0.3f, 0), new Color(1f, 0.85f, 0.55f), 1.3f, 3.5f);
        Sparkle(grp, new Vector3(-0.3f, 0, 0), new Color(1f, 0.85f, 0.5f), 0.5f);
        GateClue(grp, "room1");
    }

    static GameObject BuildDoor(string name, Transform parent, Vector3 pos, Material mat)
    {
        var door = B(name, parent, pos, new Vector3(2f, 3.2f, 0.28f), mat);
        // 문짝 장식 판넬과 손잡이 — 플레이어가 오는 남쪽(-z) 면에 붙이고, 문과 함께 움직이도록 자식으로 둔다.
        // (월드 위치/스케일을 유지한 채 부모를 바꾼다)
        var trim = M("wood", new Color(0.35f, 0.22f, 0.18f), 0.8f, 0.2f);
        for (int side = -1; side <= 1; side += 2)
            for (int row = -1; row <= 1; row += 2)
            {
                var panel = B("Panel", parent, pos + new Vector3(0.45f * side, 0.7f * row, -0.145f), new Vector3(0.7f, 1.1f, 0.03f), trim, false);
                panel.transform.SetParent(door.transform, true);
            }
        var handle = P(PrimitiveType.Sphere, "Handle", parent, pos + new Vector3(0.75f, -0.2f, -0.2f), Vector3.one * 0.14f,
                       M("rust", new Color(0.9f, 0.85f, 0.7f), 2f, 0.7f, 0.8f), false);
        handle.transform.SetParent(door.transform, true);
        // 문틀
        var frame = M("wood", new Color(0.3f, 0.25f, 0.22f), 0.8f, 0.2f);
        B(name + "_FrameL", parent, pos + new Vector3(-1.08f, 0.05f, 0), new Vector3(0.16f, 3.3f, 0.4f), frame, false);
        B(name + "_FrameR", parent, pos + new Vector3(1.08f, 0.05f, 0), new Vector3(0.16f, 3.3f, 0.4f), frame, false);
        return door;
    }

    // ───────────────────────── 시작 병실 ─────────────────────────
    static void BuildHospitalRoom1(Transform root)
    {
        var g = Group("Room1_Props", root, Vector3.zero);
        var metalWhite = M("plain", new Color(0.8f, 0.84f, 0.84f), 1f, 0.55f, 0.3f);
        var wood = M("wood", Color.white, 0.7f, 0.2f);
        var rust = M("rust", Color.white, 0.7f, 0.5f, 0.5f);
        var dark = M("plain", new Color(0.06f, 0.06f, 0.07f), 1f, 0.4f);

        CeilingLight(g, new Vector3(0, 3.42f, -1), 1.3f, 0.7f, new Color(0.85f, 1f, 0.88f));
        CeilingLight(g, new Vector3(0, 3.42f, 3), 0f, 0f, Color.white);   // 꺼진 등
        Window(g, new Vector3(5.85f, 1.8f, -1.5f), 90f);

        HospitalBed(g, new Vector3(4.2f, 0, -3.5f), 0f);
        IvStand(g, new Vector3(2.9f, 0, -2.2f));
        Wheelchair(g, new Vector3(3.6f, 0, 3.6f), 200f);

        // 책상 + 스탠드 + 쓰러진 의자
        var desk = Group("Desk", g, new Vector3(-3.5f, 0, -4.8f));
        B("Top", desk, new Vector3(0, 0.9f, 0), new Vector3(2f, 0.06f, 0.9f), wood);
        B("SideL", desk, new Vector3(-0.95f, 0.45f, 0), new Vector3(0.06f, 0.9f, 0.85f), wood);
        B("SideR", desk, new Vector3(0.95f, 0.45f, 0), new Vector3(0.06f, 0.9f, 0.85f), wood);
        B("Back", desk, new Vector3(0, 0.45f, 0.4f), new Vector3(1.9f, 0.9f, 0.05f), wood, false);
        var lampHead = P(PrimitiveType.Sphere, "LampHead", desk, new Vector3(0.6f, 1.25f, 0), new Vector3(0.22f, 0.16f, 0.22f),
                         Glow(new Color(1f, 0.7f, 0.3f), 2.5f), false);
        P(PrimitiveType.Cylinder, "LampPole", desk, new Vector3(0.6f, 1.08f, 0), new Vector3(0.025f, 0.17f, 0.025f), dark, false);
        P(PrimitiveType.Cylinder, "LampBase", desk, new Vector3(0.6f, 0.94f, 0), new Vector3(0.14f, 0.01f, 0.14f), dark, false);
        var lampLight = AddLight("DeskLampLight", desk, new Vector3(0.6f, 1.15f, 0), new Color(1f, 0.7f, 0.35f), 1.0f, 5f);
        AddFlicker(lampHead, lampLight, lampHead.GetComponent<Renderer>(), new Color(1f, 0.7f, 0.3f) * 2.5f, 1f);
        Chair(g, new Vector3(-2.3f, 0.27f, -3.3f), new Vector3(88f, 25f, 0f));

        // 바닥의 종이들
        var rng = new System.Random(7);
        var paper = M("plain", new Color(0.88f, 0.86f, 0.78f), 1f, 0.1f);
        for (int i = 0; i < 16; i++)
            B("Paper", g, new Vector3(Rand(rng, -3.5f, 0.5f), 0.012f + i * 0.0004f, Rand(rng, -5f, -1.2f)),
              new Vector3(0.3f, 0.005f, 0.22f), paper, false, new Vector3(0, Rand(rng, 0, 180), 0));

        // 천장 배관
        P(PrimitiveType.Cylinder, "Pipe", g, new Vector3(0, 3.25f, 5.6f), new Vector3(0.09f, 5.9f, 0.09f), rust, false, new Vector3(0, 0, 90));
        P(PrimitiveType.Cylinder, "Pipe2", g, new Vector3(-5.6f, 3.2f, 0), new Vector3(0.07f, 5.9f, 0.07f), rust, false, new Vector3(90, 0, 0));

        // 고인 물
        B("Puddle", g, new Vector3(-1.4f, 0.006f, 3.4f), new Vector3(2.2f, 0.01f, 1.5f), M("plain", new Color(0.18f, 0.24f, 0.28f), 1f, 0.9f), false);

        // 이야기가 있는 소품들: 세면대+깨진 거울, 정지한 시계, 약품 카트, 떨어진 천장 패널, 포스터, 보조 조명
        SinkAndMirror(g, new Vector3(-5.55f, 0, -1.6f), 90f);
        WallClock(g, new Vector3(2.2f, 2.7f, -5.82f), 180f);
        MedCart(g, new Vector3(-1.3f, 0, 4.9f), 25f);
        HangingCeilingTile(g, new Vector3(2.6f, 3.25f, 2.4f));
        Poster(g, new Vector3(-5.82f, 1.75f, -4.2f), 270f, new Color(0.7f, 0.82f, 0.78f), new Color(0.85f, 0.55f, 0.5f));
        AddLight("Fill_A", g, new Vector3(4.5f, 2.8f, 4.5f), new Color(0.4f, 0.6f, 0.6f), 0.9f, 9f);
        AddLight("Fill_B", g, new Vector3(-4.5f, 2.8f, -4.5f), new Color(0.4f, 0.55f, 0.65f), 0.9f, 9f);

        // ── 퍼즐 1 단서: 게시판 ──
        var nbGroup = Group("NoteBoardGroup", g, new Vector3(-5.8f, 1.7f, 2f));
        var cork = M("wood", new Color(0.85f, 0.65f, 0.4f), 1.2f, 0.05f);
        var board = B("NoteBoard", nbGroup, Vector3.zero, new Vector3(0.12f, 1.1f, 1.6f), cork);
        SetPrompt(board.AddComponent<NoteBoard>(), "게시판 읽기");
        AddPulse(board, new Color(1f, 0.65f, 0.2f), 0.03f, 0.28f);
        var frame = M("wood", new Color(0.3f, 0.2f, 0.14f), 0.8f, 0.2f);
        B("FrameT", nbGroup, new Vector3(0.05f, 0.58f, 0), new Vector3(0.1f, 0.08f, 1.7f), frame, false);
        B("FrameB", nbGroup, new Vector3(0.05f, -0.58f, 0), new Vector3(0.1f, 0.08f, 1.7f), frame, false);
        B("FrameL", nbGroup, new Vector3(0.05f, 0, -0.84f), new Vector3(0.1f, 1.1f, 0.08f), frame, false);
        B("FrameR", nbGroup, new Vector3(0.05f, 0, 0.84f), new Vector3(0.1f, 1.1f, 0.08f), frame, false);
        var rng2 = new System.Random(3);
        for (int i = 0; i < 6; i++)
            B("Note", nbGroup, new Vector3(0.08f, Rand(rng2, -0.3f, 0.3f), -0.6f + i * 0.24f), new Vector3(0.01f, 0.28f, 0.2f), paper, false,
              new Vector3(Rand(rng2, -8, 8), 0, 0));
        B("Pin", nbGroup, new Vector3(0.1f, 0.1f, 0.2f), new Vector3(0.02f, 0.05f, 0.05f), Glow(new Color(1f, 0.2f, 0.1f), 2f), false);
        ClueSpot(nbGroup, new Vector3(1.9f, 1.6f, 0.2f), Vector3.zero, new Color(1f, 0.78f, 0.45f), 4.5f, 34f);
        Sparkle(nbGroup, new Vector3(0.5f, 0, 0), new Color(1f, 0.8f, 0.4f, 0.9f), 0.55f);
        var ink = new Color(0.1f, 0.06f, 0.04f);
        Label("NOTICE", nbGroup, new Vector3(0.14f, 0.43f, 0), 0.028f, ink, new Vector3(0, 270, 0));
        Label("CH.  ?? . ?", nbGroup, new Vector3(0.14f, 0.05f, 0.4f), 0.02f, new Color(0.45f, 0.05f, 0.03f), new Vector3(0, 270, -4));
        var scrib = M("plain", new Color(0.15f, 0.1f, 0.07f), 1f, 0.1f);
        for (int i = 0; i < 9; i++)
            B("Scribble", nbGroup, new Vector3(0.14f, Rand(rng2, -0.38f, 0.28f), Rand(rng2, -0.7f, 0.7f)), new Vector3(0.005f, 0.012f, Rand(rng2, 0.1f, 0.22f)), scrib, false);
        BuildParkMapBoard(g);
        PaperClue(g, new Vector3(-2.6f, 0.012f, -2.4f), 35f, "종이 살펴보기",
            "[ 환자 차트 ]\n\n이름도 번호도 물에 번져\n읽을 수 없다.\n\n(여기엔 단서가 없는 것 같다)");
        var stainD = M("plain", new Color(0.2f, 0.12f, 0.08f), 1f, 0.1f);
        B("WallStain", g, new Vector3(-5.9f, 1.0f, 3.5f), new Vector3(0.01f, 1.8f, 0.5f), stainD, false);
        Chair(g, new Vector3(2.2f, 0.3f, 2.4f), new Vector3(86f, 150f, 0f));
        Chair(g, new Vector3(-1.0f, 0f, -2.0f), new Vector3(0f, 200f, 0f));
        var screenMat = M("curtain", new Color(0.6f, 0.75f, 0.7f), 1f, 0.05f);
        for (int i = 0; i < 3; i++)
            B("PrivacyScreen", g, new Vector3(-3.4f + i * 0.6f, 0.9f, 4.2f + i * 0.1f), new Vector3(0.6f, 1.7f, 0.04f), screenMat, false, new Vector3(0, i == 1 ? 14 : -10, 0));
        for (int i = 0; i < 8; i++)
            B("Paper", g, new Vector3(Rand(rng2, -3.5f, 3.5f), 0.01f, Rand(rng2, -3f, 4f)), new Vector3(0.3f, 0.01f, 0.22f), paper, false, new Vector3(0, Rand(rng2, 0, 180), 0));

        BuildDust(g, new Vector3(0, 1.7f, 0), new Vector3(11, 3, 11));
    }

    // ───────────────────────── 복도 ─────────────────────────
    static void BuildHospitalHall(Transform root)
    {
        var g = Group("Hall_Props", root, Vector3.zero);
        var wood = M("wood", Color.white, 0.7f, 0.2f);
        var steel = M("rust", new Color(0.8f, 0.9f, 0.85f), 0.7f, 0.5f, 0.6f);
        var dark = M("plain", new Color(0.06f, 0.06f, 0.07f), 1f, 0.4f);

        CeilingLight(g, new Vector3(0, 3.42f, 8.6f), 0f, 0f, Color.white);
        CeilingLight(g, new Vector3(0, 3.42f, 12f), 1.2f, 1f, new Color(0.8f, 1f, 0.85f));
        CeilingLight(g, new Vector3(0, 3.42f, 15.4f), 0.8f, 0.4f, new Color(0.9f, 1f, 0.9f));
        Window(g, new Vector3(-5.85f, 1.8f, 9f), -90f);

        // 진료 기록 서랍장 (퍼즐 2 단서)
        var cabGroup = Group("CabinetGroup", g, new Vector3(-5.2f, 0, 12));
        var cabMat = M("rust", new Color(0.7f, 0.85f, 0.78f), 0.5f, 0.45f, 0.5f);
        var cab = B("RecordsCabinet", cabGroup, new Vector3(0, 0.95f, 0), new Vector3(1f, 1.9f, 2.2f), cabMat);
        SetPrompt(cab.AddComponent<RecordsCabinet>(), "진료 기록 보기");
        GateClue(cabGroup, "hall");   // 복도에서만, 무전 연결 이후에만 서랍장이 '열려' 있다
        for (int row = 0; row < 3; row++)
            for (int col = 0; col < 2; col++)
            {
                float y = 0.4f + row * 0.62f, z = -0.52f + col * 1.04f;
                B("DrawerLine", cabGroup, new Vector3(0.505f, y, z), new Vector3(0.01f, 0.5f, 0.95f), dark, false);
                B("Handle", cabGroup, new Vector3(0.53f, y + 0.12f, z), new Vector3(0.04f, 0.03f, 0.3f), steel, false);
                B("LabelFrame", cabGroup, new Vector3(0.51f, y - 0.12f, z), new Vector3(0.01f, 0.1f, 0.3f), M("plain", new Color(0.85f, 0.8f, 0.6f), 1f, 0.1f), false);
            }
        var plate = B("GlowPlate", cabGroup, new Vector3(0.52f, 1.78f, 0), new Vector3(0.02f, 0.1f, 0.5f), Glow(new Color(1f, 0.65f, 0.2f), 1f), false);
        AddPulse(plate, new Color(1f, 0.65f, 0.2f), 0.2f, 2.2f, 2.2f);
        Sparkle(cabGroup, new Vector3(0.7f, 1.7f, 0), new Color(1f, 0.8f, 0.4f, 0.9f), 0.5f);
        ClueSpot(cabGroup, new Vector3(1.9f, 3.0f, 0), new Vector3(0.5f, 1.4f, 0), new Color(1f, 0.85f, 0.6f), 4f, 40f);
        AddLight("CabinetLight", cabGroup, new Vector3(1.6f, 1.9f, 0), new Color(1f, 0.8f, 0.55f), 1.3f, 5.5f);
        SwapVisual(cabGroup, "filing_cabinet", 1.9f, 0f, 0f);   // 모델의 서랍면이 +x(복도)를 보게 (270°는 옆면이 보였다)
        // 서랍장 위의 쓰러진 서류 더미
        var paper = M("plain", new Color(0.88f, 0.86f, 0.78f), 1f, 0.1f);
        B("PaperStack", cabGroup, new Vector3(0, 1.93f, 0.3f), new Vector3(0.5f, 0.1f, 0.35f), paper, false, new Vector3(0, 20, 4));

        // 대기 의자 (동쪽 벽)
        for (int i = 0; i < 3; i++)
        {
            var seat = Group("WaitChair", g, new Vector3(5.2f, 0, 8.2f + i * 0.85f), 270f);
            B("Seat", seat, new Vector3(0, 0.45f, 0), new Vector3(0.6f, 0.06f, 0.6f), wood);
            B("Back", seat, new Vector3(0, 0.85f, 0.28f), new Vector3(0.6f, 0.7f, 0.05f), wood, false);
            B("Leg", seat, new Vector3(0, 0.22f, 0), new Vector3(0.08f, 0.44f, 0.08f), steel, false);
        }
        // 바퀴 달린 이동 침대 + 시트 덮인 형체
        Gurney(g, new Vector3(2.6f, 0, 14.2f), 15f);
        Wheelchair(g, new Vector3(-3.2f, 0, 8f), 140f);

        // 동쪽 벽의 닫힌 문들 (표지판)
        string[] labels = { "X-RAY", "STORAGE", "LAB" };
        for (int i = 0; i < 3; i++)
        {
            float z = 8.4f + i * 3.4f;
            B("SideDoor", g, new Vector3(5.82f, 1.1f, z), new Vector3(0.08f, 2.2f, 1.0f), M("wood", new Color(0.5f, 0.38f, 0.3f), 0.8f, 0.2f), false);
            Label(labels[i], g, new Vector3(5.75f, 2.6f, z), 0.035f, new Color(0.75f, 0.85f, 0.8f), new Vector3(0, 90, 0));
        }

        // 비상구 표지 (출구 문 위)
        var exit = B("ExitSign", g, new Vector3(0, 3.1f, 17.8f), new Vector3(0.7f, 0.22f, 0.06f), Glow(new Color(0.2f, 1f, 0.4f), 2.2f), false);
        Label("EXIT", g, new Vector3(0, 3.1f, 17.74f), 0.03f, new Color(0.02f, 0.2f, 0.06f));
        var exitLight = AddLight("ExitLight", g, new Vector3(0, 2.9f, 17.2f), new Color(0.2f, 1f, 0.4f), 0.6f, 5f);
        AddFlicker(exit, exitLight, exit.GetComponent<Renderer>(), new Color(0.2f, 1f, 0.4f) * 2.2f, 0.3f);

        // 병실 번호 자물쇠 (퍼즐 2)
        var kpGroup = Group("KeypadGroup", g, new Vector3(2.3f, 1.4f, 17.65f));
        var kp = B("WardKeypad", kpGroup, new Vector3(0, 0, 0.1f), new Vector3(0.5f, 0.75f, 0.2f), M("plain", new Color(0.12f, 0.13f, 0.15f), 1f, 0.6f, 0.4f));
        SetPrompt(kp.AddComponent<KeypadLock>(), "병실 번호 입력");
        var screen = B("Screen", kpGroup, new Vector3(0, 0.22f, -0.005f), new Vector3(0.36f, 0.16f, 0.02f), Glow(new Color(0.2f, 1f, 0.4f), 1.2f), false);
        AddPulse(screen, new Color(0.2f, 1f, 0.4f), 0.4f, 1.8f, 2.4f);
        var btn = M("plain", new Color(0.75f, 0.75f, 0.78f), 1f, 0.6f, 0.3f);
        for (int r = 0; r < 4; r++)
            for (int c = 0; c < 3; c++)
                B("Btn", kpGroup, new Vector3(-0.13f + c * 0.13f, 0.02f - r * 0.1f, -0.005f), new Vector3(0.09f, 0.07f, 0.02f), btn, false);
        AddLight("KeypadGlow", kpGroup, new Vector3(0, 0.1f, -0.5f), new Color(0.3f, 1f, 0.5f), 0.9f, 4f);
        Sparkle(kpGroup, new Vector3(0, 0.1f, -0.3f), new Color(0.5f, 1f, 0.7f, 0.9f), 0.35f);

        // 접수대, 자판기, 벽시계, 게시 포스터, 쓰러진 휠체어, 서류와 떨어진 천장 패널
        ReceptionDesk(g, new Vector3(-3.7f, 0, 16.6f), 180f);
        Label("RECEPTION", g, new Vector3(-3.7f, 2.7f, 17.78f), 0.04f, new Color(0.75f, 0.85f, 0.8f));
        B("SignPlate", g, new Vector3(-3.7f, 2.72f, 17.81f), new Vector3(1.5f, 0.32f, 0.02f), dark, false);
        B("SignPlate", g, new Vector3(5.77f, 2.2f, 16.3f), new Vector3(0.02f, 0.3f, 1.3f), dark, false);
        for (int i = 0; i < 3; i++) B("SignPlate", g, new Vector3(5.77f, 2.6f, 8.4f + i * 3.4f), new Vector3(0.02f, 0.28f, 0.9f), dark, false);
        Label("PATIENT RECORDS", g, new Vector3(-4.64f, 2.05f, 12f), 0.016f, new Color(0.8f, 0.9f, 0.85f), new Vector3(0, 270, 0));
        B("SignPlate", g, new Vector3(-4.69f, 2.05f, 12f), new Vector3(0.02f, 0.26f, 1.9f), dark, false);
        var grime = M("plain", new Color(0.1f, 0.12f, 0.1f), 1f, 0.05f);
        var mold = M("plain", new Color(0.12f, 0.2f, 0.12f), 1f, 0.05f);
        B("Mold", g, new Vector3(3.5f, 0.35f, 17.84f), new Vector3(1.6f, 0.7f, 0.01f), mold, false);
        B("Mold", g, new Vector3(-5.84f, 2.8f, 15.5f), new Vector3(0.01f, 0.9f, 1.2f), mold, false);
        B("Smear", g, new Vector3(-1.5f, 0.007f, 12.2f), new Vector3(0.35f, 0.01f, 3.4f), M("plain", new Color(0.28f, 0.07f, 0.05f), 1f, 0.35f), false, new Vector3(0, 8, 0));
        B("Grime", g, new Vector3(2f, 0.007f, 16.9f), new Vector3(3.5f, 0.01f, 0.9f), grime, false);
        Chair(g, new Vector3(-1.4f, 0.3f, 9.6f), new Vector3(84f, 40f, 0f));
        B("Files", g, new Vector3(0.3f, 0.01f, 13f), new Vector3(0.3f, 0.01f, 0.22f), paper, false, new Vector3(0, 25, 0));
        B("Files", g, new Vector3(0.7f, 0.01f, 13.4f), new Vector3(0.3f, 0.01f, 0.22f), paper, false, new Vector3(0, -40, 0));
        B("Files", g, new Vector3(-0.2f, 0.01f, 12.6f), new Vector3(0.3f, 0.01f, 0.22f), paper, false, new Vector3(0, 80, 0));
        VendingMachine(g, new Vector3(-5.3f, 0, 14.7f), 90f);
        WallClock(g, new Vector3(5.82f, 2.6f, 15f), 90f);
        Poster(g, new Vector3(-5.82f, 1.7f, 7.0f), 270f, new Color(0.65f, 0.8f, 0.9f), new Color(0.9f, 0.85f, 0.4f));
        Poster(g, new Vector3(-5.82f, 1.7f, 7.8f), 270f, new Color(0.85f, 0.7f, 0.7f), new Color(0.4f, 0.65f, 0.55f));
        Label("WARD 3  >>", g, new Vector3(5.75f, 2.2f, 16.3f), 0.035f, new Color(0.75f, 0.85f, 0.8f), new Vector3(0, 90, 0));
        HangingCeilingTile(g, new Vector3(-2.5f, 3.3f, 14f));
        var fallen = Group("FallenWheelchair", g, new Vector3(3.9f, 0.3f, 11.8f));
        Wheelchair(fallen, Vector3.zero, 70f);
        fallen.localEulerAngles = new Vector3(0, 0, 88f);
        AddLight("Fill_Hall_A", g, new Vector3(4.5f, 2.8f, 9f), new Color(0.4f, 0.6f, 0.6f), 0.9f, 9f);
        AddLight("Fill_Hall_B", g, new Vector3(-4.5f, 2.8f, 15.5f), new Color(0.4f, 0.55f, 0.65f), 0.9f, 9f);

        // 바닥의 얼룩과 끌린 자국
        var stain = M("plain", new Color(0.32f, 0.08f, 0.06f), 1f, 0.3f);
        B("Stain1", g, new Vector3(1.0f, 0.006f, 10.5f), new Vector3(1.4f, 0.01f, 2.6f), stain, false, new Vector3(0, 20, 0));
        B("Stain2", g, new Vector3(-0.5f, 0.006f, 15.8f), new Vector3(0.9f, 0.01f, 1.2f), stain, false, new Vector3(0, -30, 0));

        BuildDust(g, new Vector3(0, 1.7f, 12), new Vector3(11, 3, 11));
    }

    // ───────────────────────── 병실 (퍼즐 3 무대) ─────────────────────────
    static void BuildHospitalWard(Transform root)
    {
        var g = Group("Ward_Props", root, Vector3.zero);
        var fabric = M("fabric", new Color(0.7f, 0.85f, 0.8f), 1f, 0.05f);
        var dark = M("plain", new Color(0.06f, 0.06f, 0.07f), 1f, 0.4f);

        CeilingLight(g, new Vector3(0, 3.42f, 23), 1.0f, 0.8f, new Color(1f, 0.85f, 0.7f));
        Window(g, new Vector3(5.85f, 1.8f, 23), 90f);

        HospitalBed(g, new Vector3(-4.3f, 0, 21.2f), 0f);
        HospitalBed(g, new Vector3(-4.3f, 0, 25.4f), 0f);
        HospitalBed(g, new Vector3(4.3f, 0, 25.4f), 0f);

        // 침대 사이 주름 커튼 (찢어진 것도 하나)
        PleatedCurtain(g, new Vector3(-4.3f, 0, 23.3f), 2.2f, 0f, false);
        PleatedCurtain(g, new Vector3(4.3f, 0, 23.3f), 2.2f, 0f, true);
        BedsideTable(g, new Vector3(-5.4f, 0, 22.2f), 90f);
        BedsideTable(g, new Vector3(3.0f, 0, 26.3f), 180f);
        TeddyBear(g, new Vector3(4.3f, 0.78f, 25.8f), 200f);
        IvStand(g, new Vector3(-2.8f, 0, 25.2f));
        Poster(g, new Vector3(5.82f, 1.8f, 21f), 90f, new Color(0.8f, 0.75f, 0.9f), new Color(0.9f, 0.6f, 0.65f), 0.5f, 0.7f);
        Poster(g, new Vector3(-5.82f, 1.9f, 26.5f), 270f, new Color(0.7f, 0.85f, 0.75f), new Color(0.95f, 0.8f, 0.4f), 0.5f, 0.7f);
        AddLight("Fill_Ward", g, new Vector3(4.5f, 2.8f, 20f), new Color(0.45f, 0.55f, 0.65f), 0.9f, 9f);
        Sparkle(g, new Vector3(-3.4f, 1.8f, 27.2f), new Color(1f, 0.8f, 0.45f, 0.9f), 0.7f);

        // 아이가 그린 그림 (퍼즐 3 단서가 될 자리)
        var frame = M("wood", new Color(0.25f, 0.16f, 0.1f), 0.8f, 0.2f);
        B("DrawingFrame", g, new Vector3(-3.4f, 1.8f, 27.8f), new Vector3(1.8f, 1.4f, 0.08f), frame, false);
        var drawing = B("Ward_Drawing", g, new Vector3(-3.4f, 1.8f, 27.74f), new Vector3(1.6f, 1.2f, 0.03f), M("plain", new Color(0.95f, 0.85f, 0.6f), 1f, 0.05f), true);
        AddPulse(drawing, new Color(1f, 0.7f, 0.3f), 0.0f, 0.25f, 1.2f);
        // 함정 그림 ("민수"의 그림): 그려진 말의 색 순서는 진짜 정답과 다르다
        var decoySquares = new Renderer[4];
        for (int i = 0; i < 4; i++)
            decoySquares[i] = B("DrawnHorse", g, new Vector3(-3.95f + i * 0.37f, 1.8f, 27.72f), new Vector3(0.24f, 0.4f, 0.02f),
                                M("plain", Palette.Colors[i], 1f, 0.05f), false).GetComponent<Renderer>();
        AddColorDrawing(drawing, "민수", true, decoySquares);
        AddLight("DrawingSpot", g, new Vector3(-3.4f, 3.1f, 26.3f), new Color(1f, 0.8f, 0.55f), 1.4f, 5f, LightType.Point);

        // 심박 모니터 + 바닥의 장난감
        var monitor = Group("Monitor", g, new Vector3(-5.2f, 0, 21.2f), 90f);
        B("Stand", monitor, new Vector3(0, 0.7f, 0), new Vector3(0.06f, 1.4f, 0.06f), dark, false);
        B("Body", monitor, new Vector3(0, 1.45f, 0), new Vector3(0.5f, 0.35f, 0.18f), dark, false);
        var line = B("Screen", monitor, new Vector3(0, 1.45f, -0.095f), new Vector3(0.42f, 0.26f, 0.01f), Glow(new Color(0.2f, 1f, 0.5f), 1.5f), false);
        AddPulse(line, new Color(0.2f, 1f, 0.5f), 0.3f, 1.6f, 4f);
        Color[] toy = { new Color(0.9f, 0.3f, 0.3f), new Color(0.3f, 0.5f, 0.95f), new Color(0.95f, 0.85f, 0.3f) };
        var rng = new System.Random(11);
        for (int i = 0; i < 6; i++)
            B("Toy", g, new Vector3(Rand(rng, -1.5f, 3f), 0.1f, Rand(rng, 19f, 26f)), new Vector3(0.2f, 0.2f, 0.2f),
              M("plain", toy[i % 3], 1f, 0.3f), false, new Vector3(Rand(rng, 0, 90), Rand(rng, 0, 90), 0));

        PaperClue(g, new Vector3(2.4f, 0.012f, 21.4f), -20f, "종이 살펴보기",
            "[ 간호 일지 ]\n\n\"3병동 야간 순회 — 이상 없음.\"\n\n같은 문장이 수십 번 반복되어 있다.\n(이건 단서가 아니다)");
        BuildDust(g, new Vector3(0, 1.7f, 23), new Vector3(11, 3, 9));
    }

    // ───────────────────────── 병원 소품 ─────────────────────────
    static void CeilingLight(Transform parent, Vector3 pos, float lightIntensity, float instability, Color color)
    {
        bool lit = lightIntensity > 0f;
        var mat = lit ? Glow(color, 2.2f) : M("plain", new Color(0.2f, 0.2f, 0.2f), 1f, 0.3f);
        var fixture = B("CeilingLight", parent, pos, new Vector3(1.4f, 0.08f, 0.35f), mat, false);
        B("Housing", parent, pos + new Vector3(0, 0.07f, 0), new Vector3(1.5f, 0.06f, 0.42f), M("plain", new Color(0.3f, 0.3f, 0.3f), 1f, 0.5f, 0.4f), false);
        if (!lit) return;
        var l = AddLight("CeilingLightSource", parent, pos + new Vector3(0, -0.4f, 0), color, lightIntensity * 2.2f, 15f, LightType.Point, true);
        AddFlicker(fixture, l, fixture.GetComponent<Renderer>(), color * 2.2f, instability);
    }

    static void Window(Transform parent, Vector3 pos, float yaw)
    {
        var g = Group("Window", parent, pos, yaw);
        var dark = M("plain", new Color(0.05f, 0.05f, 0.06f), 1f, 0.4f);
        var frame = M("wood", new Color(0.35f, 0.3f, 0.26f), 0.8f, 0.2f);
        // 로컬 +z 가 방 바깥쪽, -z 가 방 안쪽을 향한다
        B("Pane", g, new Vector3(0, 0, 0), new Vector3(1.8f, 1.4f, 0.05f), Glow(new Color(0.22f, 0.32f, 0.6f), 0.7f), false);
        for (int i = -2; i <= 2; i++)
            B("Bar", g, new Vector3(i * 0.36f, 0, -0.07f), new Vector3(0.04f, 1.4f, 0.04f), dark, false);
        B("FrameH", g, new Vector3(0, 0, -0.04f), new Vector3(1.9f, 0.06f, 0.06f), frame, false);
        B("FrameV", g, new Vector3(0, 0, -0.04f), new Vector3(0.06f, 1.5f, 0.06f), frame, false);
        B("FrameT", g, new Vector3(0, 0.72f, -0.04f), new Vector3(1.95f, 0.08f, 0.1f), frame, false);
        B("FrameB", g, new Vector3(0, -0.72f, -0.04f), new Vector3(1.95f, 0.08f, 0.1f), frame, false);
        B("FrameL", g, new Vector3(-0.93f, 0, -0.04f), new Vector3(0.08f, 1.5f, 0.1f), frame, false);
        B("FrameR", g, new Vector3(0.93f, 0, -0.04f), new Vector3(0.08f, 1.5f, 0.1f), frame, false);
        var spot = AddLight("MoonBeam", g, new Vector3(0, 0, -0.3f), new Color(0.5f, 0.65f, 1f), 5f, 14f, LightType.Spot, true);
        spot.spotAngle = 75f;
        spot.transform.localEulerAngles = new Vector3(14f, 180f, 0f);
    }

    const float StretcherYaw = 0f;   // 들것의 긴 축이 그룹 z축과 나란하도록. 스크린샷 보고 조정

    static void HospitalBed(Transform parent, Vector3 pos, float yaw)
    {
        var g = Group("HospitalBed", parent, pos, yaw);
        if (Varco("stretcher", g, 0f, 2.1f, true, StretcherYaw)) return;   // 병상 자리에 들것 모델 (길이 2.1m 기준)
        var steel = M("plain", new Color(0.75f, 0.8f, 0.8f), 1f, 0.55f, 0.5f);
        var mattress = M("fabric", new Color(0.8f, 0.88f, 0.82f), 1f, 0.05f);
        var blanket = M("fabric", new Color(0.55f, 0.7f, 0.75f), 1f, 0.05f);
        B("Frame", g, new Vector3(0, 0.5f, 0), new Vector3(1f, 0.1f, 2.1f), steel);
        B("Mattress", g, new Vector3(0, 0.62f, 0), new Vector3(0.92f, 0.16f, 1.95f), mattress, false);
        B("Blanket", g, new Vector3(0, 0.72f, 0.3f), new Vector3(0.94f, 0.07f, 1.2f), blanket, false);
        B("Pillow", g, new Vector3(0, 0.74f, -0.75f), new Vector3(0.5f, 0.12f, 0.35f), mattress, false);
        B("Headboard", g, new Vector3(0, 0.85f, -1.05f), new Vector3(1f, 0.7f, 0.06f), steel, false);
        B("Footboard", g, new Vector3(0, 0.75f, 1.05f), new Vector3(1f, 0.5f, 0.06f), steel, false);
        B("RailL", g, new Vector3(-0.5f, 0.88f, 0.1f), new Vector3(0.04f, 0.04f, 1.5f), steel, false);
        B("RailR", g, new Vector3(0.5f, 0.88f, 0.1f), new Vector3(0.04f, 0.04f, 1.5f), steel, false);
        for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                P(PrimitiveType.Cylinder, "Leg", g, new Vector3(0.45f * x, 0.25f, 0.95f * z), new Vector3(0.06f, 0.25f, 0.06f), steel, false);
    }

    static void IvStand(Transform parent, Vector3 pos)
    {
        var g = Group("IvStand", parent, pos);
        if (Varco("iv_stand", g, 2.1f, 0f, false, 180f)) return;
        var steel = M("plain", new Color(0.8f, 0.82f, 0.82f), 1f, 0.6f, 0.6f);
        P(PrimitiveType.Cylinder, "Pole", g, new Vector3(0, 1f, 0), new Vector3(0.03f, 1f, 0.03f), steel, false);
        P(PrimitiveType.Cylinder, "Base", g, new Vector3(0, 0.03f, 0), new Vector3(0.5f, 0.02f, 0.5f), steel, false);
        B("Hook", g, new Vector3(0.08f, 2f, 0), new Vector3(0.3f, 0.03f, 0.03f), steel, false);
        B("Bag", g, new Vector3(0.18f, 1.82f, 0), new Vector3(0.12f, 0.28f, 0.05f), M("plain", new Color(0.9f, 0.9f, 0.6f), 1f, 0.8f, 0f, new Color(0.15f, 0.15f, 0.05f)), false);
    }

    static void Wheelchair(Transform parent, Vector3 pos, float yaw)
    {
        var g = Group("Wheelchair", parent, pos, yaw);
        if (Varco("wheelchair", g, 1.0f, 0f, false, 0f)) return;
        var steel = M("rust", new Color(0.7f, 0.75f, 0.75f), 0.7f, 0.5f, 0.6f);
        var vinyl = M("plain", new Color(0.12f, 0.13f, 0.16f), 1f, 0.5f);
        B("Seat", g, new Vector3(0, 0.5f, 0), new Vector3(0.5f, 0.06f, 0.5f), vinyl, false);
        B("Back", g, new Vector3(0, 0.85f, -0.24f), new Vector3(0.5f, 0.7f, 0.05f), vinyl, false);
        B("Arm1", g, new Vector3(-0.27f, 0.7f, 0), new Vector3(0.04f, 0.04f, 0.5f), steel, false);
        B("Arm2", g, new Vector3(0.27f, 0.7f, 0), new Vector3(0.04f, 0.04f, 0.5f), steel, false);
        for (int s = -1; s <= 1; s += 2)
        {
            P(PrimitiveType.Cylinder, "Wheel", g, new Vector3(0.3f * s, 0.32f, -0.1f), new Vector3(0.62f, 0.025f, 0.62f), vinyl, false, new Vector3(0, 0, 90));
            P(PrimitiveType.Cylinder, "Caster", g, new Vector3(0.22f * s, 0.1f, 0.3f), new Vector3(0.2f, 0.02f, 0.2f), vinyl, false, new Vector3(0, 0, 90));
        }
    }

    static void Gurney(Transform parent, Vector3 pos, float yaw)
    {
        var g = Group("Gurney", parent, pos, yaw);
        var steel = M("plain", new Color(0.75f, 0.8f, 0.8f), 1f, 0.55f, 0.5f);
        var sheet = M("fabric", new Color(0.88f, 0.85f, 0.78f), 1f, 0.05f);
        B("Top", g, new Vector3(0, 0.85f, 0), new Vector3(0.8f, 0.08f, 2.0f), steel);
        for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
            {
                P(PrimitiveType.Cylinder, "Leg", g, new Vector3(0.34f * x, 0.42f, 0.85f * z), new Vector3(0.05f, 0.42f, 0.05f), steel, false);
                P(PrimitiveType.Sphere, "Wheel", g, new Vector3(0.34f * x, 0.07f, 0.85f * z), Vector3.one * 0.14f, M("plain", new Color(0.05f, 0.05f, 0.05f), 1f, 0.3f), false);
            }
        // 시트로 덮인 형체
        P(PrimitiveType.Capsule, "Body", g, new Vector3(0, 1.0f, 0.1f), new Vector3(0.45f, 0.75f, 0.35f), sheet, false, new Vector3(90, 0, 0));
        P(PrimitiveType.Sphere, "Head", g, new Vector3(0, 1.02f, -0.75f), new Vector3(0.3f, 0.26f, 0.3f), sheet, false);
        B("Stain", g, new Vector3(0.05f, 1.2f, 0.3f), new Vector3(0.22f, 0.02f, 0.4f), M("plain", new Color(0.35f, 0.06f, 0.05f), 1f, 0.6f), false);
    }

    static void Chair(Transform parent, Vector3 pos, Vector3 euler)
    {
        var g = Group("Chair", parent, pos);
        g.localEulerAngles = euler;
        var wood = M("wood", new Color(0.8f, 0.7f, 0.6f), 0.7f, 0.2f);
        B("Seat", g, new Vector3(0, 0, 0), new Vector3(0.5f, 0.05f, 0.5f), wood, false);
        B("Back", g, new Vector3(0, 0.3f, 0.23f), new Vector3(0.5f, 0.55f, 0.05f), wood, false);
        for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                B("Leg", g, new Vector3(0.22f * x, -0.25f, 0.22f * z), new Vector3(0.05f, 0.5f, 0.05f), wood, false);
    }

    // ───────────────────────── 공용: 먼지 입자 ─────────────────────────
    static void BuildDust(Transform parent, Vector3 localPos, Vector3 box)
    {
        var go = new GameObject("DustMotes");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.startLifetime = 12f;
        main.startSpeed = 0.03f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.09f);
        main.startColor = new Color(0.75f, 0.82f, 1f, 0.5f);
        main.maxParticles = 120;
        main.prewarm = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = ps.emission;
        emission.rateOverTime = 12f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = box;
        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.15f;
        noise.frequency = 0.3f;

        var r = go.GetComponent<ParticleSystemRenderer>();
        var mat = new Material(Shader.Find("Legacy Shaders/Particles/Additive"));
        mat.SetTexture("_MainTex", TextureGen.Get("softdot"));
        r.sharedMaterial = mat;
    }

    static float Rand(System.Random rng, float min, float max) => min + (float)rng.NextDouble() * (max - min);
}
