using System;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

/// <summary>
/// 접속 메뉴, 역할·목표 표시, 상호작용 프롬프트, 메모/입력 패널, 토스트를 IMGUI로 그린다.
/// 모든 좌표는 1280x720 기준이며 실제 해상도에 맞춰 비례 확대된다.
/// </summary>
public class GameHUD : MonoBehaviour
{
    public static GameHUD Instance { get; private set; }

    enum Mode { None, Note, Input }

    public string Prompt = string.Empty;

    const float W = 1280f, H = 720f;

    string ip = "127.0.0.1";
    string port = "7777";
    string toast = string.Empty;
    float toastStart, toastUntil;

    Mode mode = Mode.None;
    string modalTitle = string.Empty;
    string modalText = string.Empty;
    string inputBuffer = string.Empty;
    Action<string> onSubmit;

    Texture2D white;
    GUIStyle sLabel, sCenter, sTitle, sSub, sPaper, sPaperTitle, sKey, sField, sButton, sSmall;
    bool stylesReady;

    // 색상 팔레트
    static readonly Color Ink = new Color(0.04f, 0.05f, 0.08f, 0.88f);
    static readonly Color InkLight = new Color(0.12f, 0.14f, 0.2f, 0.92f);
    static readonly Color Line = new Color(0.55f, 0.65f, 0.9f, 0.55f);
    static readonly Color Accent = new Color(1f, 0.72f, 0.3f, 1f);
    static readonly Color Paper = new Color(0.9f, 0.85f, 0.7f, 0.98f);
    static readonly Color Hospital = new Color(0.45f, 0.9f, 0.75f, 1f);
    static readonly Color Park = new Color(1f, 0.55f, 0.7f, 1f);

    public bool ModalOpen => mode != Mode.None || EndingActive;

    /// <summary>두 사람이 함께 탈출한 뒤 엔딩 화면이 떠 있는지.</summary>
    public bool EndingActive => PuzzleManager.Instance != null && PuzzleManager.Instance.Ready &&
                                PuzzleManager.Instance.EndingStage.Value >= 3;
    float endingStart = -1f;

    void Awake()
    {
        Instance = this;
        Application.runInBackground = true;   // 같은 PC에서 창 2개로 테스트할 때 필수
        QualitySettings.pixelLightCount = 8;  // 방마다 조명이 많아서 기본(4)보다 늘린다
    }

    // ───────────── 공개 API ─────────────
    public void ShowToast(string message, float seconds = 3f)
    {
        toast = message;
        toastStart = Time.time;
        toastUntil = Time.time + seconds;
    }

    public void ShowNote(string text)
    {
        mode = Mode.Note;
        modalText = text;
        noteColors = null;
        if (text.StartsWith("[ 입원 환자 명부")) Seen.Add("records");
        if (text.StartsWith("[ 찢어진 자유이용권")) Seen.Add("ticket");
    }

    Color[] noteColors;

    /// <summary>색 네모가 그려진 메모 (그림 단서). 색 이름은 일부러 쓰지 않는다.</summary>
    public void ShowColors(string text, Color[] colors)
    {
        ShowNote(text);
        noteColors = colors;
        if (text.Contains("'하나'")) Seen.Add("hana");
    }

    /// <summary>플레이어가 읽은 단서 이름 (목표 문구가 진행에 따라 바뀐다).</summary>
    public readonly System.Collections.Generic.HashSet<string> Seen = new System.Collections.Generic.HashSet<string>();

    public void ShowInput(string title, Action<string> submit)
    {
        mode = Mode.Input;
        modalTitle = title;
        inputBuffer = string.Empty;
        onSubmit = submit;
    }

    public void CloseModal()
    {
        mode = Mode.None;
        onSubmit = null;
    }

