using UnityEngine;

// 퍼즐 4 (금고: 병원 처방전 + 공원 점수판) / 퍼즐 5 (병원 옥상 제어반 레버 ↔ 공원 관제 패널) 소품
public static partial class DreamlandSetup
{
    static GameObject NoteBoard(Transform parent, string name, Vector3 pos, Vector3 size, Color tint, int part, bool decoy, string prompt)
    {
        var board = B(name, parent, pos, size, M("plain", tint, 1f, 0.1f));
        var sn = board.AddComponent<SafeNote>();
        sn.part = part;
        sn.decoy = decoy;
        SetPrompt(sn, prompt);
        return board;
    }

    // ───────────────────────── 병원 쪽 ─────────────────────────
    static void BuildPuzzle45Hospital(Transform root)
    {
        float F = Floor2;
        var g = Group("P45_Hospital", root, Vector3.zero);
        var dark = M("plain", new Color(0.08f, 0.08f, 0.09f), 1f, 0.5f, 0.5f);
        var steel = M("rust", new Color(0.45f, 0.5f, 0.5f), 0.6f, 0.5f, 0.6f);

        // 처방전 (2층 병동): 진짜는 동쪽 벽, 낡은 가짜는 서쪽 벽
        var rx = NoteBoard(g, "Prescription", new Vector3(5.76f, F + 1.4f, 19.3f), new Vector3(0.06f, 0.4f, 0.3f),
                           new Color(0.95f, 0.93f, 0.85f), 0, false, "처방전 읽기");
        Sparkle(rx.transform, new Vector3(-0.2f, 0, 0), new Color(0.7f, 1f, 0.8f, 0.9f), 0.3f);
        GateClue(rx.transform, "ward2f", true, 3);
        var rxOld = NoteBoard(g, "PrescriptionOld", new Vector3(-5.76f, F + 1.7f, 19.0f), new Vector3(0.06f, 0.4f, 0.3f),
                              new Color(0.72f, 0.62f, 0.4f), 0, true, "낡은 처방전 읽기");
        GateClue(rxOld.transform, "ward2f", true, 3);

        // 약제 금고 (2층 복도 동쪽 벽)
        var safe = Group("Safe", g, new Vector3(5.3f, F, 35f));
        var body = B("Body", safe, new Vector3(0, 0.5f, 0), new Vector3(1.0f, 1.0f, 1.1f), steel);
        B("Front", safe, new Vector3(-0.51f, 0.5f, 0), new Vector3(0.05f, 0.82f, 0.92f), dark, false);
        P(PrimitiveType.Cylinder, "Dial", safe, new Vector3(-0.56f, 0.55f, 0), new Vector3(0.28f, 0.03f, 0.28f), steel, false, new Vector3(0, 0, 90));
        var led = B("Led", safe, new Vector3(-0.55f, 0.82f, 0.25f), new Vector3(0.03f, 0.08f, 0.08f), Glow(new Color(1f, 0.15f, 0.1f), 3f), false);
        AddPulse(led, new Color(1f, 0.2f, 0.1f), 0.3f, 1.6f, 2f);
        var sl = body.AddComponent<SafeLock>();
        SetPrompt(sl, "금고 열기");
        Label("SAFE", safe, new Vector3(-0.56f, 0.25f, 0), 0.03f, new Color(0.8f, 0.85f, 0.8f), new Vector3(0, 90, 0));
        AddLight("SafeGlow", safe, new Vector3(-1.2f, 1.6f, 0), new Color(1f, 0.6f, 0.45f), 1.4f, 4f);
        Sparkle(safe, new Vector3(-0.6f, 0.6f, 0), new Color(1f, 0.8f, 0.6f, 0.9f), 0.5f);
        SwapVisual(safe, "safe", 1.0f, 0f, 270f);   // 보정: 앞면(문·다이얼)이 -x를 보게
        GateClue(safe, "hall2f", true, 3);

        // 옥상 제어반 (2층 복도 북쪽 벽, 금고가 열리면 전원이 들어온다)
        var panel = Group("RoofPanel", g, new Vector3(2.9f, F + 1.35f, 37.74f));
        B("Back", panel, Vector3.zero, new Vector3(3.0f, 1.5f, 0.08f), dark);
        for (int k = 0; k < 3; k++)
        {
            float x = -0.9f + k * 0.9f;
            var pivot = Group("Lever" + k, panel, new Vector3(x, -0.15f, -0.08f));
            pivot.localEulerAngles = new Vector3(40f, 0, 0);
            var rod = B("Rod", pivot, new Vector3(0, 0.25f, 0), new Vector3(0.07f, 0.5f, 0.07f), steel);
            P(PrimitiveType.Sphere, "Knob", pivot, new Vector3(0, 0.52f, 0), Vector3.one * 0.15f,
              M("plain", PuzzleData.LeverColors[k] * 0.8f, 1f, 0.5f), false);
            var ls = rod.AddComponent<LeverSwitch>();
            ls.index = k;
            ls.handle = pivot;
            SetPrompt(ls, PuzzleData.LeverNames[k] + " 레버");
            B("Base", panel, new Vector3(x, -0.15f, -0.05f), new Vector3(0.28f, 0.2f, 0.05f), steel, false);
        }
        var lamps = new Renderer[3];
        for (int k = 0; k < 3; k++)
            lamps[k] = P(PrimitiveType.Sphere, "Lamp" + k, panel, new Vector3(-0.9f + k * 0.9f, 0.55f, -0.07f), Vector3.one * 0.2f,
                         M("plain", PuzzleData.LeverColors[k], 1f, 0.6f, 0f, PuzzleData.LeverColors[k] * 0.1f), false).GetComponent<Renderer>();
        var echo = panel.gameObject.AddComponent<SignalLamps>();
        echo.mode = SignalLamps.Mode.Echo;
        echo.lamps = lamps;
        var send = P(PrimitiveType.Cylinder, "SendButton", panel, new Vector3(0, -0.58f, -0.07f), new Vector3(0.3f, 0.04f, 0.3f),
                     M("plain", new Color(0.8f, 0.1f, 0.1f), 1f, 0.5f, 0f, new Color(0.6f, 0.05f, 0.05f)), true, new Vector3(90, 0, 0));
        SetPrompt(send.AddComponent<SendButton>(), "신호 보내기");
        Label("ROOF CTRL", panel, new Vector3(0, 0.7f, -0.06f), 0.03f, new Color(0.8f, 0.85f, 0.8f), Vector3.zero);
        AddLight("PanelGlow", panel, new Vector3(0, 0.2f, -1.2f), new Color(0.6f, 0.8f, 1f), 1.6f, 4.5f);
        GateClue(panel, "hall2f", true, 4);
    }

