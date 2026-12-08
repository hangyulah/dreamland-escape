using UnityEditor;
using UnityEngine;

// 폐놀이공원 (플레이어 B): 입구(매표소·무전기) → 광장(자유이용권) → 회전목마/관람차 구역
public static partial class DreamlandSetup
{
    static void BuildPark()
    {
        var root = new GameObject("Park").transform;
        root.position = ParkOrigin;

        var grass = M("grass", new Color(0.85f, 0.9f, 0.7f), 0.22f, 0.05f);
        var asphalt = M("asphalt", new Color(1.15f, 1.15f, 1.25f), 0.3f, 0.35f);

        // ── 바닥: 잔디 3구역 + 중앙 아스팔트 길 + 광장 원형 포장 ──
        B("Ground_Entry", root, new Vector3(0, -0.1f, 0), new Vector3(30, 0.2f, 30), grass);
        B("Ground_Plaza", root, new Vector3(0, -0.1f, 30), new Vector3(30, 0.2f, 30), grass);
        B("Ground_Court", root, new Vector3(0, -0.1f, 55), new Vector3(30, 0.2f, 20), grass);
        B("Path", root, new Vector3(0, 0.01f, 25), new Vector3(5, 0.04f, 80), asphalt, false);
        P(PrimitiveType.Cylinder, "PlazaPaving", root, new Vector3(0, 0.01f, 30), new Vector3(18, 0.02f, 18), asphalt, false);
        P(PrimitiveType.Cylinder, "CourtPaving", root, new Vector3(-1, 0.01f, 55), new Vector3(20, 0.02f, 16), asphalt, false);

        // ── 울타리 ──
        FenceLine(root, "Fence_W", new Vector3(-15, 0, -15), new Vector3(-15, 0, 65));
        FenceLine(root, "Fence_E", new Vector3(15, 0, -15), new Vector3(15, 0, 65));
        FenceLine(root, "Fence_S", new Vector3(-15, 0, -15), new Vector3(15, 0, -15));
        FenceLine(root, "Fence_N", new Vector3(-15, 0, 65), new Vector3(15, 0, 65));
        FenceLine(root, "Fence_Gate1_L", new Vector3(-15, 0, 15), new Vector3(-3, 0, 15));
        FenceLine(root, "Fence_Gate1_R", new Vector3(3, 0, 15), new Vector3(15, 0, 15));
        FenceLine(root, "Fence_Gate2_L", new Vector3(-15, 0, 45), new Vector3(-3, 0, 45));
        FenceLine(root, "Fence_Gate2_R", new Vector3(3, 0, 45), new Vector3(15, 0, 45));

        // ── 문 두 개 ──
        var gate1 = IronGate("ParkGate", root, new Vector3(0, 0, 15), "CLOSED");
        gate1.AddComponent<SlidingDoor>();
        var gate2 = IronGate("CarouselGate", root, new Vector3(0, 0, 45), "CLOSED");
        SetDoorTrigger(gate2.AddComponent<SlidingDoor>(), SlidingDoor.Trigger.Patient);
        EntranceArch(root, new Vector3(0, 0, 15));

        BuildParkEntry(root);
        BuildParkPlaza(root);
        BuildParkCourt(root);
        BuildPuzzle45Park(root);

        // 바깥 실루엣 나무들
        var rng = new System.Random(5);
        for (int i = 0; i < 26; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            Tree(root, new Vector3(side * Rand(rng, 18f, 26f), 0, -14f + i * 3.1f), Rand(rng, 7f, 12f));
        }

        BuildFog(root, new Vector3(0, 0.8f, 25), new Vector3(28, 1.5f, 78));
        Spawn("SpawnPark", ParkOrigin + new Vector3(0, 0.1f, -8f));

        MakeZone("entry", "매표소 앞", ParkOrigin + new Vector3(0, 3, 0), new Vector3(34, 10, 30));
        MakeZone("plaza", "분수 광장", ParkOrigin + new Vector3(0, 3, 30), new Vector3(34, 10, 30));
        MakeZone("court", "회전목마 광장", ParkOrigin + new Vector3(0, 3, 55), new Vector3(34, 10, 20));
        BuildHospitalMapPost(root);
    }

    // 무전이 연결되면 불이 들어오는 병원 층별 안내판 (플레이어 B가 읽고 A에게 전한다) + 함정 단서들
    static void BuildHospitalMapPost(Transform root)
    {
        var g = Group("EntryClues", root, Vector3.zero);
        var grp = Group("HospitalMapPost", g, new Vector3(3.5f, 0, -3f));
        var plank = M("plank", Color.white, 0.5f, 0.1f);
        var paperMat = M("plain", new Color(0.8f, 0.82f, 0.78f), 1f, 0.1f);
        B("PostL", grp, new Vector3(-0.85f, 0.9f, 0), new Vector3(0.12f, 1.8f, 0.12f), plank);
        B("PostR", grp, new Vector3(0.85f, 0.9f, 0), new Vector3(0.12f, 1.8f, 0.12f), plank);
        var board = B("MapBoard", grp, new Vector3(0, 1.45f, 0), new Vector3(1.7f, 1.1f, 0.06f), paperMat);
        AddTextClue(board, "안내판 읽기",
            "[ 폐병원 층별 안내 ]\n\n" +
            "   [ 3병동 ]  병실 · 잠긴 문\n            ↑\n" +
            "   [ 접수 복도 ]  서랍장 · 자물쇠\n            ↑\n" +
            "   [ 격리 병실 ]  비상 연락 게시판\n\n" +
            "\"환자 명부는 접수 복도, 은회색 서랍장에 잠들어 있다.\"\n\n" +
            "(안내판을 상대에게 전하자)", "hospmap", true, "불이 나가 있어 읽을 수 없다.");
        var teal = M("plain", new Color(0.35f, 0.5f, 0.5f), 1f, 0.1f);
        B("MapWard", grp, new Vector3(0, 1.8f, -0.04f), new Vector3(1.3f, 0.25f, 0.01f), teal, false);
        B("MapHall", grp, new Vector3(0, 1.45f, -0.04f), new Vector3(1.3f, 0.25f, 0.01f), teal, false);
        B("MapRoom", grp, new Vector3(0, 1.1f, -0.04f), new Vector3(1.3f, 0.25f, 0.01f), teal, false);
        B("MapDrawer", grp, new Vector3(-0.45f, 1.45f, -0.05f), new Vector3(0.12f, 0.16f, 0.01f), Glow(new Color(0.8f, 0.9f, 1f), 0.5f), false);
        Label("HOSPITAL", grp, new Vector3(0, 1.88f, -0.06f), 0.025f, new Color(0.1f, 0.12f, 0.12f), Vector3.zero);
        AddLight("MapGlow", grp, new Vector3(0, 2.2f, -0.8f), new Color(0.8f, 0.95f, 1f), 1.4f, 3.5f);
        Sparkle(grp, new Vector3(0, 1.4f, -0.4f), new Color(0.8f, 0.95f, 1f), 0.5f);
        GateClue(grp, "entry");

        // 함정: 무심코 읽게 되는 가짜 단서
        PaperClue(g, new Vector3(-3.2f, 0.02f, 5.5f), 20f, "종이 살펴보기",
            "[ 찢어진 표 조각 ]\n\n번호가 번져 읽을 수 없다.\n\n(이 표는 아닌 것 같다)", new Color(0.95f, 0.88f, 0.6f));
        PaperClue(g, new Vector3(-2.5f, 0.02f, 47.5f), -35f, "종이 살펴보기",
            "[ 경품 교환권 ]\n\n오래전 기간이 끝난 교환권이다.\n환자 번호는 어디에도 없다.", new Color(0.9f, 0.7f, 0.7f));
    }