    void Update()
    {
        var nm = NetworkManager.Singleton;
        bool inGame = nm != null && nm.IsListening && (nm.IsHost || nm.IsConnectedClient);

        if (ModalOpen && Input.GetKeyDown(KeyCode.Escape)) CloseModal();

        bool locked = inGame && !ModalOpen;
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    // ───────────── 스타일 ─────────────
    void InitStyles()
    {
        if (stylesReady) return;
        stylesReady = true;

        white = new Texture2D(1, 1);
        white.SetPixel(0, 0, Color.white);
        white.Apply();

        sLabel = new GUIStyle(GUI.skin.label) { fontSize = 20, alignment = TextAnchor.MiddleLeft, wordWrap = true };
        sLabel.normal.textColor = new Color(0.92f, 0.94f, 1f);
        sCenter = new GUIStyle(sLabel) { alignment = TextAnchor.MiddleCenter };
        sSmall = new GUIStyle(sLabel) { fontSize = 15 };
        sSmall.normal.textColor = new Color(0.7f, 0.75f, 0.9f);
        sTitle = new GUIStyle(sLabel) { fontSize = 64, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        sTitle.normal.textColor = Accent;
        sSub = new GUIStyle(sLabel) { fontSize = 20, alignment = TextAnchor.MiddleCenter };
        sSub.normal.textColor = new Color(0.65f, 0.72f, 0.95f);

        sPaper = new GUIStyle(sLabel) { fontSize = 26, alignment = TextAnchor.UpperLeft };
        sPaper.normal.textColor = new Color(0.16f, 0.1f, 0.06f);
        sPaperTitle = new GUIStyle(sPaper) { fontSize = 30, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };

        sKey = new GUIStyle(sLabel) { fontSize = 22, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        sKey.normal.textColor = new Color(0.08f, 0.08f, 0.1f);

        sField = new GUIStyle(GUI.skin.textField) { fontSize = 32, alignment = TextAnchor.MiddleCenter };
        sField.normal.textColor = Color.white;
        sField.focused.textColor = Color.white;
        sField.normal.background = null;
        sField.focused.background = null;
        sField.hover.background = null;
        sField.active.background = null;
        sField.hover.textColor = Color.white;
        sField.active.textColor = Color.white;

        sButton = new GUIStyle(GUI.skin.button) { fontSize = 22, fontStyle = FontStyle.Bold };
    }

    void Fill(Rect r, Color c)
    {
        var old = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, white);
        GUI.color = old;
    }

    void Panel(Rect r, Color bg, Color border, float bw = 2f)
    {
        Fill(new Rect(r.x - bw, r.y - bw, r.width + bw * 2, r.height + bw * 2), border);
        Fill(r, bg);
    }

    bool PrimaryButton(Rect r, string text)
    {
        bool hover = r.Contains(Event.current.mousePosition);
        Panel(r, hover ? Accent : new Color(0.85f, 0.6f, 0.2f, 1f), new Color(1f, 0.85f, 0.5f, 1f), 2f);
        var st = new GUIStyle(sButton);
        st.normal.background = null; st.hover.background = null; st.active.background = null;
        st.normal.textColor = new Color(0.1f, 0.06f, 0.02f); st.hover.textColor = st.normal.textColor; st.active.textColor = st.normal.textColor;
        return GUI.Button(r, text, st);
    }

    // ───────────── 그리기 ─────────────
    void OnGUI()
    {
        InitStyles();
        var nm = NetworkManager.Singleton;
        if (nm == null) return;

        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(Screen.width / W, Screen.height / H, 1f));

        if (!nm.IsListening) { DrawMenu(nm); return; }
        if (nm.IsClient && !nm.IsHost && !nm.IsConnectedClient) { DrawConnecting(nm); return; }

        // 호스트가 상대를 기다리는 동안 입력해 줄 주소를 보여 준다
        if (nm.IsHost && nm.ConnectedClientsIds.Count < 2)
            GUI.Label(new Rect(0, H - 40, W, 30), "상대 접속 대기 중  ·  내 IP: " + LocalIps() + "  ·  포트 " + port, sSmall);

        if (PlayerController.LocalSpawned) { DrawObjective(); DrawZoneChip(); }
        if (!ModalOpen) DrawCrosshairAndPrompt();
        DrawToast();

        if (EndingActive) { DrawEnding(nm); return; }
        if (mode != Mode.None) Fill(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.55f));
        if (mode == Mode.Note) DrawNote();
        else if (mode == Mode.Input) DrawInput();
    }

