using System;
using System.Collections;
using System.IO;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

/// <summary>
/// 자동 테스트용 봇. 실행 인자: -bot=hospital|park -botdir=경로
/// 두 프로세스(호스트=병원, 클라이언트=공원)가 파일로 "음성 대화"를 흉내 내며 퍼즐 1·2를 끝까지 푼다.
/// 결과는 로그의 [BOT] PASS / [BOT] FAIL 로 확인하고, 종료 코드는 0(성공) 또는 2(실패).
/// </summary>
public class AutoBot : MonoBehaviour
{
    string role;
    string dir;
    string shotDir;   // 지정하면 UI 스크린샷 모드 (창이 있는 빌드에서만 동작)
    const float Timeout = 90f;

    static string Arg(string key)
    {
        foreach (var a in Environment.GetCommandLineArgs())
            if (a.StartsWith(key + "=")) return a.Substring(key.Length + 1);
        return null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        var r = Arg("-bot");
        if (string.IsNullOrEmpty(r)) return;
        var go = new GameObject("AutoBot");
        DontDestroyOnLoad(go);
        var bot = go.AddComponent<AutoBot>();
        bot.role = r;
        bot.dir = Arg("-botdir") ?? Path.Combine(Application.persistentDataPath, "bot");
        bot.shotDir = Arg("-shotdir");
    }