    // ───────────────────────── 입구: 매표소 + 무전기 (퍼즐 1) ─────────────────────────
    static void BuildParkEntry(Transform root)
    {
        var g = Group("Entry_Props", root, Vector3.zero);
        var wood = M("wood", new Color(0.85f, 0.6f, 0.5f), 0.7f, 0.15f);
        var plank = M("plank", Color.white, 0.5f, 0.1f);
        var dark = M("plain", new Color(0.06f, 0.06f, 0.07f), 1f, 0.4f);
        var cream = M("plain", new Color(0.85f, 0.8f, 0.65f), 1f, 0.1f);
        var red = M("plain", new Color(0.65f, 0.15f, 0.18f), 1f, 0.1f);

        // 매표소
        var booth = Group("TicketBooth", g, new Vector3(6, 0, 3));
        B("Body", booth, new Vector3(0, 1.3f, 0), new Vector3(3f, 2.6f, 3f), plank);
        B("Roof", booth, new Vector3(0, 2.7f, 0), new Vector3(3.8f, 0.2f, 3.8f), dark);
        B("RoofTrim", booth, new Vector3(0, 2.85f, 0), new Vector3(3.9f, 0.1f, 3.9f), red, false);
        for (int i = 0; i < 8; i++) // 줄무늬 차양
            B("Awning", booth, new Vector3(-1.85f, 2.35f, -1.4f + i * 0.4f), new Vector3(0.6f, 0.06f, 0.4f),
              i % 2 == 0 ? red : cream, false, new Vector3(0, 0, -28f));
        B("Window", booth, new Vector3(-1.52f, 1.5f, 0), new Vector3(0.05f, 0.9f, 1.4f), Glow(new Color(1f, 0.7f, 0.35f), 0.6f), false);
        Label("TICKETS", booth, new Vector3(-1.58f, 2.05f, 0), 0.06f, new Color(1f, 0.85f, 0.5f), new Vector3(0, 90, 0));
        AddLight("BoothGlow", booth, new Vector3(-2f, 1.5f, 0), new Color(1f, 0.7f, 0.35f), 1.2f, 7f);
        SwapVisual(booth, "ticket_booth", 3.3f, 0f, 270f);   // 보정 결과: 모델 앞면은 yaw 180°에서 -z, 270°에서 -x(카운터 쪽)

        // 카운터 + 무전기
        B("Counter", g, new Vector3(3.9f, 0.5f, 3f), new Vector3(1.2f, 1f, 2.4f), wood);
        var radioG = Group("RadioGroup", g, new Vector3(3.9f, 1.0f, 3f));
        var olive = M("plain", new Color(0.3f, 0.42f, 0.3f), 1f, 0.45f, 0.35f);
        var radio = B("Radio", radioG, new Vector3(0, 0.2f, 0), new Vector3(0.24f, 0.4f, 0.55f), olive);
        SetPrompt(radio.AddComponent<RadioDial>(), "무전기 조작");
        P(PrimitiveType.Cylinder, "Speaker", radioG, new Vector3(-0.125f, 0.22f, -0.12f), new Vector3(0.22f, 0.01f, 0.22f), dark, false, new Vector3(0, 0, 90));
        P(PrimitiveType.Cylinder, "Antenna", radioG, new Vector3(0.05f, 0.7f, 0.2f), new Vector3(0.012f, 0.3f, 0.012f), M("plain", new Color(0.7f, 0.7f, 0.7f), 1f, 0.8f, 0.8f), false);
        P(PrimitiveType.Cylinder, "Dial", radioG, new Vector3(-0.13f, 0.3f, 0.15f), new Vector3(0.1f, 0.015f, 0.1f), M("plain", new Color(0.85f, 0.8f, 0.6f), 1f, 0.5f), false, new Vector3(0, 0, 90));
        var led = P(PrimitiveType.Sphere, "Led", radioG, new Vector3(-0.13f, 0.38f, -0.12f), Vector3.one * 0.05f, Glow(new Color(1f, 0.25f, 0.1f), 2.5f), false);
        AddPulse(led, new Color(1f, 0.25f, 0.1f), 0.2f, 3f, 3f);
        var lamp = AddLight("RadioGlow", radioG, new Vector3(-0.5f, 0.4f, 0), new Color(1f, 0.4f, 0.2f), 0.8f, 3f);
        AddFlicker(led, lamp, led.GetComponent<Renderer>(), new Color(1f, 0.25f, 0.1f) * 2.5f, 0.4f);
        Sparkle(radioG, new Vector3(0, 0.3f, 0), new Color(1f, 0.55f, 0.3f));
        SwapVisual(radioG, "radio", 0.5f, 0f, 270f);   // 보정: 앞면이 -x(카운터 앞쪽 손님 방향)
        ClueSpot(radioG, new Vector3(0.8f, 2.2f, -0.6f), new Vector3(0, 0.2f, 0), new Color(1f, 0.8f, 0.55f), 3.5f);

        // 가로등, 벤치, 쓰레기통, 팝콘 수레, 풍선
        LampPost(g, new Vector3(-5f, 0, -6f), 0.2f);
        LampPost(g, new Vector3(9f, 0, -9f), 0.9f);
        LampPost(g, new Vector3(-6f, 0, 9f), 0f);
        LampPost(g, new Vector3(5.5f, 0, 11f), 0.4f);
        ParkBench(g, new Vector3(-8f, 0, 2f), 90f);
        ParkBench(g, new Vector3(-8f, 0, 6f), 90f);
        TrashCan(g, new Vector3(-7.2f, 0, 4f));
        PopcornCart(g, new Vector3(-10.5f, 0, -4f), 40f);
        var fallenBin = Group("FallenBin", g, new Vector3(-8.5f, 0.35f, 2f));
        TrashCan(fallenBin, Vector3.zero);
        fallenBin.localEulerAngles = new Vector3(0, 30, 88f);
        Tree(g, new Vector3(-12.5f, 0, 11f), 7f);
        Tree(g, new Vector3(12f, 0, -11f), 8f);
        Tree(g, new Vector3(-12f, 0, -11f), 7.5f);
        StringLights(g, new Vector3(-5f, 4.3f, -6f), new Vector3(9f, 4.3f, -9f), 14, 0.9f);
        StringLights(g, new Vector3(-6f, 4.3f, 9f), new Vector3(5.5f, 4.3f, 11f), 12, 0.8f);
    }