    string Objective()
    {
        var pm = PuzzleManager.Instance;
        if (pm == null || !pm.Ready) return string.Empty;
        bool hospital = PlayerController.LocalRole == PlayerController.Role.Hospital;

        if (!pm.RadioConnected.Value)
            return hospital ? "게시판의 무전 주파수를 확인해 상대에게 알려주자."
                            : "무전기에 맞는 주파수를 입력해 병원과 연결하자.";
        if (!pm.Puzzle2Solved.Value)
        {
            if (hospital)
            {
                if (!Seen.Contains("parkmap")) return "불이 들어온 벽의 안내도와 메모를 읽고, 상대에게 전하자.";
                if (!Seen.Contains("records")) return "상대가 말해 주는 병원 안내를 듣고, 환자 명부가 있는 곳을 찾아가자.";
                return "상대가 알려주는 환자 번호의 병실을 찾아, 병동 문 자물쇠에 입력하자.";
            }
            if (!Seen.Contains("hospmap")) return "불이 들어온 매표소 앞 안내판을 읽고, 병원에 전하자.";
            if (!Seen.Contains("ticket")) return "병원이 전해 주는 힌트를 듣고, 단서가 있을 만한 곳을 찾아가자.";
            return "찾아낸 번호를 병원 쪽에 무전으로 알려주자.";
        }
        if (!pm.Puzzle3Solved.Value)
        {
            if (hospital)
                return Seen.Contains("hana") ? "그림 속 색의 순서를 상대에게 정확히 설명해 주자."
                                             : "계단으로 2층에 올라가 병동의 그림을 찾자. 누구의 그림인지가 중요하다.";
            return Seen.Contains("plaque") ? "병원이 알려주는 색의 순서대로 목마를 눌러 보자."
                                           : "열린 문 너머, 회전목마 광장의 안내문을 읽고 병원에 전하자.";
        }
        if (!pm.Puzzle4Solved.Value)
        {
            if (hospital)
                return Seen.Contains("rx") ? "처방전 앞 두 자리를 상대에게 전하고, 뒤 두 자리를 들어 2층 복도 금고를 열자. 낡은 처방전은 믿지 말 것."
                                           : "2층 병동 벽의 최근 처방전을 찾아 읽자. 날짜를 확인할 것.";
            return Seen.Contains("score") ? "점수판 뒤 두 자리를 병원에 전하고, 앞 두 자리를 들어 두자."
                                          : "분수 광장에서 이번 주 점수판을 찾아 읽자. 지난주 것은 믿지 말 것.";
        }
        if (!pm.Puzzle5Solved.Value)
        {
            int st = pm.SignalStage.Value + 1;
            if (hospital) return $"2층 복도 제어반의 레버를 상대가 말하는 조합({st}/3)에 맞춰 올리고 송신 버튼을 누르자. 틀리면 처음부터.";
            return Seen.Contains("panel") ? $"관제 패널({st}/3)의 조합을 병원에 전하고, 위의 램프가 맞는지 확인해 주자."
                                          : "회전목마 광장 관제 부스의 패널을 읽고 병원에 조합을 전하자.";
        }
        if (pm.EndingStage.Value <= 1) return "어둠 속에서 누군가 걸어온다. 서로를 향해 걸어가 보자.";
        if (pm.EndingStage.Value == 2) return "함께 불빛이 있는 곳으로 걸어가자.";
        return "탈출했다.";
    }

