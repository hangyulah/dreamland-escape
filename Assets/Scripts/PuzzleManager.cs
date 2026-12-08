using Unity.Netcode;
using UnityEngine;

/// <summary>
/// 퍼즐 상태를 서버가 소유하고 양쪽 클라이언트에 동기화한다.
/// 퍼즐 1: 무전 연결 / 퍼즐 2: 환자 번호 → 병실 번호.
/// </summary>
public class PuzzleManager : NetworkBehaviour
{
    public static PuzzleManager Instance { get; private set; }

    /// <summary>주파수 x10 (예: 1034 = 103.4 MHz). 서버가 시작 시 무작위로 정한다.</summary>
    public readonly NetworkVariable<int> RadioFrequency = new NetworkVariable<int>(0);
    public readonly NetworkVariable<bool> RadioConnected = new NetworkVariable<bool>(false);

    /// <summary>퍼즐 2 데이터 시드 (PatientData.Generate 참고).</summary>
    public readonly NetworkVariable<int> PatientSeed = new NetworkVariable<int>(0);
    public readonly NetworkVariable<bool> Puzzle2Solved = new NetworkVariable<bool>(false);

    /// <summary>퍼즐 3 (회전목마 색 순서) 데이터 시드 (Palette.Sequence 참고).</summary>
    public readonly NetworkVariable<int> ColorSeed = new NetworkVariable<int>(0);
    public readonly NetworkVariable<bool> Puzzle3Solved = new NetworkVariable<bool>(false);

    /// <summary>퍼즐 4 (약제실 금고) / 퍼즐 5 (옥상 레버 ↔ 관람차 관제 패널 신호 맞추기).</summary>
    public readonly NetworkVariable<int> Puzzle45Seed = new NetworkVariable<int>(0);
    public readonly NetworkVariable<bool> Puzzle4Solved = new NetworkVariable<bool>(false);
    public readonly NetworkVariable<int> LeverMask = new NetworkVariable<int>(0);
    public readonly NetworkVariable<int> SignalStage = new NetworkVariable<int>(0);
    public readonly NetworkVariable<bool> Puzzle5Solved = new NetworkVariable<bool>(false);

    public bool Solved(int puzzle)
    {
        switch (puzzle)
        {
            case 1: return RadioConnected.Value;
            case 2: return Puzzle2Solved.Value;
            case 3: return Puzzle3Solved.Value;
            case 4: return Puzzle4Solved.Value;
            default: return Puzzle5Solved.Value;
        }
    }

    /// <summary>0 없음 / 1 두 사람이 길 양쪽에서 시작 / 2 만났다 / 3 함께 탈출.</summary>
    public readonly NetworkVariable<int> EndingStage = new NetworkVariable<int>(0);

    public bool Ready => IsSpawned;

    int horseProgress;
    float endingTimer = -1f;