    // ───────────── UI 스크린샷 ─────────────
    IEnumerator Snap(string name)
    {
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Path.Combine(shotDir, name + ".png"));
        yield return new WaitForSeconds(0.8f);
    }

    const float Floor2Y = 3.8f;

    IEnumerator Walk(Vector3 target, float timeout = 25f)
    {
        var p = LocalPlayer();
        float t = 0f;
        while (true)
        {
            var d = target - p.transform.position;
            d.y = 0f;
            if (d.magnitude < 0.35f) break;
            t += Time.deltaTime;
            if (t > timeout) Fail($"stuck while walking to {target} (at {p.transform.position})");
            p.DebugStep(d, 4f);
            yield return null;
        }
    }

    TextClue FindClue(string flag)
    {
        foreach (var c in FindObjectsByType<TextClue>(FindObjectsSortMode.None))
            if (c.flag == flag) return c;
        return null;
    }

    PlayerController LocalPlayer() =>
        NetworkManager.Singleton.LocalClient.PlayerObject.GetComponent<PlayerController>();

    IEnumerator Aim(Vector3 feet, Vector3 look, string snap)
    {
        LocalPlayer().DebugAim(feet, look);
        yield return new WaitForSeconds(0.6f);
        yield return Snap(snap);
    }

    IEnumerator Open(Interactable target, string snap)
    {
        target.Interact(LocalPlayer());
        yield return new WaitForSeconds(0.5f);
        yield return Snap(snap);
        GameHUD.Instance.CloseModal();
        yield return new WaitForSeconds(0.2f);
    }

    IEnumerator HospitalUi()
    {
        yield return new WaitForSeconds(1.5f);
        yield return Snap("ui_01_hospital_spawn");
        yield return Aim(new Vector3(-3.5f, 0.1f, 1.6f), new Vector3(-5.8f, 1.7f, 2.0f), "ui_02_prompt_board");
        yield return Open(FindFirstObjectByType<NoteBoard>(), "ui_03_note_board");
        yield return Open(FindFirstObjectByType<RecordsCabinet>(), "ui_05_note_cabinet");
        yield return Aim(new Vector3(0.9f, 0.1f, 15.2f), new Vector3(2.3f, 1.4f, 17.65f), "ui_06_prompt_keypad");
        yield return Open(FindFirstObjectByType<KeypadLock>(), "ui_07_input_keypad");
        LocalPlayer().DebugAim(new Vector3(0, 0.1f, -3f), new Vector3(0, 1.4f, 6f));
    }

    IEnumerator ParkUi()
    {
        yield return new WaitForSeconds(1.5f);
        yield return Snap("ui_08_park_spawn");
        yield return Aim(new Vector3(102.1f, 0.1f, 1.9f), new Vector3(103.9f, 1.2f, 3.0f), "ui_09_prompt_radio");
        yield return Open(FindFirstObjectByType<RadioDial>(), "ui_10_input_radio");
        yield return Open(FindFirstObjectByType<TicketStub>(), "ui_12_note_ticket");
        LocalPlayer().DebugAim(new Vector3(100, 0.1f, -8f), new Vector3(100, 2f, 10f));
    }

    void Start()
    {
        Directory.CreateDirectory(dir);
        Application.runInBackground = true;
        StartCoroutine(Run());
    }

    // ───────────── 흐름 ─────────────
    IEnumerator Run()
    {
        yield return role == "hospital" ? HospitalFlow() : ParkFlow();
    }

    IEnumerator HospitalFlow()
    {
        var nm = NetworkManager.Singleton;
        var utp = nm.GetComponent<UnityTransport>();
        if (shotDir != null)
        {
            Directory.CreateDirectory(shotDir);
            yield return new WaitForSeconds(1.5f);
            yield return Snap("ui_00_menu");
        }
        utp.SetConnectionData("127.0.0.1", 7777, "0.0.0.0");
        nm.StartHost();
        Log("host started");

        yield return Until("two clients connected", () => nm.IsListening && nm.ConnectedClientsIds.Count >= 2);
        yield return Until("puzzle manager ready", () => PuzzleManager.Instance != null && PuzzleManager.Instance.Ready && PuzzleManager.Instance.PatientSeed.Value != 0);
        var pm = PuzzleManager.Instance;

        // 역할/스폰 확인
        yield return Until("local player spawned", () => nm.LocalClient != null && nm.LocalClient.PlayerObject != null);
        float x = nm.LocalClient.PlayerObject.transform.position.x;
        Check(x < 50f, $"hospital player should spawn near x=0 (x={x:0.0})");
        if (shotDir != null) yield return HospitalUi();

        // 퍼즐 1: 주파수를 "말로" 전달
        File.WriteAllText(Path.Combine(dir, "freq.txt"), pm.RadioFrequency.Value.ToString());
        Log($"told frequency {pm.RadioFrequency.Value}");
        yield return Until("radio connected", () => pm.RadioConnected.Value);
        yield return Until("hospital door open", () => DoorOpen("HospitalDoor"));

        // 구역/단계별 단서 노출: 병실에서는 공원 안내도만, 복도에서는 서랍장이 나타나야 한다
        yield return new WaitForSeconds(0.6f);
        var parkMap = FindClue("parkmap");
        var cabinet = FindFirstObjectByType<RecordsCabinet>();
        Check(parkMap != null && parkMap.GetComponent<Collider>().enabled, "park map must light up in room1 after radio");
        Check(!cabinet.GetComponent<Collider>().enabled, "records cabinet must be hidden outside the hall");
        if (shotDir != null)
        {
            LocalPlayer().DebugAim(new Vector3(3.6f, 0.1f, 3.6f), new Vector3(5.76f, 1.75f, 3.6f));
            yield return new WaitForSeconds(0.6f);
            yield return Snap("ui_13_prompt_parkmap");
            yield return Open(parkMap, "ui_14_note_parkmap");
        }
        parkMap.Interact(LocalPlayer());
        GameHUD.Instance.CloseModal();
        Check(GameHUD.Instance.Seen.Contains("parkmap"), "reading the park map must be tracked");
        LocalPlayer().DebugAim(new Vector3(-3.4f, 0.1f, 12f), new Vector3(-5.2f, 1.3f, 12f));
        yield return new WaitForSeconds(0.6f);
        if (shotDir != null) yield return Snap("ui_04_prompt_cabinet");
        Check(PlayerController.CurrentZoneId == "hall", $"zone should be hall (was '{PlayerController.CurrentZoneId}')");
        Check(cabinet.GetComponent<Collider>().enabled, "records cabinet must appear in the hall");
        Log("ok: zone gating (hospital)");

        // 퍼즐 2: 상대가 알려준 환자 번호로 병실 찾기
        yield return WaitFile("ticket.txt");
        int ticket = int.Parse(Read("ticket.txt"));
        PatientData.Generate(pm.PatientSeed.Value, out var ids, out var rooms, out int target);
        int idx = Array.IndexOf(ids, ticket);
        Check(idx == target, $"ticket {ticket} must match the target patient");
        int room = rooms[idx];
        Log($"ticket {ticket} -> room {room}");

        // 틀린 번호 먼저
        pm.SubmitRoomRpc(room + 1);
        yield return new WaitForSeconds(2f);
        Check(!pm.Puzzle2Solved.Value, "wrong room number must not solve puzzle 2");
        Check(!DoorOpen("WardDoor"), "ward door must stay closed on wrong number");

        pm.SubmitRoomRpc(room);
        yield return Until("puzzle 2 solved", () => pm.Puzzle2Solved.Value);
        yield return Until("ward door open", () => DoorOpen("WardDoor"));

        // ── 퍼즐 3: 계단을 걸어 올라 2층 병동에서 '하나'의 그림을 찾는다 ──
        var me = LocalPlayer();
        me.DebugAim(new Vector3(0f, 0.1f, 19.5f), new Vector3(0f, 1.5f, 27f));
        yield return new WaitForSeconds(0.6f);
        Check(PlayerController.CurrentZoneId == "ward", $"zone should be ward (was '{PlayerController.CurrentZoneId}')");
        var drawings = FindObjectsByType<ColorDrawing>(FindObjectsSortMode.None);
        ColorDrawing real = null, fake = null;
        foreach (var d in drawings) { if (d.decoy) fake = d; else real = d; }
        Check(real != null && fake != null, "both drawings must exist");
        Check(!real.GetComponent<Collider>().enabled, "the real drawing must be hidden on the ground floor");
        Check(fake.GetComponent<Collider>().enabled, "the decoy drawing must be visible in the ward");

        yield return WaitFile("hana.txt");
        Check(Read("hana.txt") == "하나", "the carousel plaque should name 하나");
        yield return Walk(new Vector3(0f, 0f, 26f));
        yield return Walk(new Vector3(0f, 0f, 29.2f));
        yield return Walk(new Vector3(-4.6f, 0f, 28.5f));
        yield return Walk(new Vector3(-4.6f, 0f, 36.7f));
        Check(me.transform.position.y > 3.6f, $"stairs must lift the player to the 2nd floor (y={me.transform.position.y:0.00})");
        yield return Walk(new Vector3(-1.5f, 0f, 36.8f));
        yield return Walk(new Vector3(0f, 0f, 30f));
        yield return Walk(new Vector3(0f, 0f, 25.5f));
        yield return new WaitForSeconds(0.5f);
        Check(PlayerController.CurrentZoneId == "ward2f", $"zone should be ward2f (was '{PlayerController.CurrentZoneId}')");
        Check(real.GetComponent<Collider>().enabled, "the real drawing must appear on the 2nd floor");
        Log("ok: walked up the stairs");

        if (shotDir != null)
        {
            me.DebugAim(new Vector3(3.4f, Floor2Y + 0.1f, 25.4f), new Vector3(3.4f, Floor2Y + 1.85f, 27.78f));
            yield return new WaitForSeconds(0.6f);
            yield return Snap("ui_15_prompt_drawing");
            yield return Open(real, "ui_16_note_drawing");
        }
        real.Interact(me);
        GameHUD.Instance.CloseModal();
        Check(GameHUD.Instance.Seen.Contains("hana"), "reading Hana's drawing must be tracked");
        var order = Palette.Sequence(pm.ColorSeed.Value);
        File.WriteAllText(Path.Combine(dir, "colors.txt"), string.Join(",", order));
        Log($"told colors {string.Join(",", order)}");

        // ── 퍼즐 4: 처방전 앞 두 자리(병원) + 점수판 뒤 두 자리(공원)로 금고를 연다 ──
        yield return Until("puzzle 3 solved", () => pm.Puzzle3Solved.Value);
        var notes = FindObjectsByType<SafeNote>(FindObjectsSortMode.None);
        SafeNote rxReal = null, rxFake = null;
        foreach (var n in notes) if (n.part == 0) { if (n.decoy) rxFake = n; else rxReal = n; }
        Check(rxReal != null && rxFake != null, "both prescriptions must exist");
        me.DebugAim(new Vector3(5.0f, Floor2Y + 0.1f, 19.3f), new Vector3(5.76f, Floor2Y + 1.4f, 19.3f));
        yield return new WaitForSeconds(0.7f);
        Check(PlayerController.CurrentZoneId == "ward2f", $"zone should be ward2f for the prescription (was '{PlayerController.CurrentZoneId}')");
        Check(rxReal.GetComponent<Collider>().enabled && rxFake.GetComponent<Collider>().enabled, "prescriptions must appear after puzzle 3");
        var safeLock = FindFirstObjectByType<SafeLock>();
        Check(!safeLock.GetComponent<Collider>().enabled, "the safe must be hidden outside the 2F hall");
        rxFake.Interact(me);
        GameHUD.Instance.CloseModal();
        Check(!GameHUD.Instance.Seen.Contains("rx"), "the decoy prescription must not count as the real clue");
        if (shotDir != null) { yield return Snap("ui_21_prompt_rx"); yield return Open(rxReal, "ui_22_note_rx"); }
        rxReal.Interact(me);
        GameHUD.Instance.CloseModal();
        Check(GameHUD.Instance.Seen.Contains("rx"), "reading the real prescription must be tracked");
        var safeCode = PuzzleData.SafeCode(pm.Puzzle45Seed.Value);
        File.WriteAllText(Path.Combine(dir, "rx.txt"), $"{safeCode[0]}{safeCode[1]}");
        Log($"told rx {safeCode[0]}{safeCode[1]}");

        yield return WaitFile("score.txt");
        int lastTwo = int.Parse(Read("score.txt").Trim());
        int code = int.Parse(Read("rx.txt").Trim()) * 100 + lastTwo;
        Check(code == PuzzleData.SafeValue(pm.Puzzle45Seed.Value), "the two halves must combine into the safe code");
        me.DebugAim(new Vector3(3.6f, Floor2Y + 0.1f, 35f), new Vector3(5.3f, Floor2Y + 0.6f, 35f));
        yield return new WaitForSeconds(0.7f);
        Check(PlayerController.CurrentZoneId == "hall2f", $"zone should be hall2f (was '{PlayerController.CurrentZoneId}')");
        Check(safeLock.GetComponent<Collider>().enabled, "the safe must appear in the 2F hall");
        var leversPre = FindObjectsByType<LeverSwitch>(FindObjectsSortMode.None);
        Check(leversPre.Length == 3 && !leversPre[0].GetComponent<Collider>().enabled, "roof levers must stay hidden until the safe opens");
        if (shotDir != null) yield return Snap("ui_23_safe");
        pm.SubmitSafeRpc((code + 1) % 10000);
        yield return new WaitForSeconds(0.8f);
        Check(!pm.Puzzle4Solved.Value, "a wrong safe code must not solve puzzle 4");
        pm.SubmitSafeRpc(code);
        yield return Until("puzzle 4 solved", () => pm.Puzzle4Solved.Value);

        // ── 퍼즐 5: 옥상 레버를 공원이 읽어 주는 조합에 맞춰 3단계 송신 ──
        me.DebugAim(new Vector3(2.9f, Floor2Y + 0.1f, 35.6f), new Vector3(2.9f, Floor2Y + 1.35f, 37.7f));
        yield return new WaitForSeconds(0.8f);
        Check(leversPre[0].GetComponent<Collider>().enabled, "roof levers must appear after the safe opens");
        if (shotDir != null) yield return Snap("ui_24_levers");
        var targets = PuzzleData.SignalTargets(pm.Puzzle45Seed.Value);
        for (int k = 0; k < 3; k++)
        {
            yield return WaitFile($"t{k}.txt");
            int mask = int.Parse(Read($"t{k}.txt").Trim());
            Check(mask == targets[k], $"stage {k} mask must match");
            if (k == 0)
            {
                // 틀린 조합을 먼저 보내 본다 → 처음 단계로 돌아가야 한다
                int wrong = (mask ^ 1) == 0 ? 2 : (mask ^ 1);
                for (int i = 0; i < 3; i++) if ((wrong & (1 << i)) != 0) { pm.ToggleLeverRpc(i); yield return new WaitForSeconds(0.3f); }
                pm.SendSignalRpc();
                yield return new WaitForSeconds(0.8f);
                Check(pm.SignalStage.Value == 0 && pm.LeverMask.Value == 0, "a wrong signal must reset the levers and stage");
            }
            for (int i = 0; i < 3; i++) if ((mask & (1 << i)) != 0) { pm.ToggleLeverRpc(i); yield return new WaitForSeconds(0.3f); }
            Check(pm.LeverMask.Value == mask, "levers must match the toggled mask");
            if (shotDir != null && k == 1) yield return Snap("ui_25_levers_on");
            pm.SendSignalRpc();
            int want = k + 1;
            yield return Until($"signal stage {want}", () => pm.SignalStage.Value >= want || pm.Puzzle5Solved.Value);
        }
        yield return Until("puzzle 5 solved", () => pm.Puzzle5Solved.Value);

        // ── 엔딩: 길 양쪽에서 시작해 마주 걷고, 함께 출구로 ──
        yield return Until("ending started", () => pm.EndingStage.Value >= 1);
        yield return new WaitForSeconds(1f);
        Check(Mathf.Abs(me.transform.position.x - FinaleSpots.StartA.x) < 2f, $"hospital player must be placed at finale start A (x={me.transform.position.x:0.0})");
        yield return Walk(new Vector3(49f, 0f, 6f));
        yield return Until("players met", () => pm.EndingStage.Value >= 2);
        if (shotDir != null)
        {
            yield return new WaitForSeconds(0.3f);
            yield return Snap("ui_19_meet");
        }
        yield return Walk(new Vector3(48.7f, 0f, 36f));
        yield return Until("escaped together", () => pm.EndingStage.Value >= 3);
        if (shotDir != null)
        {
            yield return new WaitForSeconds(4.2f);
            yield return Snap("ui_20_ending");
        }

        File.WriteAllText(Path.Combine(dir, "hospital_done.txt"), "ok");
        yield return WaitFile("park_done.txt");
        Pass();
    }

    IEnumerator ParkFlow()
    {
        var nm = NetworkManager.Singleton;
        var utp = nm.GetComponent<UnityTransport>();
        string hostIp = "127.0.0.1";   // -botip=주소 로 실제 네트워크 주소 경로를 시험할 수 있다
        foreach (var a in System.Environment.GetCommandLineArgs())
            if (a.StartsWith("-botip=")) hostIp = a.Substring(7);
        utp.SetConnectionData(hostIp, 7777);

        float t = 0f;
        while (true)
        {
            nm.StartClient();
            float wait = 0f;
            while (wait < 4f && !nm.IsConnectedClient) { wait += Time.deltaTime; yield return null; }
            if (nm.IsConnectedClient) break;
            nm.Shutdown();
            yield return new WaitForSeconds(0.5f);
            t += 4.5f;
            if (t > Timeout) Fail("could not connect to host");
        }
        Log("client connected");

        yield return Until("puzzle manager ready", () => PuzzleManager.Instance != null && PuzzleManager.Instance.Ready && PuzzleManager.Instance.PatientSeed.Value != 0);
        var pm = PuzzleManager.Instance;

        yield return Until("local player spawned", () => nm.LocalClient != null && nm.LocalClient.PlayerObject != null);
        float x = nm.LocalClient.PlayerObject.transform.position.x;
        Check(x > 50f, $"park player should spawn near x=100 (x={x:0.0})");
        if (shotDir != null) yield return ParkUi();

        // 퍼즐 1
        yield return WaitFile("freq.txt");
        int freq = int.Parse(Read("freq.txt"));
        pm.SubmitFrequencyRpc(freq + 1);
        yield return new WaitForSeconds(2f);
        Check(!pm.RadioConnected.Value, "wrong frequency must not connect the radio");
        pm.SubmitFrequencyRpc(freq);
        yield return Until("radio connected", () => pm.RadioConnected.Value);
        yield return Until("park gate open", () => DoorOpen("ParkGate"));

        // 구역/단계별 단서 노출: 입구에서는 병원 안내판만, 분수 광장에서는 자유이용권이 나타나야 한다
        yield return new WaitForSeconds(0.6f);
        var hospMap = FindClue("hospmap");
        var stub = FindFirstObjectByType<TicketStub>();
        Check(hospMap != null && hospMap.GetComponent<Collider>().enabled, "hospital map must light up at the entry after radio");
        Check(!stub.GetComponent<Collider>().enabled, "ticket must be hidden outside the plaza");
        if (shotDir != null)
        {
            LocalPlayer().DebugAim(new Vector3(103.5f, 0.1f, -5.2f), new Vector3(103.5f, 1.45f, -3f));
            yield return new WaitForSeconds(0.6f);
            yield return Snap("ui_13_prompt_hospmap");
            yield return Open(hospMap, "ui_14_note_hospmap");
        }
        hospMap.Interact(LocalPlayer());
        GameHUD.Instance.CloseModal();
        Check(GameHUD.Instance.Seen.Contains("hospmap"), "reading the hospital map must be tracked");
        LocalPlayer().DebugAim(new Vector3(97.7f, 0.1f, 26.9f), new Vector3(95.65f, 0.55f, 28f));
        yield return new WaitForSeconds(0.6f);
        if (shotDir != null) yield return Snap("ui_11_prompt_ticket");
        Check(PlayerController.CurrentZoneId == "plaza", $"zone should be plaza (was '{PlayerController.CurrentZoneId}')");
        Check(stub.GetComponent<Collider>().enabled, "ticket must appear in the plaza");
        Log("ok: zone gating (park)");

        // 퍼즐 2: 자유이용권 번호를 "말로" 전달
        PatientData.Generate(pm.PatientSeed.Value, out var ids, out _, out int target);
        File.WriteAllText(Path.Combine(dir, "ticket.txt"), ids[target].ToString());
        Log($"told ticket {ids[target]}");

        yield return Until("puzzle 2 solved", () => pm.Puzzle2Solved.Value);
        yield return Until("carousel gate open", () => DoorOpen("CarouselGate"));

        // ── 퍼즐 3: 안내문에서 '하나'를 알아내 병원에 전하고, 알려 준 색 순서대로 목마를 누른다 ──
        var me = LocalPlayer();
        me.DebugAim(new Vector3(91f, 0.1f, 46.5f), new Vector3(91f, 1.35f, 48.5f));
        yield return new WaitForSeconds(0.6f);
        Check(PlayerController.CurrentZoneId == "court", $"zone should be court (was '{PlayerController.CurrentZoneId}')");
        if (shotDir != null)
        {
            yield return Snap("ui_17_prompt_plaque");
            yield return Open(FindClue("plaque"), "ui_18_note_plaque");
        }
        FindClue("plaque").Interact(me);
        GameHUD.Instance.CloseModal();
        Check(GameHUD.Instance.Seen.Contains("plaque"), "reading the plaque must be tracked");
        File.WriteAllText(Path.Combine(dir, "hana.txt"), "하나");
        Log("told name 하나");

        yield return WaitFile("colors.txt");
        var seq = Array.ConvertAll(Read("colors.txt").Split(','), int.Parse);
        Check(seq.Length == 4, "four colors expected");
        var horses = FindObjectsByType<HorseSeat>(FindObjectsSortMode.None);
        HorseSeat Horse(int color) { foreach (var h in horses) if (h.ColorIndex == color) return h; return null; }

        Horse((seq[0] + 1) % 4).Interact(me);          // 틀린 말 → 처음으로 돌아감
        yield return new WaitForSeconds(1.5f);
        Check(!pm.Puzzle3Solved.Value, "a wrong horse must not solve puzzle 3");
        for (int i = 0; i < 4; i++)
        {
            Horse(seq[i]).Interact(me);
            yield return new WaitForSeconds(0.6f);
            if (i < 3) Check(!pm.Puzzle3Solved.Value, "puzzle 3 must not solve before the 4th horse");
        }
        yield return Until("puzzle 3 solved", () => pm.Puzzle3Solved.Value);

        // ── 퍼즐 4: 이번 주 점수판(뒤 두 자리)을 읽어 병원에 전한다. 지난주 것은 함정 ──
        SafeNote scoreReal = null, scoreFake = null;
        foreach (var n in FindObjectsByType<SafeNote>(FindObjectsSortMode.None)) if (n.part == 1) { if (n.decoy) scoreFake = n; else scoreReal = n; }
        Check(scoreReal != null && scoreFake != null, "both scoreboards must exist");
        me.DebugAim(new Vector3(108.5f, 0.1f, 24f), new Vector3(110.46f, 1.5f, 24f));
        yield return new WaitForSeconds(0.7f);
        Check(PlayerController.CurrentZoneId == "plaza", $"zone should be plaza for the scoreboard (was '{PlayerController.CurrentZoneId}')");
        Check(scoreFake.GetComponent<Collider>().enabled, "the old scoreboard must appear after puzzle 3");
        scoreFake.Interact(me);
        GameHUD.Instance.CloseModal();
        Check(!GameHUD.Instance.Seen.Contains("score"), "the decoy scoreboard must not count as the real clue");
        me.DebugAim(new Vector3(91.2f, 0.1f, 36f), new Vector3(89.54f, 1.5f, 36f));
        yield return new WaitForSeconds(0.7f);
        if (shotDir != null) { yield return Snap("ui_26_prompt_score"); yield return Open(scoreReal, "ui_27_note_score"); }
        scoreReal.Interact(me);
        GameHUD.Instance.CloseModal();
        Check(GameHUD.Instance.Seen.Contains("score"), "reading the real scoreboard must be tracked");
        var pcode = PuzzleData.SafeCode(pm.Puzzle45Seed.Value);
        File.WriteAllText(Path.Combine(dir, "score.txt"), (pcode[2] * 10 + pcode[3]).ToString());
        Log($"told score {pcode[2]}{pcode[3]}");
        yield return Until("puzzle 4 solved", () => pm.Puzzle4Solved.Value);

        // ── 퍼즐 5: 관제 패널의 단계별 조합을 병원에 전한다 ──
        var panelObj = FindFirstObjectByType<SignalPanel>();
        for (int k = 0; k < 3; k++)
        {
            me.DebugAim(new Vector3(107.5f, 0.1f, 46.2f), new Vector3(107.5f, 1.3f, 48.1f));
            yield return new WaitForSeconds(0.7f);
            Check(PlayerController.CurrentZoneId == "court", $"zone should be court for the panel (was '{PlayerController.CurrentZoneId}')");
            Check(panelObj.GetComponent<Collider>().enabled, "the control panel must be visible after puzzle 4");
            if (shotDir != null && k == 0) { yield return Snap("ui_28_prompt_panel"); yield return Open(panelObj, "ui_29_note_panel"); }
            panelObj.Interact(me);
            GameHUD.Instance.CloseModal();
            Check(GameHUD.Instance.Seen.Contains("panel"), "reading the control panel must be tracked");
            var tg = PuzzleData.SignalTargets(pm.Puzzle45Seed.Value);
            File.WriteAllText(Path.Combine(dir, $"t{k}.txt"), tg[pm.SignalStage.Value].ToString());
            Log($"told stage {k} mask {tg[pm.SignalStage.Value]}");
            int want = k + 1;
            yield return Until($"signal stage {want}", () => pm.SignalStage.Value >= want || pm.Puzzle5Solved.Value);
        }
        yield return Until("puzzle 5 solved", () => pm.Puzzle5Solved.Value);

        // ── 엔딩 ──
        yield return Until("ending started", () => pm.EndingStage.Value >= 1);
        yield return new WaitForSeconds(1f);
        Check(Mathf.Abs(me.transform.position.x - FinaleSpots.StartB.x) < 2f, $"park player must be placed at finale start B (x={me.transform.position.x:0.0})");
        yield return Walk(new Vector3(51f, 0f, 6f));
        yield return Until("players met", () => pm.EndingStage.Value >= 2);
        yield return Walk(new Vector3(51.3f, 0f, 36f));
        yield return Until("escaped together", () => pm.EndingStage.Value >= 3);

        File.WriteAllText(Path.Combine(dir, "park_done.txt"), "ok");
        yield return WaitFile("hospital_done.txt");
        Pass();
    }

    // ───────────── 유틸 ─────────────
    bool DoorOpen(string objectName)
    {
        var go = GameObject.Find(objectName);
        var door = go != null ? go.GetComponent<SlidingDoor>() : null;
        // 열림 판정은 실제 위치로 (3m 이상 올라가면 열린 것)
        return door != null && door.IsOpen && go.transform.position.y > 3f;
    }

    IEnumerator Until(string what, Func<bool> cond)
    {
        float t = 0f;
        while (!cond())
        {
            t += Time.deltaTime;
            if (t > Timeout) Fail($"timeout waiting for: {what}");
            yield return null;
        }
        Log($"ok: {what}");
    }

    IEnumerator WaitFile(string name)
    {
        string path = Path.Combine(dir, name);
        float t = 0f;
        while (!File.Exists(path))
        {
            t += Time.deltaTime;
            if (t > Timeout) Fail("timeout waiting for file " + name);
            yield return null;
        }
        yield return new WaitForSeconds(0.2f); // 쓰기 완료 대기
    }

    string Read(string name) => File.ReadAllText(Path.Combine(dir, name)).Trim();

    void Check(bool condition, string message)
    {
        if (!condition) Fail(message);
    }

    void Log(string msg) => Debug.Log($"[BOT:{role}] {msg}");

    void Pass()
    {
        Debug.Log($"[BOT] PASS {role}");
        Application.Quit(0);
    }

    void Fail(string msg)
    {
        Debug.Log($"[BOT] FAIL {role}: {msg}");
        Application.Quit(2);
        StopAllCoroutines();
    }
}