    void DrawObjective()
    {
        bool hospital = PlayerController.LocalRole == PlayerController.Role.Hospital;
        var accent = hospital ? Hospital : Park;
        string obj = Objective();
        float textH = sLabel.CalcHeight(new GUIContent(obj), 500 - 40);
        var r = new Rect(24, 24, 500, 44 + textH + 12);
        Panel(r, Ink, Line, 1f);
        Fill(new Rect(r.x, r.y, 5, r.height), accent);

        var chip = new GUIStyle(sSmall) { fontStyle = FontStyle.Bold };
        chip.normal.textColor = accent;
        GUI.Label(new Rect(r.x + 18, r.y + 8, r.width - 28, 24), hospital ? "폐병원  ·  플레이어 A" : "폐놀이공원  ·  플레이어 B", chip);
        GUI.Label(new Rect(r.x + 18, r.y + 34, r.width - 30, r.height - 40), obj, sLabel);
    }

    void DrawZoneChip()
    {
        string name = PlayerController.CurrentZoneName;
        if (string.IsNullOrEmpty(name)) return;
        var r = new Rect(W - 24 - 270, 24, 270, 36);
        Panel(r, Ink, Line, 1f);
        var chip = new GUIStyle(sSmall) { alignment = TextAnchor.MiddleCenter };
        GUI.Label(r, "현재 위치  ·  " + name, chip);
    }

    void DrawCrosshairAndPrompt()
    {
        var c = new Vector2(W / 2f, H / 2f);
        bool has = !string.IsNullOrEmpty(Prompt);
        float size = has ? 10f : 5f;
        Fill(new Rect(c.x - size / 2f, c.y - size / 2f, size, size), has ? new Color(1f, 0.85f, 0.45f, 0.95f) : new Color(1, 1, 1, 0.6f));

        if (!has) return;
        // Prompt 는 "[E] 문구" 형태
        string text = Prompt.StartsWith("[E] ") ? Prompt.Substring(4) : Prompt;
        var pill = new Rect(c.x - 150, c.y + 110, 300, 46);
        Panel(pill, Ink, Line, 1f);
        var key = new Rect(pill.x + 10, pill.y + 8, 30, 30);
        Panel(key, new Color(0.95f, 0.88f, 0.7f), new Color(0.6f, 0.45f, 0.2f), 2f);
        GUI.Label(key, "E", sKey);
        GUI.Label(new Rect(pill.x + 50, pill.y, pill.width - 56, pill.height), text, sLabel);
    }

    void DrawToast()
    {
        if (Time.time >= toastUntil) return;
        float fadeIn = Mathf.Clamp01((Time.time - toastStart) / 0.2f);
        float fadeOut = Mathf.Clamp01((toastUntil - Time.time) / 0.5f);
        float a = Mathf.Min(fadeIn, fadeOut);

        var r = new Rect(W / 2f - 340, 150, 680, 54);
        var old = GUI.color;
        GUI.color = new Color(1, 1, 1, a);
        Panel(r, InkLight, new Color(Accent.r, Accent.g, Accent.b, 0.8f), 1f);
        GUI.Label(r, toast, sCenter);
        GUI.color = old;
    }

    // ───────────── 엔딩 ─────────────
    void DrawEnding(NetworkManager nm)
    {
        if (endingStart < 0f) endingStart = Time.time;
        float t = Time.time - endingStart;
        Fill(new Rect(0, 0, W, H), new Color(0.97f, 0.96f, 0.92f, Mathf.Clamp01(t / 2.5f)));
        float a = Mathf.Clamp01((t - 1.5f) / 1.5f);
        var dark = new Color(0.12f, 0.1f, 0.08f, a);
        var title = new GUIStyle(sTitle); title.normal.textColor = dark;
        var sub = new GUIStyle(sSub) { fontSize = 24 }; sub.normal.textColor = dark;
        GUI.Label(new Rect(0, 210, W, 90), "탈출 성공", title);
        GUI.Label(new Rect(0, 320, W, 40), "서로 다른 곳에서 깨어난 두 사람은, 마침내 같은 불빛 아래에 섰다.", sub);
        GUI.Label(new Rect(0, 365, W, 40), "드림랜드 소아병동  ·  1장 끝", sub);
        if (t > 3.5f && PrimaryButton(new Rect(W / 2f - 130, 470, 260, 56), "로비로 돌아가기"))
        {
            endingStart = -1f;
            nm.Shutdown();
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
        }
    }