    // ───────────────────────── 광장: 분수 + 자유이용권 (퍼즐 2) ─────────────────────────
    static void BuildParkPlaza(Transform root)
    {
        var g = Group("Plaza_Props", root, Vector3.zero);
        var stone = M("concrete", new Color(1f, 1f, 1.05f), 0.4f, 0.2f);
        var water = M("plain", new Color(0.02f, 0.04f, 0.06f), 1f, 0.95f);

        // 분수 (물이 말라 있다)
        var fg = Group("Fountain", g, new Vector3(0, 0, 30));
        if (!Varco("fountain", fg, 3.0f, 7.4f, true, 180f))
        {
            Object.DestroyImmediate(fg.gameObject);
            P(PrimitiveType.Cylinder, "Basin", g, new Vector3(0, 0.3f, 30), new Vector3(7f, 0.3f, 7f), stone);
            P(PrimitiveType.Cylinder, "BasinInner", g, new Vector3(0, 0.55f, 30), new Vector3(6.2f, 0.05f, 6.2f), water, false);
            P(PrimitiveType.Cylinder, "Pillar", g, new Vector3(0, 1.4f, 30), new Vector3(0.9f, 1.4f, 0.9f), stone);
            P(PrimitiveType.Cylinder, "Bowl", g, new Vector3(0, 2.7f, 30), new Vector3(2.4f, 0.12f, 2.4f), stone, false);
        }
        var fountainLight = AddLight("FountainLight", g, new Vector3(0, 3.5f, 30), new Color(0.5f, 0.7f, 1f), 1.4f, 14f);
        AddFlicker(g.gameObject, fountainLight, null, Color.white, 0.4f);

        // 가로등 / 줄 전구
        LampPost(g, new Vector3(-9f, 0, 20f), 0.3f);
        LampPost(g, new Vector3(9f, 0, 20f), 0f);
        LampPost(g, new Vector3(-9f, 0, 40f), 0.8f);
        LampPost(g, new Vector3(9f, 0, 40f), 0.1f);
        StringLights(g, new Vector3(-9f, 4.3f, 20f), new Vector3(9f, 4.3f, 20f), 18, 1.0f);
        StringLights(g, new Vector3(-9f, 4.3f, 40f), new Vector3(9f, 4.3f, 40f), 18, 1.0f);
        StringLights(g, new Vector3(-9f, 4.3f, 20f), new Vector3(-9f, 4.3f, 40f), 16, 0.8f);
        StringLights(g, new Vector3(9f, 4.3f, 20f), new Vector3(9f, 4.3f, 40f), 16, 0.8f);

        // 벤치 + 찢어진 자유이용권
        ParkBench(g, new Vector3(-4f, 0, 28f), 90f);
        var tGroup = Group("TicketGroup", g, new Vector3(-4.35f, 0.5f, 28f));
        var ticket = B("TicketStub", tGroup, Vector3.zero, new Vector3(0.6f, 0.04f, 0.42f), M("plain", new Color(0.98f, 0.9f, 0.6f), 1f, 0.1f), true, new Vector3(0, 25, 0));
        SetPrompt(ticket.AddComponent<TicketStub>(), "자유이용권 살펴보기");
        GateClue(tGroup, "plaza");   // 분수 광장에서만, 무전 연결 이후에만 보인다
        AddPulse(ticket, new Color(1f, 0.85f, 0.4f), 0.35f, 1.6f, 2.6f);
        AddLight("TicketGlow", tGroup, new Vector3(0, 0.5f, 0), new Color(1f, 0.85f, 0.5f), 1.6f, 4.5f);
        Sparkle(tGroup, new Vector3(0, 0.2f, 0), new Color(1f, 0.9f, 0.5f));
        Label("ADMIT ONE", tGroup, new Vector3(0, 0.03f, 0.02f), 0.02f, new Color(0.35f, 0.05f, 0.05f), new Vector3(-90, 25, 0));
        ClueSpot(tGroup, new Vector3(0.6f, 2.4f, -0.8f), Vector3.zero, new Color(1f, 0.9f, 0.6f), 4f);

        ParkBench(g, new Vector3(5f, 0, 31f), 270f);
        ParkBench(g, new Vector3(-8f, 0, 33f), 90f);
        TrashCan(g, new Vector3(-5.8f, 0, 26f));
        var fallenBin2 = Group("FallenBin", g, new Vector3(-3.4f, 0.35f, 33.5f));
        TrashCan(fallenBin2, Vector3.zero);
        fallenBin2.localEulerAngles = new Vector3(0, -50, 86f);
        Puddle(g, new Vector3(0f, 0.55f, 30f), 1.5f);
        var litter = new System.Random(5);
        for (int i = 0; i < 14; i++) LeafPile(g, new Vector3(Rand(litter, -4f, 4f), 0, 30f + Rand(litter, -4f, 4f)), litter);
        Tree(g, new Vector3(-12f, 0, 18f), 8f);
        Tree(g, new Vector3(12f, 0, 24f), 7f);
        Tree(g, new Vector3(-12.5f, 0, 42f), 9f);
        Tree(g, new Vector3(12.5f, 0, 43f), 7.5f);

        // 흩어진 전단지
        var rng = new System.Random(13);
        var paper = M("plain", new Color(0.8f, 0.75f, 0.6f), 1f, 0.1f);
        for (int i = 0; i < 22; i++)
            B("Flyer", g, new Vector3(Rand(rng, -10f, 10f), 0.04f, Rand(rng, 17f, 43f)), new Vector3(0.28f, 0.005f, 0.2f), paper, false,
              new Vector3(0, Rand(rng, 0, 180), 0));
    }