    // ───────────────────────── 공원 쪽 ─────────────────────────
    static void BuildPuzzle45Park(Transform root)
    {
        var g = Group("P45_Park", root, Vector3.zero);
        var plank = M("plank", Color.white, 0.5f, 0.1f);
        var dark = M("plain", new Color(0.08f, 0.08f, 0.09f), 1f, 0.5f, 0.5f);

        // 점수판 (분수 광장): 이번 주(진짜)와 지난주(함정)
        var real = Group("ScoreBoard", g, new Vector3(-10.5f, 0, 36f), 270f);
        B("Post", real, new Vector3(0, 0.7f, 0.0f), new Vector3(0.12f, 1.4f, 0.12f), plank);
        var rb = NoteBoard(real, "Board", new Vector3(0, 1.5f, -0.04f), new Vector3(1.4f, 0.8f, 0.07f), new Color(0.85f, 0.82f, 0.7f), 1, false, "점수판 읽기");
        Label("HI-SCORE", real, new Vector3(0, 1.82f, -0.1f), 0.025f, new Color(0.45f, 0.1f, 0.2f), Vector3.zero);
        Sparkle(real, new Vector3(0, 1.5f, -0.4f), new Color(1f, 0.9f, 0.6f, 0.9f), 0.5f);
        AddLight("ScoreGlow", real, new Vector3(0, 2.1f, -1.2f), new Color(1f, 0.85f, 0.6f), 1.4f, 4f);
        GateClue(real, "plaza", true, 3);

        var old = Group("ScoreBoardOld", g, new Vector3(10.5f, 0, 24f), 90f);
        B("Post", old, new Vector3(0, 0.7f, 0), new Vector3(0.12f, 1.4f, 0.12f), plank);
        NoteBoard(old, "Board", new Vector3(0, 1.5f, -0.04f), new Vector3(1.4f, 0.8f, 0.07f), new Color(0.6f, 0.55f, 0.42f), 1, true, "낡은 점수판 읽기");
        Label("LAST WEEK", old, new Vector3(0, 1.82f, -0.1f), 0.022f, new Color(0.35f, 0.2f, 0.15f), Vector3.zero);
        GateClue(old, "plaza", true, 3);

        // 관람차 관제 부스 (회전목마 광장)
        var booth = Group("FerrisBooth", g, new Vector3(7.5f, 0, 48.5f));
        B("Body", booth, new Vector3(0, 0.55f, 0), new Vector3(1.8f, 1.1f, 0.9f), plank);
        Label("CONTROL", booth, new Vector3(0, 0.75f, -0.46f), 0.035f, new Color(1f, 0.85f, 0.5f), Vector3.zero);
        B("MastL", booth, new Vector3(-0.8f, 1.6f, -0.3f), new Vector3(0.08f, 1.0f, 0.08f), dark, false);
        B("MastR", booth, new Vector3(0.8f, 1.6f, -0.3f), new Vector3(0.08f, 1.0f, 0.08f), dark, false);
        B("Bar", booth, new Vector3(0, 2.1f, -0.3f), new Vector3(1.7f, 0.1f, 0.1f), dark, false);
        var lamps = new Renderer[3];
        for (int k = 0; k < 3; k++)
            lamps[k] = P(PrimitiveType.Sphere, "Lamp" + k, booth, new Vector3(-0.5f + k * 0.5f, 2.35f, -0.3f), Vector3.one * 0.26f,
                         M("plain", PuzzleData.LeverColors[k], 1f, 0.6f, 0f, PuzzleData.LeverColors[k] * 0.1f), false).GetComponent<Renderer>();
        var echo = booth.gameObject.AddComponent<SignalLamps>();
        echo.mode = SignalLamps.Mode.Echo;
        echo.lamps = lamps;

        var clue = Group("ConsoleClue", booth, Vector3.zero);
        var console = B("Console", clue, new Vector3(0, 1.3f, -0.42f), new Vector3(1.4f, 0.45f, 0.1f),
                        M("plain", new Color(0.2f, 0.22f, 0.25f), 1f, 0.5f, 0.3f, new Color(0.05f, 0.12f, 0.08f)));
        SetPrompt(console.AddComponent<SignalPanel>(), "관제 패널 읽기");
        AddLight("ConsoleGlow", clue, new Vector3(0, 1.6f, -1.3f), new Color(0.6f, 1f, 0.8f), 1.5f, 4.5f);
        Sparkle(clue, new Vector3(0, 1.3f, -0.7f), new Color(0.7f, 1f, 0.8f, 0.9f), 0.45f);
        GateClue(clue, "court", true, 4);
    }
}