    // ───────────── 로비 ─────────────
    enum Page { Main, Games, Room, Modes }
    Page page = Page.Main;
    string selectedGame = "드림랜드 소아병동";
    string selectedMode = "2인 비대칭 협동 탈출";

    bool GhostButton(Rect r, string text, bool enabled = true, bool selected = false)
    {
        bool hover = enabled && r.Contains(Event.current.mousePosition);
        var border = selected ? Accent : Line;
        Panel(r, hover ? InkLight : Ink, border, selected ? 2f : 1f);
        var st = new GUIStyle(sLabel) { alignment = TextAnchor.MiddleCenter, fontSize = 22 };
        st.normal.textColor = enabled ? new Color(0.92f, 0.94f, 1f) : new Color(0.45f, 0.5f, 0.6f);
        GUI.Label(r, text, st);
        return enabled && GUI.Button(r, GUIContent.none, GUIStyle.none);
    }

    void DrawMenu(NetworkManager nm)
    {
        if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape && page != Page.Main)
            page = page == Page.Room ? Page.Games : Page.Main;

        Fill(new Rect(0, 0, W, H), new Color(0.01f, 0.012f, 0.025f, 0.55f));
        GUI.Label(new Rect(0, 70, W, 90), "드림랜드 소아병동", sTitle);
        GUI.Label(new Rect(0, 155, W, 30), "서로 다른 곳에서 깨어난 두 사람. 믿을 건 무전기와 서로의 목소리뿐.", sSub);

        switch (page)
        {
            case Page.Main: DrawMainPage(); break;
            case Page.Games: DrawGamesPage(); break;
            case Page.Modes: DrawModesPage(); break;
            case Page.Room: DrawRoomPage(nm); break;
        }