    // ───────────────────────── 회전목마 구역 (퍼즐 3·5 무대) ─────────────────────────
    static void BuildParkCourt(Transform root)
    {
        var g = Group("Court_Props", root, Vector3.zero);
        Carousel(g, new Vector3(-5f, 0, 54f));
        FerrisWheel(g, new Vector3(6.5f, 0, 59f), 7f);

        LampPost(g, new Vector3(-12f, 0, 48f), 0.4f);
        LampPost(g, new Vector3(12f, 0, 48f), 0f);
        LampPost(g, new Vector3(0, 0, 62f), 0.7f);
        StringLights(g, new Vector3(-12f, 4.3f, 48f), new Vector3(0, 4.3f, 62f), 16, 1.1f);
        StringLights(g, new Vector3(12f, 4.3f, 48f), new Vector3(0, 4.3f, 62f), 16, 1.1f);

        // 게임 부스
        var plank = M("plank", Color.white, 0.5f, 0.1f);
        var red = M("plain", new Color(0.65f, 0.15f, 0.18f), 1f, 0.1f);
        var cream = M("plain", new Color(0.85f, 0.8f, 0.65f), 1f, 0.1f);
        var stall = Group("GameStall", g, new Vector3(11f, 0, 50f), 270f);
        B("Body", stall, new Vector3(0, 0.55f, 0), new Vector3(2.8f, 1.1f, 1.2f), plank);
        for (int i = 0; i < 7; i++)
            B("Awning", stall, new Vector3(-1.2f + i * 0.4f, 2.5f, 0.2f), new Vector3(0.4f, 0.06f, 1.6f), i % 2 == 0 ? red : cream, false, new Vector3(-12f, 0, 0));
        B("PostL", stall, new Vector3(-1.35f, 1.25f, 0.8f), new Vector3(0.1f, 2.5f, 0.1f), plank, false);
        B("PostR", stall, new Vector3(1.35f, 1.25f, 0.8f), new Vector3(0.1f, 2.5f, 0.1f), plank, false);
        Label("GAMES", stall, new Vector3(0, 2.2f, 0.92f), 0.05f, new Color(1f, 0.85f, 0.5f), new Vector3(0, 180, 0));
        Tree(g, new Vector3(-12.5f, 0, 62f), 9f);
        Tree(g, new Vector3(13f, 0, 52f), 8f);

        // 회전목마 안내문 (퍼즐 3): 누구를 위한 목마인지 알려 준다 → 병원에서 어느 아이의 그림인지 고르는 열쇠
        var plaque = Group("CarouselPlaque", g, new Vector3(-9f, 0, 48.5f));
        var plankMat = M("plank", Color.white, 0.5f, 0.1f);
        B("Post", plaque, new Vector3(0, 0.7f, 0), new Vector3(0.12f, 1.4f, 0.12f), plankMat);
        var sign = B("Sign", plaque, new Vector3(0, 1.35f, -0.04f), new Vector3(1.2f, 0.7f, 0.06f), M("plain", new Color(0.82f, 0.8f, 0.7f), 1f, 0.1f));
        AddTextClue(sign, "안내문 읽기",
            "[ 회전목마 안내문 ]\n\n이 회전목마는 '하나'를 위해 만들어졌습니다.\n하나가 그린 순서대로 말들을 깨워 주세요.\n\n(안내문을 상대에게 전하자)", "plaque");
        Label("HANA'S CAROUSEL", plaque, new Vector3(0, 1.62f, -0.08f), 0.02f, new Color(0.45f, 0.1f, 0.2f), Vector3.zero);

        var prng = new System.Random(29);
        PosterBoard(g, new Vector3(-9.5f, 0, 24f), 90f);
        PosterBoard(g, new Vector3(9.5f, 0, 36f), 270f);
        WarningTape(g, new Vector3(-3f, 0.9f, 46f), new Vector3(3f, 0.9f, 46f));
        for (int i = 0; i < 4; i++) LeafPile(g, new Vector3(Rand(prng, -9f, 9f), 0, Rand(prng, 20f, 44f)), prng);
        Puddle(g, new Vector3(2f, 0, 30f), 1.4f);
        Puddle(g, new Vector3(-2f, 0, 42f), 1.1f);
        Swing(g, new Vector3(10.5f, 0, 28f), 270f);
    }