    void Awake() => Instance = this;

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            if (RadioFrequency.Value == 0) RadioFrequency.Value = Random.Range(880, 1080);
            if (PatientSeed.Value == 0) PatientSeed.Value = Random.Range(1, int.MaxValue);
            if (ColorSeed.Value == 0) ColorSeed.Value = Random.Range(1, int.MaxValue);
            if (Puzzle45Seed.Value == 0) Puzzle45Seed.Value = Random.Range(1, int.MaxValue);
        }
        Puzzle4Solved.OnValueChanged += OnPuzzle4SolvedChanged;
        Puzzle5Solved.OnValueChanged += OnPuzzle5SolvedChanged;
        SignalStage.OnValueChanged += OnSignalStageChanged;

        RadioConnected.OnValueChanged += OnRadioConnectedChanged;
        Puzzle2Solved.OnValueChanged += OnPuzzle2SolvedChanged;
        Puzzle3Solved.OnValueChanged += OnPuzzle3SolvedChanged;
        EndingStage.OnValueChanged += OnEndingStageChanged;
    }

    public override void OnNetworkDespawn()
    {
        RadioConnected.OnValueChanged -= OnRadioConnectedChanged;
        Puzzle2Solved.OnValueChanged -= OnPuzzle2SolvedChanged;
        Puzzle3Solved.OnValueChanged -= OnPuzzle3SolvedChanged;
        EndingStage.OnValueChanged -= OnEndingStageChanged;
        Puzzle4Solved.OnValueChanged -= OnPuzzle4SolvedChanged;
        Puzzle5Solved.OnValueChanged -= OnPuzzle5SolvedChanged;
        SignalStage.OnValueChanged -= OnSignalStageChanged;
    }

    void OnPuzzle3SolvedChanged(bool previous, bool current)
    {
        if (current && GameHUD.Instance != null)
            GameHUD.Instance.ShowToast("목마가 느리게 노래하며 멈췄다. 어딘가에서 묵직한 문이 열리는 소리가 들린다.", 6f);
    }

    void OnPuzzle4SolvedChanged(bool previous, bool current)
    {
        if (current && GameHUD.Instance != null)
            GameHUD.Instance.ShowToast("금고가 열렸다. 2층 복도 북쪽 벽의 옥상 제어반에 전원이 들어왔다.", 6f);
    }

    void OnSignalStageChanged(int previous, int current)
    {
        if (GameHUD.Instance == null || Puzzle5Solved.Value) return;
        if (current > previous) GameHUD.Instance.ShowToast($"신호가 맞았다.  ({current}/3)", 4f);
        else if (current < previous) GameHUD.Instance.ShowToast("신호가 어긋났다. 처음부터 다시 맞춰야 한다.", 4f);
    }

    void OnPuzzle5SolvedChanged(bool previous, bool current)
    {
        if (current && GameHUD.Instance != null)
            GameHUD.Instance.ShowToast("옥상과 관람차의 불빛이 하나로 이어졌다. 눈앞이 하얗게 번진다...", 6f);
    }

    void OnEndingStageChanged(int previous, int current)
    {
        var hud = GameHUD.Instance;
        if (hud == null) return;
        if (current == 1) hud.ShowToast("어두운 길 건너편에서 누군가 이쪽으로 걸어온다.", 6f);
        else if (current == 2) hud.ShowToast("드디어 서로의 얼굴을 마주했다. 함께 불빛이 있는 곳으로!", 6f);
    }

    void Update()
    {
        if (!IsServer || !IsSpawned) return;

        if (Puzzle5Solved.Value && EndingStage.Value == 0 && endingTimer > 0f)
        {
            endingTimer -= Time.deltaTime;
            if (endingTimer <= 0f) EndingStage.Value = 1;
        }
        if (EndingStage.Value == 1 || EndingStage.Value == 2) CheckFinale();
    }

    void CheckFinale()
    {
        var list = NetworkManager.ConnectedClientsList;
        if (list.Count < 2) return;
        var a = list[0].PlayerObject;
        var b = list[1].PlayerObject;
        if (a == null || b == null) return;

        if (EndingStage.Value == 1)
        {
            if (Vector3.Distance(a.transform.position, b.transform.position) < 3.2f) EndingStage.Value = 2;
        }
        else
        {
            var exit = FinaleSpots.ExitBounds;
            if (exit.Contains(a.transform.position + Vector3.up) && exit.Contains(b.transform.position + Vector3.up))
                EndingStage.Value = 3;
        }
    }

    // ───────────── 퍼즐 3 ─────────────
    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    public void PressHorseRpc(int colorIndex, RpcParams rpcParams = default)
    {
        if (!Puzzle2Solved.Value || Puzzle3Solved.Value || ColorSeed.Value == 0) return;

        var seq = Palette.Sequence(ColorSeed.Value);
        var sender = RpcTarget.Single(rpcParams.Receive.SenderClientId, RpcTargetUse.Temp);
        if (colorIndex == seq[horseProgress])
        {
            horseProgress++;
            if (horseProgress >= seq.Length) Puzzle3Solved.Value = true;
            else MessageRpc("딸깍.", sender);
        }
        else
        {
            horseProgress = 0;
            MessageRpc("목마가 삐걱이며 처음 자리로 돌아갔다. 순서가 틀린 것 같다.", sender);
        }
    }

    void OnRadioConnectedChanged(bool previous, bool current)
    {
        if (current && GameHUD.Instance != null)
            GameHUD.Instance.ShowToast("무전 연결 성공!  상대방의 목소리가 들린다.", 5f);
    }

    void OnPuzzle2SolvedChanged(bool previous, bool current)
    {
        if (current && GameHUD.Instance != null)
            GameHUD.Instance.ShowToast("철컥 — 어딘가에서 문이 열리는 소리가 들렸다.", 5f);
    }

    // ───────────── 퍼즐 1 ─────────────
    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    public void SubmitFrequencyRpc(int frequencyTimes10, RpcParams rpcParams = default)
    {
        if (RadioConnected.Value) return;

        if (frequencyTimes10 == RadioFrequency.Value)
            RadioConnected.Value = true;
        else
            MessageRpc("치직... 잡음만 들린다.", RpcTarget.Single(rpcParams.Receive.SenderClientId, RpcTargetUse.Temp));
    }

    // ───────────── 퍼즐 2 ─────────────
    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    public void SubmitRoomRpc(int room, RpcParams rpcParams = default)
    {
        if (Puzzle2Solved.Value || PatientSeed.Value == 0) return;

        PatientData.Generate(PatientSeed.Value, out _, out var rooms, out int target);
        if (room == rooms[target])
            Puzzle2Solved.Value = true;
        else
            MessageRpc("삐익 — 잠겨 있다. 번호가 틀린 것 같다.", RpcTarget.Single(rpcParams.Receive.SenderClientId, RpcTargetUse.Temp));
    }

    // ───────────── 퍼즐 4: 약제실 금고 ─────────────
    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    public void SubmitSafeRpc(int code, RpcParams rpcParams = default)
    {
        if (!Puzzle3Solved.Value || Puzzle4Solved.Value || Puzzle45Seed.Value == 0) return;
        if (code == PuzzleData.SafeValue(Puzzle45Seed.Value)) Puzzle4Solved.Value = true;
        else MessageRpc("삐익 — 금고가 열리지 않는다. 숫자가 틀린 것 같다.", RpcTarget.Single(rpcParams.Receive.SenderClientId, RpcTargetUse.Temp));
    }

    // ───────────── 퍼즐 5: 옥상 레버 ↔ 관제 패널 ─────────────
    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    public void ToggleLeverRpc(int index, RpcParams rpcParams = default)
    {
        if (!Puzzle4Solved.Value || Puzzle5Solved.Value || index < 0 || index > 2) return;
        LeverMask.Value ^= 1 << index;
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    public void SendSignalRpc(RpcParams rpcParams = default)
    {
        if (!Puzzle4Solved.Value || Puzzle5Solved.Value || Puzzle45Seed.Value == 0) return;
        var targets = PuzzleData.SignalTargets(Puzzle45Seed.Value);
        if (LeverMask.Value == targets[SignalStage.Value])
        {
            SignalStage.Value++;
            LeverMask.Value = 0;
            if (SignalStage.Value >= targets.Length)
            {
                Puzzle5Solved.Value = true;
                endingTimer = 6f;
            }
        }
        else
        {
            SignalStage.Value = 0;
            LeverMask.Value = 0;
            if (SignalStage.Value == 0) MessageRpc("치직 — 신호가 맞지 않는다.", RpcTarget.Single(rpcParams.Receive.SenderClientId, RpcTargetUse.Temp));
        }
    }

    // ───────────── 공용 ─────────────
    [Rpc(SendTo.SpecifiedInParams)]
    void MessageRpc(string message, RpcParams rpcParams = default)
    {
        if (GameHUD.Instance != null) GameHUD.Instance.ShowToast(message, 3f);
    }
}