        GUI.Label(new Rect(0, H - 50, W, 30), "WASD 이동 · 마우스 시점 · E 상호작용 · Esc 닫기/뒤로", sSub);
    }

    void DrawMainPage()
    {
        float x = W / 2f - 220;
        GUI.Label(new Rect(0, 235, W, 28), $"{selectedGame}  ·  {selectedMode}", new GUIStyle(sSmall) { alignment = TextAnchor.MiddleCenter });
        if (GhostButton(new Rect(x, 280, 440, 66), "게임 선택")) page = Page.Games;
        if (GhostButton(new Rect(x, 364, 440, 66), "모드 선택")) page = Page.Modes;
        if (GhostButton(new Rect(x, 448, 440, 66), "나가기"))
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }

    void DrawGamesPage()
    {
        GUI.Label(new Rect(0, 215, W, 36), "게임 선택", sCenter);
        float x = W / 2f - 280;
        if (GhostButton(new Rect(x, 270, 560, 80), "드림랜드 소아병동   ·   폐병원 × 폐놀이공원", true, selectedGame == "드림랜드 소아병동"))
        {
            selectedGame = "드림랜드 소아병동";
            page = Page.Room;
        }
        GhostButton(new Rect(x, 366, 560, 66), "새 게임 (준비 중)", false);
        GhostButton(new Rect(x, 446, 560, 66), "새 게임 (준비 중)", false);
        if (GhostButton(new Rect(x, 540, 200, 50), "뒤로")) page = Page.Main;
    }

    void DrawModesPage()
    {
        GUI.Label(new Rect(0, 215, W, 36), "모드 선택", sCenter);
        float x = W / 2f - 280;
        if (GhostButton(new Rect(x, 270, 560, 80), "2인 비대칭 협동 탈출   ·   서로 다른 곳에서 시작", true, selectedMode == "2인 비대칭 협동 탈출"))
        {
            selectedMode = "2인 비대칭 협동 탈출";
            page = Page.Main;
        }
        GhostButton(new Rect(x, 366, 560, 66), "솔로 연습 (준비 중)", false);
        GhostButton(new Rect(x, 446, 560, 66), "시간 제한 모드 (준비 중)", false);
        if (GhostButton(new Rect(x, 540, 200, 50), "뒤로")) page = Page.Main;
    }

    void DrawRoomPage(NetworkManager nm)
    {
        GUI.Label(new Rect(0, 215, W, 36), selectedGame, sCenter);
        if (GhostButton(new Rect(W / 2f - 100, 570, 200, 46), "뒤로")) page = Page.Games;

        var host = new Rect(W / 2f - 420, 270, 400, 270);
        var join = new Rect(W / 2f + 20, 270, 400, 270);

        Panel(host, Ink, Line, 1f);
        Fill(new Rect(host.x, host.y, host.width, 5), Hospital);
        GUI.Label(new Rect(host.x + 24, host.y + 22, host.width - 48, 34), "방 만들기 (호스트)", sCenter);
        GUI.Label(new Rect(host.x + 24, host.y + 66, host.width - 48, 70), "폐병원에서 시작합니다.\n(호스트 · 플레이어 A)", sSmall);
        if (PrimaryButton(new Rect(host.x + 40, host.y + 180, host.width - 80, 54), "호스트 시작")) StartNet(nm, true);

        Panel(join, Ink, Line, 1f);
        Fill(new Rect(join.x, join.y, join.width, 5), Park);
        GUI.Label(new Rect(join.x + 24, join.y + 22, join.width - 48, 34), "참가하기", sCenter);
        GUI.Label(new Rect(join.x + 24, join.y + 62, 60, 30), "IP", sSmall);
        ip = GUI.TextField(new Rect(join.x + 70, join.y + 62, 190, 30), ip);
        GUI.Label(new Rect(join.x + 270, join.y + 62, 50, 30), "포트", sSmall);
        port = GUI.TextField(new Rect(join.x + 316, join.y + 62, 62, 30), port);
        GUI.Label(new Rect(join.x + 24, join.y + 104, join.width - 48, 60), "폐놀이공원에서 시작합니다.\n(참가자 · 플레이어 B)", sSmall);
        if (PrimaryButton(new Rect(join.x + 40, join.y + 180, join.width - 80, 54), "참가")) StartNet(nm, false);
        GUI.Label(new Rect(host.x + 24, host.y + 118, host.width - 48, 50), "상대에게 알려 줄 내 IP:\n" + LocalIps(), sSmall);
        if (netError.Length > 0)
        {
            var old = GUI.color; GUI.color = new Color(1f, 0.55f, 0.5f);
            GUI.Label(new Rect(W / 2f - 420, 620, 840, 60), netError, sSmall);
            GUI.color = old;
        }
    }

    // ───────────── 접속 상태 (참가 실패/끊김 안내) ─────────────
    string netError = string.Empty;
    float connectStart;
    bool everConnected, hooked;
    const float ConnectTimeout = 12f;
    string localIps;

    string LocalIps()
    {
        if (localIps != null) return localIps;
        var list = new System.Collections.Generic.List<string>();
        try
        {
            foreach (var ni in System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus != System.Net.NetworkInformation.OperationalStatus.Up) continue;
                if (ni.NetworkInterfaceType == System.Net.NetworkInformation.NetworkInterfaceType.Loopback) continue;
                foreach (var ua in ni.GetIPProperties().UnicastAddresses)
                    if (ua.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                        list.Add(ua.Address.ToString());
            }
        }
        catch (Exception) { }
        localIps = list.Count > 0 ? string.Join("  /  ", list) : "(알 수 없음)";
        return localIps;
    }

    void HookNet(NetworkManager nm)
    {
        if (hooked) return;
        hooked = true;
        nm.OnClientConnectedCallback += id => { if (id == nm.LocalClientId) everConnected = true; };
        nm.OnClientDisconnectCallback += id =>
        {
            if (nm.IsHost || id != nm.LocalClientId) return;   // 호스트는 상대가 나가도 계속 진행
            netError = everConnected ? "호스트와 연결이 끊겼습니다." : "접속하지 못했습니다. IP·포트와 호스트의 방화벽을 확인하세요.";
            nm.Shutdown();
        };
    }

    void DrawConnecting(NetworkManager nm)
    {
        Fill(new Rect(0, 0, W, H), new Color(0.02f, 0.03f, 0.06f, 1f));
        float left = ConnectTimeout - (Time.unscaledTime - connectStart);
        GUI.Label(new Rect(0, 270, W, 50), "접속 중...", sTitle);
        GUI.Label(new Rect(0, 350, W, 36), ip.Trim() + " : " + port, sSub);
        GUI.Label(new Rect(0, 392, W, 30), $"{Mathf.Max(0, Mathf.CeilToInt(left))}초 안에 연결되지 않으면 실패로 처리합니다.", sSmall);
        if (GhostButton(new Rect(W / 2f - 100, 470, 200, 50), "취소")) { nm.Shutdown(); netError = string.Empty; }
        else if (left <= 0f)
        {
            nm.Shutdown();
            netError = "접속 시간이 초과됐습니다. IP·포트를 확인하고, 호스트가 먼저 '호스트 시작'을 눌렀는지, 방화벽(허용)을 확인하세요.";
        }
    }

    void StartNet(NetworkManager nm, bool host)
    {
        HookNet(nm);
        netError = string.Empty;
        everConnected = false;
        var utp = nm.GetComponent<UnityTransport>();
        ushort p = ushort.TryParse(port, out var parsed) ? parsed : (ushort)7777;

        if (host)
        {
            utp.SetConnectionData("127.0.0.1", p, "0.0.0.0");
            if (!nm.StartHost()) netError = "호스트를 시작하지 못했습니다. 포트가 이미 사용 중일 수 있습니다.";
        }
        else
        {
            utp.SetConnectionData(ip.Trim(), p);
            connectStart = Time.unscaledTime;
            if (!nm.StartClient()) netError = "접속을 시작하지 못했습니다. IP 형식을 확인하세요.";
        }
    }

    Texture2D paperTex;

    static Texture2D MakePaperTexture()
    {
        const int w = 300, h = 220;
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var px = new Color[w * h];
        float ox = UnityEngine.Random.value * 50f, oy = UnityEngine.Random.value * 50f;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float n = Mathf.PerlinNoise(ox + x * 0.035f, oy + y * 0.035f) * 0.6f + Mathf.PerlinNoise(ox + x * 0.2f, oy + y * 0.2f) * 0.4f;
                float ex = Mathf.Min(x, w - 1 - x) / 40f, ey = Mathf.Min(y, h - 1 - y) / 40f;
                float edge = 1f - Mathf.Clamp01(Mathf.Min(ex, ey));            // 가장자리 얼룩
                float ring = Mathf.Abs(Vector2.Distance(new Vector2(x, y), new Vector2(262, 30)) - 22f);
                float coffee = Mathf.Clamp01(1f - ring / 3f) * 0.35f;
                float g = 0.86f - n * 0.18f - edge * edge * 0.3f - coffee;
                px[y * w + x] = new Color(g, g * 0.92f, g * 0.74f, 1f);
            }
        t.SetPixels(px);
        t.Apply();
        return t;
    }

    void DrawNote()
    {
        string t0 = modalText; int n0 = t0.IndexOf('\n');
        string b0 = n0 >= 0 ? t0.Substring(n0 + 1).TrimStart('\n') : string.Empty;
        float bodyH = sPaper.CalcHeight(new GUIContent(b0), 600 - 72);
        float height = Mathf.Clamp(bodyH + 190 + (noteColors != null ? 90 : 0), 340, 700);
        var rect = new Rect(W / 2f - 300, H / 2f - height / 2f, 600, height);
        Fill(new Rect(rect.x - 10, rect.y - 6, rect.width + 20, rect.height + 20), new Color(0, 0, 0, 0.35f)); // 그림자
        if (paperTex == null) paperTex = MakePaperTexture();
        GUI.DrawTexture(rect, paperTex, ScaleMode.StretchToFill);
        for (int i = 0; i < (int)((height - 150) / 34f); i++) // 줄 노트
            Fill(new Rect(rect.x + 30, rect.y + 120 + i * 34, rect.width - 60, 1), new Color(0.35f, 0.25f, 0.15f, 0.18f));
        Fill(new Rect(rect.x + 12, rect.y - 8, 90, 26), new Color(0.9f, 0.85f, 0.55f, 0.65f));   // 테이프
        Fill(new Rect(rect.xMax - 100, rect.y - 8, 90, 26), new Color(0.9f, 0.85f, 0.55f, 0.65f));

        // 첫 줄은 제목, 나머지는 본문
        string title = modalText, body = string.Empty;
        int nl = modalText.IndexOf('\n');
        if (nl >= 0) { title = modalText.Substring(0, nl); body = modalText.Substring(nl + 1).TrimStart('\n'); }

        GUI.Label(new Rect(rect.x + 36, rect.y + 24, rect.width - 72, 44), title, sPaperTitle);
        Fill(new Rect(rect.x + 36, rect.y + 72, rect.width - 72, 2), new Color(0.35f, 0.24f, 0.12f, 0.7f));
        GUI.Label(new Rect(rect.x + 36, rect.y + 86, rect.width - 72, rect.height - 160), body, sPaper);

        if (noteColors != null)
        {
            float sx = rect.center.x - (noteColors.Length * 76f) / 2f + 6f;
            float sy = rect.yMax - 160f;
            for (int i = 0; i < noteColors.Length; i++)
            {
                Panel(new Rect(sx + i * 76f, sy, 64, 64), noteColors[i], new Color(0.2f, 0.12f, 0.06f, 1f), 3f);
                var num = new GUIStyle(sPaperTitle) { alignment = TextAnchor.MiddleCenter, fontSize = 18 };
                GUI.Label(new Rect(sx + i * 76f, sy + 66f, 64, 22), (i + 1).ToString(), num);
            }
        }
        if (PrimaryButton(new Rect(rect.center.x - 90, rect.yMax - 62, 180, 44), "닫기  (Esc)")) CloseModal();
    }

    void DrawInput()
    {
        var rect = new Rect(W / 2f - 270, H / 2f - 130, 540, 260);
        Panel(rect, Ink, Accent, 2f);
        GUI.Label(new Rect(rect.x + 20, rect.y + 20, rect.width - 40, 40), modalTitle, sCenter);

        var field = new Rect(rect.x + 60, rect.y + 80, rect.width - 120, 56);
        Panel(field, new Color(0.02f, 0.03f, 0.05f, 1f), Line, 2f);
        GUI.SetNextControlName("freq");
        inputBuffer = GUI.TextField(field, inputBuffer, 8, sField);
        GUI.FocusControl("freq");

        bool enter = Event.current.type == EventType.KeyDown &&
                     (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter);

        if (PrimaryButton(new Rect(rect.x + 60, rect.yMax - 76, 190, 48), "확인") || enter)
        {
            var submit = onSubmit;
            var text = inputBuffer;
            CloseModal();
            submit?.Invoke(text);
        }
        if (GUI.Button(new Rect(rect.xMax - 250, rect.yMax - 76, 190, 48), "취소  (Esc)", sButton)) CloseModal();
    }
}