    // ───────────────────────── 대형 구조물 ─────────────────────────
    static void FerrisWheel(Transform parent, Vector3 pos, float radius)
    {
        var g = Group("FerrisWheel", parent, pos);
        var iron = M("rust", new Color(0.65f, 0.68f, 0.78f), 0.6f, 0.45f, 0.6f);
        float hubY = radius + 1.7f;

        foreach (int sz in new[] { -1, 1 })
        {
            Beam(g, new Vector3(-radius * 0.55f, 0, sz * 1.3f), new Vector3(0, hubY, sz * 1.3f), 0.28f, iron);
            Beam(g, new Vector3(radius * 0.55f, 0, sz * 1.3f), new Vector3(0, hubY, sz * 1.3f), 0.28f, iron);
        }
        Beam(g, new Vector3(-radius * 0.55f, 0.4f, -1.3f), new Vector3(-radius * 0.55f, 0.4f, 1.3f), 0.2f, iron);
        Beam(g, new Vector3(radius * 0.55f, 0.4f, -1.3f), new Vector3(radius * 0.55f, 0.4f, 1.3f), 0.2f, iron);

        var wheel = Group("Wheel", g, new Vector3(0, hubY, 0));
        AddRotator(wheel.gameObject, Vector3.forward, 4f);
        P(PrimitiveType.Cylinder, "Hub", wheel, Vector3.zero, new Vector3(1.4f, 1.4f, 1.4f), iron, false, new Vector3(90, 0, 0));

        const int n = 32;
        var bulb = Glow(new Color(1f, 0.6f, 0.3f), 1.8f);
        var deadBulb = M("plain", new Color(0.1f, 0.09f, 0.09f), 1f, 0.5f);
        for (int i = 0; i < n; i++)
        {
            float a1 = 2f * Mathf.PI * i / n, a2 = 2f * Mathf.PI * (i + 1) / n;
            foreach (float z in new[] { -0.6f, 0.6f })
                Beam(wheel, new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0) * radius + Vector3.forward * z,
                            new Vector3(Mathf.Cos(a2), Mathf.Sin(a2), 0) * radius + Vector3.forward * z, 0.14f, iron);
            if (i % 2 == 0)
            {
                var p = new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0) * radius;
                Beam(wheel, p + Vector3.forward * -0.6f, p + Vector3.forward * 0.6f, 0.08f, iron);
                P(PrimitiveType.Sphere, "Bulb", wheel, p + new Vector3(0, 0, -0.68f), Vector3.one * 0.2f, i % 6 == 0 ? bulb : deadBulb, false);
                if (i % 4 == 0) Beam(wheel, Vector3.forward * -0.6f, p + Vector3.forward * -0.6f, 0.07f, iron);
            }
        }

        Color[] pastel = { new Color(0.8f, 0.35f, 0.45f), new Color(0.35f, 0.65f, 0.8f), new Color(0.85f, 0.75f, 0.35f), new Color(0.45f, 0.75f, 0.5f) };
        for (int i = 0; i < 12; i++)
        {
            float a = 2f * Mathf.PI * i / 12f;
            var pivot = Group("GondolaPivot", wheel, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * radius);
            AddRotator(pivot.gameObject, Vector3.forward, -4f);
            var cab = M("rust", Color.Lerp(pastel[i % 4], new Color(0.45f, 0.4f, 0.38f), 0.55f), 0.8f, 0.35f, 0.3f);
            if (i == 5) pivot.localRotation = Quaternion.Euler(0, 0, 14f);
            var cabModel = Group("CabinModel", pivot, new Vector3(0, -1.3f, 0));
            if (!Varco("ferris_gondola", cabModel, 1.2f, 0f, false, 180f))
            {
                Object.DestroyImmediate(cabModel.gameObject);
                B("Cabin", pivot, new Vector3(0, -0.85f, 0), new Vector3(1.1f, 0.85f, 1.0f), cab, false);
                B("CabinRoof", pivot, new Vector3(0, -0.35f, 0), new Vector3(1.3f, 0.1f, 1.2f), M("plain", new Color(0.25f, 0.25f, 0.3f), 1f, 0.3f), false);
                Beam(pivot, new Vector3(-0.4f, -0.35f, 0), Vector3.zero, 0.05f, iron);
                Beam(pivot, new Vector3(0.4f, -0.35f, 0), Vector3.zero, 0.05f, iron);
            }
            if (i == 3)
            {
                B("CabinWindow", pivot, new Vector3(0, -0.85f, -0.51f), new Vector3(0.7f, 0.4f, 0.02f), Glow(new Color(1f, 0.85f, 0.5f), 1.2f), false);
            }
        }

        AddLight("WheelPink", g, new Vector3(0, hubY, -6f), new Color(0.9f, 0.3f, 0.5f), 1.3f, 24f);
        AddLight("WheelBlue", g, new Vector3(3f, 1.5f, -4f), new Color(0.35f, 0.55f, 1f), 1.8f, 18f);
        var spot = AddLight("BaseSpot", g, new Vector3(-4f, 0.3f, -3f), new Color(0.6f, 0.75f, 1f), 3.5f, 28f, LightType.Spot);
        spot.spotAngle = 40f;
        spot.transform.LookAt(g.position + new Vector3(0, hubY, 0));
    }

    static void Carousel(Transform parent, Vector3 pos)
    {
        var g = Group("Carousel", parent, pos);
        var wood = M("wood", new Color(0.9f, 0.7f, 0.65f), 0.6f, 0.3f);
        var iron = M("rust", new Color(0.7f, 0.7f, 0.8f), 0.6f, 0.5f, 0.6f);
        var canopy = Glow(new Color(0.75f, 0.25f, 0.4f), 0.55f);
        var bulb = Glow(new Color(1f, 0.8f, 0.45f), 2.4f);

        var carBase = P(PrimitiveType.Cylinder, "Base", g, new Vector3(0, 0.12f, 0), new Vector3(8.8f, 0.12f, 8.8f), M("concrete", Color.white, 0.4f, 0.2f));
        // 납작한 원통에 기본 캡슐 콜라이더를 두면 높이 8.8m짜리 투명 돔이 생겨서 목마 조준(E)을 막는다 → 실제 모양(메시) 콜라이더로 교체
        Object.DestroyImmediate(carBase.GetComponent<Collider>());
        carBase.AddComponent<MeshCollider>();

        var spin = Group("Spin", g, new Vector3(0, 0.25f, 0));
        AddRotator(spin.gameObject, Vector3.up, 7f);
        P(PrimitiveType.Cylinder, "Deck", spin, new Vector3(0, 0.05f, 0), new Vector3(8f, 0.05f, 8f), wood, false);
        P(PrimitiveType.Cylinder, "Column", spin, new Vector3(0, 2f, 0), new Vector3(0.9f, 2f, 0.9f), iron, false);
        P(PrimitiveType.Cylinder, "CanopyRim", spin, new Vector3(0, 3.95f, 0), new Vector3(8.2f, 0.18f, 8.2f), M("plain", new Color(0.85f, 0.75f, 0.5f), 1f, 0.5f, 0.4f), false);
        P(PrimitiveType.Cylinder, "Canopy", spin, new Vector3(0, 4.15f, 0), new Vector3(8f, 0.1f, 8f), canopy, false);
        P(PrimitiveType.Sphere, "Dome", spin, new Vector3(0, 4.2f, 0), new Vector3(6.4f, 2.4f, 6.4f), canopy, false);
        P(PrimitiveType.Sphere, "Finial", spin, new Vector3(0, 5.5f, 0), Vector3.one * 0.35f, bulb, false);

        Color[] pastel = Palette.Colors;   // 퍼즐 3: 말 색 = 그림 색
        for (int i = 0; i < 8; i++)
        {
            float a = 2f * Mathf.PI * i / 8f;
            var h = Group("HorseUnit", spin, new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 2.6f, -a * Mathf.Rad2Deg + 90f);
            P(PrimitiveType.Cylinder, "Pole", h, new Vector3(0, 1.95f, 0), new Vector3(0.05f, 1.9f, 0.05f), iron, false);
            Horse(h, pastel[i % 4], 0.25f * Mathf.Sin(i), i % 4);
        }
        for (int i = 0; i < 28; i++)
        {
            float a = 2f * Mathf.PI * i / 28f;
            P(PrimitiveType.Sphere, "Bulb", spin, new Vector3(Mathf.Cos(a) * 3.7f, 3.8f, Mathf.Sin(a) * 3.7f), Vector3.one * 0.16f, i % 4 == 0 ? bulb : M("plain", new Color(0.1f, 0.09f, 0.09f), 1f, 0.5f), false);
        }
        AddLight("CarouselLight", g, new Vector3(0, 3.8f, 0), new Color(1f, 0.78f, 0.85f), 1.4f, 14f);   // 분홍 말이 한 덩어리로 뭉개지지 않게 약하게
    }

    // 말 모델 회전: 모델 앞면은 yaw 0°에서 +z. 90°면 앞면이 +x(회전목마 진행 방향)를 본다.
    const float HorseModelYaw = 90f;

    /// <summary>모델의 재질을 복제해서 원본 분홍색을 target 색으로 바꾼다 (원본 에셋은 건드리지 않는다).</summary>
    static int horseMatSerial;

    static void TintModel(Transform root, Color target, int index)
    {
        horseMatSerial++;
        if (index == 0) target = new Color(1f, 0.4f, 0.5f);   // 달빛 아래서 분홍이 보라로 읽혀서 더 따뜻한 분홍으로 보정
        var pink = new Color(0.85f, 0.65f, 0.72f);
        float k = 1f;
        var mult = new Color(Mathf.Min(2f, k * target.r / pink.r), Mathf.Min(2f, k * target.g / pink.g), Mathf.Min(2f, k * target.b / pink.b), 1f);
        System.IO.Directory.CreateDirectory("Assets/Materials/Varco");
        int n = 0;
        foreach (var r in root.GetComponentsInChildren<Renderer>())
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null) continue;
                var copy = new Material(mats[i]);
                string prop = copy.HasProperty("baseColorFactor") ? "baseColorFactor" : copy.HasProperty("_BaseColor") ? "_BaseColor" : copy.HasProperty("_Color") ? "_Color" : null;
                if (prop != null) copy.SetColor(prop, mult);
                // 같은 색 번호의 말이 2마리씩 있으므로 말마다 고유한 파일명을 쓴다 (겹치면 앞 말의 재질이 사라져 자홍색으로 보인다)
                string path = $"Assets/Materials/Varco/horse{index}_{horseMatSerial}_{n++}.mat";
                AssetDatabase.CreateAsset(copy, path);
                mats[i] = copy;
            }
            r.sharedMaterials = mats;
        }
    }

    static void Horse(Transform parent, Color color, float bob, int colorIndex)
    {
        var m = M("plain", color, 1f, 0.4f, 0.1f);
        var g = Group("Horse", parent, new Vector3(0, 0.35f + bob, 0));
        var bodyObj = P(PrimitiveType.Capsule, "Body", g, new Vector3(0, 0.9f, 0), new Vector3(0.38f, 0.45f, 0.38f), m, true, new Vector3(90, 0, 0));
        bodyObj.GetComponent<CapsuleCollider>().radius = 1.1f;   // 누르기 쉽게 약간 크게
        var seat = bodyObj.AddComponent<HorseSeat>();
        seat.ColorIndex = colorIndex;
        SetPrompt(seat, "목마 만지기");
        // VARCO 모델 사용: 상호작용용 충돌체만 남기고, 모델 몸체 색을 퍼즐 색(color)으로 바꿔 입힌다
        var visual = Group("HorseModel", g, Vector3.zero);
        if (Varco("carousel_horse", visual, 1.9f, 0f, false, HorseModelYaw))
        {
            var mf0 = bodyObj.GetComponent<MeshFilter>();
            Object.DestroyImmediate(bodyObj.GetComponent<MeshRenderer>());
            if (mf0 != null) Object.DestroyImmediate(mf0);
            TintModel(visual, color, colorIndex);
            return;
        }
        Object.DestroyImmediate(visual.gameObject);
        P(PrimitiveType.Capsule, "Neck", g, new Vector3(0, 1.3f, 0.42f), new Vector3(0.2f, 0.3f, 0.2f), m, false, new Vector3(35, 0, 0));
        P(PrimitiveType.Sphere, "Head", g, new Vector3(0, 1.5f, 0.62f), new Vector3(0.2f, 0.22f, 0.36f), m, false, new Vector3(20, 0, 0));
        for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
                P(PrimitiveType.Cylinder, "Leg", g, new Vector3(0.12f * sx, 0.5f, 0.28f * sz), new Vector3(0.07f, 0.3f, 0.07f), m, false);
        P(PrimitiveType.Capsule, "Tail", g, new Vector3(0, 0.95f, -0.5f), new Vector3(0.08f, 0.28f, 0.08f), M("plain", color * 0.6f, 1f, 0.3f), false, new Vector3(-30, 0, 0));
    }

    static void EntranceArch(Transform parent, Vector3 pos)
    {
        var g = Group("EntranceArch", parent, pos);
        var stone = M("concrete", new Color(1f, 1f, 1.05f), 0.4f, 0.2f);
        var red = M("plain", new Color(0.65f, 0.15f, 0.18f), 1f, 0.2f);
        B("PillarL", g, new Vector3(-4.2f, 2.9f, 0), new Vector3(1f, 5.8f, 1f), stone);
        B("PillarR", g, new Vector3(4.2f, 2.9f, 0), new Vector3(1f, 5.8f, 1f), stone);
        B("Beam", g, new Vector3(0, 6.0f, 0), new Vector3(9.4f, 1.3f, 0.9f), red, false);
        B("BeamTrim", g, new Vector3(0, 6.75f, 0), new Vector3(9.8f, 0.2f, 1.1f), stone, false);
        Label("DREAMLAND", g, new Vector3(0, 6.0f, -0.5f), 0.22f, new Color(2.4f, 1.9f, 1.0f));
        for (int i = 0; i < 18; i++)
            P(PrimitiveType.Sphere, "Bulb", g, new Vector3(-4.2f + i * 0.5f, 5.28f, -0.5f), Vector3.one * 0.16f, Glow(new Color(1f, 0.7f, 0.3f), 2.6f), false);
        AddLight("ArchLight", g, new Vector3(0, 5f, -3f), new Color(1f, 0.75f, 0.4f), 2.2f, 14f);
    }

    static GameObject IronGate(string name, Transform parent, Vector3 pos, string sign)
    {
        var g = Group(name, parent, pos);
        var col = g.gameObject.AddComponent<BoxCollider>();
        col.center = new Vector3(0, 1.5f, 0);
        col.size = new Vector3(6f, 3f, 0.3f);

        var iron = M("rust", new Color(0.55f, 0.5f, 0.55f), 0.7f, 0.45f, 0.6f);
        for (int i = 0; i <= 12; i++)
            B("Bar", g, new Vector3(-3f + i * 0.5f, 1.5f, 0), new Vector3(0.1f, 3f, 0.1f), iron, false);
        B("RailTop", g, new Vector3(0, 2.8f, 0), new Vector3(6f, 0.12f, 0.12f), iron, false);
        B("RailMid", g, new Vector3(0, 1.5f, 0), new Vector3(6f, 0.12f, 0.12f), iron, false);
        B("RailLow", g, new Vector3(0, 0.3f, 0), new Vector3(6f, 0.12f, 0.12f), iron, false);
        B("Chain", g, new Vector3(0, 1.0f, -0.1f), new Vector3(6f, 0.06f, 0.06f), M("rust", new Color(0.8f, 0.6f, 0.4f), 1f, 0.5f, 0.7f), false, new Vector3(0, 0, 4));
        B("SignBoard", g, new Vector3(0, 1.8f, -0.12f), new Vector3(1.6f, 0.5f, 0.04f), M("plain", new Color(0.55f, 0.1f, 0.1f), 1f, 0.3f, 0f, new Color(0.25f, 0.02f, 0.02f)), false);
        Label(sign, g, new Vector3(0, 1.8f, -0.15f), 0.07f, new Color(1f, 0.85f, 0.8f));
        return g.gameObject;
    }

    // ───────────────────────── 공원 소품 ─────────────────────────
    static void LampPost(Transform parent, Vector3 pos, float instability)
    {
        var g = Group("LampPost", parent, pos);
        if (Varco("lamppost", g, 5.1f, 0f, false, 180f))
        {
            var ml = AddLight("LampLight", g, new Vector3(0, 4.5f, 0), new Color(1f, 0.8f, 0.5f), 1.7f, 14f);
            AddFlicker(g.gameObject, ml, null, Color.white, instability);   // 모델 램프는 불빛만 깜빡인다
            return;
        }
        var iron = M("rust", new Color(0.3f, 0.32f, 0.36f), 0.6f, 0.5f, 0.6f);
        var warm = new Color(1f, 0.8f, 0.5f);
        P(PrimitiveType.Cylinder, "Pole", g, new Vector3(0, 2.3f, 0), new Vector3(0.14f, 2.3f, 0.14f), iron);
        P(PrimitiveType.Cylinder, "Base", g, new Vector3(0, 0.2f, 0), new Vector3(0.4f, 0.2f, 0.4f), iron, false);
        var head = P(PrimitiveType.Sphere, "Lamp", g, new Vector3(0, 4.75f, 0), Vector3.one * 0.5f, Glow(warm, 2.4f), false);
        P(PrimitiveType.Cylinder, "Cap", g, new Vector3(0, 5.05f, 0), new Vector3(0.6f, 0.04f, 0.6f), iron, false);
        var l = AddLight("LampLight", g, new Vector3(0, 4.5f, 0), warm, 1.7f, 14f);
        AddFlicker(head, l, head.GetComponent<Renderer>(), warm * 2.4f, instability);
    }

    static void ParkBench(Transform parent, Vector3 pos, float yaw)
    {
        var g = Group("Bench", parent, pos, yaw);
        if (Varco("bench", g, 0.95f, 0f, true, 0f)) return;   // 앞(앉는 쪽)이 +z, 등받이가 -z
        var wood = M("wood", new Color(0.8f, 0.65f, 0.5f), 0.7f, 0.2f);
        var iron = M("rust", new Color(0.3f, 0.32f, 0.36f), 0.6f, 0.5f, 0.6f);
        B("Seat", g, new Vector3(0, 0.45f, 0), new Vector3(1.8f, 0.07f, 0.5f), wood);
        B("Back", g, new Vector3(0, 0.8f, -0.22f), new Vector3(1.8f, 0.4f, 0.05f), wood, false, new Vector3(-10f, 0, 0));
        B("LegL", g, new Vector3(-0.8f, 0.22f, 0), new Vector3(0.07f, 0.44f, 0.45f), iron, false);
        B("LegR", g, new Vector3(0.8f, 0.22f, 0), new Vector3(0.07f, 0.44f, 0.45f), iron, false);
    }

    static void TrashCan(Transform parent, Vector3 pos)
    {
        var tg = Group("TrashCan", parent, pos);
        if (Varco("trash_can", tg, 1.0f, 0f, true, 180f)) return;
        Object.DestroyImmediate(tg.gameObject);
        var iron = M("rust", new Color(0.4f, 0.45f, 0.42f), 0.6f, 0.4f, 0.5f);
        P(PrimitiveType.Cylinder, "TrashCan", parent, pos + new Vector3(0, 0.45f, 0), new Vector3(0.55f, 0.45f, 0.55f), iron);
        P(PrimitiveType.Cylinder, "TrashLid", parent, pos + new Vector3(0, 0.92f, 0), new Vector3(0.6f, 0.03f, 0.6f), iron, false);
    }

    const float PopcornModelYaw = 0f;

    static void PopcornCart(Transform parent, Vector3 pos, float yaw)
    {
        var g = Group("PopcornCart", parent, pos, yaw);
        if (Varco("popcorn_cart", g, 2.4f, 0f, true, PopcornModelYaw)) return;   // 앞면(POPCORN 간판)이 그룹 +z
        var plank = M("plank", Color.white, 0.5f, 0.1f);
        var red = M("plain", new Color(0.65f, 0.15f, 0.18f), 1f, 0.2f);
        var cream = M("plain", new Color(0.85f, 0.8f, 0.65f), 1f, 0.1f);
        B("Box", g, new Vector3(0, 0.75f, 0), new Vector3(1.4f, 1.0f, 0.9f), plank);
        B("Glass", g, new Vector3(0, 1.6f, 0), new Vector3(1.3f, 0.7f, 0.8f), M("plain", new Color(0.7f, 0.8f, 0.9f), 1f, 0.9f, 0f, new Color(0.05f, 0.05f, 0.03f)), false);
        for (int i = 0; i < 6; i++)
            B("Awning", g, new Vector3(-0.75f + i * 0.3f, 2.2f, 0), new Vector3(0.3f, 0.05f, 1.1f), i % 2 == 0 ? red : cream, false);
        for (int s = -1; s <= 1; s += 2)
            P(PrimitiveType.Cylinder, "Wheel", g, new Vector3(0.5f * s, 0.25f, 0.5f), new Vector3(0.5f, 0.04f, 0.5f), M("plain", new Color(0.05f, 0.05f, 0.05f), 1f, 0.3f), false, new Vector3(0, 0, 90));
    }

    static void Balloons(Transform parent, Vector3 pos)
    {
        var g = Group("Balloons", parent, pos);
        if (Varco("balloons", g, 2.6f, 0f, false, 180f)) return;
        Color[] c = { new Color(0.9f, 0.3f, 0.35f), new Color(0.3f, 0.6f, 0.9f), new Color(0.95f, 0.8f, 0.3f), new Color(0.5f, 0.85f, 0.5f) };
        var rng = new System.Random(21);
        for (int i = 0; i < 5; i++)
        {
            var top = new Vector3(Rand(rng, -0.5f, 0.5f), Rand(rng, 1.6f, 2.4f), Rand(rng, -0.4f, 0.4f));
            P(PrimitiveType.Sphere, "Balloon", g, top, new Vector3(0.45f, 0.55f, 0.45f), M("plain", c[i % 4], 1f, 0.8f, 0f, c[i % 4] * 0.08f), false);
            Beam(g, Vector3.zero, top - new Vector3(0, 0.28f, 0), 0.01f, M("plain", new Color(0.8f, 0.8f, 0.8f)));
        }
    }

    static void Tree(Transform parent, Vector3 pos, float height)
    {
        var g = Group("Tree", parent, pos);
        if (Varco("tree", g, height, 0f, false, 180f))
        {
            var cc = g.gameObject.AddComponent<CapsuleCollider>();   // 줄기만 막는다
            cc.center = new Vector3(0, height * 0.35f, 0); cc.radius = 0.35f; cc.height = height * 0.7f;
            return;
        }
        var bark = M("wood", new Color(0.35f, 0.28f, 0.22f), 0.5f, 0.05f);
        var leaves = M("grass", new Color(0.45f, 0.6f, 0.5f), 0.4f, 0.05f);
        P(PrimitiveType.Cylinder, "Trunk", g, new Vector3(0, height * 0.35f, 0), new Vector3(0.6f, height * 0.35f, 0.6f), bark);
        P(PrimitiveType.Sphere, "Crown1", g, new Vector3(0, height * 0.75f, 0), Vector3.one * (height * 0.55f), leaves, false);
        P(PrimitiveType.Sphere, "Crown2", g, new Vector3(height * 0.15f, height * 0.62f, height * 0.08f), Vector3.one * (height * 0.4f), leaves, false);
        P(PrimitiveType.Sphere, "Crown3", g, new Vector3(-height * 0.14f, height * 0.66f, -height * 0.1f), Vector3.one * (height * 0.42f), leaves, false);
    }

    static void StringLights(Transform parent, Vector3 a, Vector3 b, int count, float sag)
    {
        Color[] c = { new Color(1f, 0.75f, 0.35f), new Color(1f, 0.45f, 0.5f), new Color(0.5f, 0.8f, 1f), new Color(0.6f, 1f, 0.6f) };
        var g = Group("StringLights", parent, Vector3.zero);
        var wire = M("plain", new Color(0.05f, 0.05f, 0.05f), 1f, 0.2f);
        Vector3 prev = a;
        for (int i = 1; i <= count; i++)
        {
            float t = i / (float)count;
            var p = Vector3.Lerp(a, b, t) + Vector3.down * (sag * 4f * t * (1f - t));
            Beam(g, prev, p, 0.02f, wire);
            if (i < count)
            {
                bool dead = (i * 7 + count) % 5 != 0;   // 대부분 꺼진 전구
                var bm = dead ? M("plain", new Color(0.08f, 0.08f, 0.09f), 1f, 0.5f) : Glow(c[i % 4], 1.6f);
                var bo = P(PrimitiveType.Sphere, "Bulb", g, p + Vector3.down * 0.1f, Vector3.one * 0.13f, bm, false);
                if (!dead && i % 2 == 0) AddPulse(bo, c[i % 4], 0.15f, 2.5f + i * 0.3f, 1.6f);
            }
            prev = p;
        }
    }

    static GameObject Beam(Transform parent, Vector3 a, Vector3 b, float thickness, Material mat, bool collider = false)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "Beam";
        go.transform.SetParent(parent, false);
        var d = b - a;
        go.transform.localPosition = (a + b) * 0.5f;
        var up = Mathf.Abs(Vector3.Dot(d.normalized, Vector3.up)) > 0.99f ? Vector3.right : Vector3.up;
        go.transform.localRotation = Quaternion.LookRotation(d.normalized, up);
        go.transform.localScale = new Vector3(thickness, thickness, d.magnitude);
        go.GetComponent<Renderer>().sharedMaterial = mat;
        if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static void FenceLine(Transform parent, string name, Vector3 a, Vector3 b)
    {
        var g = Group(name, parent, Vector3.zero);
        var plank = M("plank", Color.white, 0.5f, 0.1f);
        var post = M("wood", new Color(0.45f, 0.35f, 0.3f), 0.6f, 0.1f);
        var d = b - a;
        float len = d.magnitude;
        var mid = (a + b) * 0.5f;
        bool alongX = Mathf.Abs(d.x) > Mathf.Abs(d.z);
        B("Planks", g, mid + Vector3.up * 1.5f, alongX ? new Vector3(len, 3f, 0.2f) : new Vector3(0.2f, 3f, len), plank);
        int posts = Mathf.Max(2, Mathf.RoundToInt(len / 4f) + 1);
        for (int i = 0; i < posts; i++)
        {
            var p = Vector3.Lerp(a, b, i / (float)(posts - 1)) + Vector3.up * 1.65f;
            B("Post", g, p, new Vector3(0.35f, 3.3f, 0.35f), post, false);
        }
    }

    static void BuildFog(Transform parent, Vector3 localPos, Vector3 box)
    {
        var go = new GameObject("GroundMist");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.startLifetime = 22f;
        main.startSpeed = 0.15f;
        main.startSize = new ParticleSystem.MinMaxCurve(4f, 9f);
        main.startColor = new Color(0.35f, 0.42f, 0.6f, 0.05f);
        main.maxParticles = 140;
        main.prewarm = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = ps.emission;
        emission.rateOverTime = 7f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = box;
        var rot = ps.rotationOverLifetime;
        rot.enabled = true;
        rot.z = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);

        var r = go.GetComponent<ParticleSystemRenderer>();
        var mat = new Material(Shader.Find("Legacy Shaders/Particles/Additive"));
        mat.SetTexture("_MainTex", TextureGen.Get("softdot"));
        r.sharedMaterial = mat;
    }
}
