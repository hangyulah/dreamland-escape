using UnityEngine;

/// <summary>공원 관람차 관제 패널. 읽으면 이번 단계의 목표 조합이 글로 나온다.</summary>
public class SignalPanel : Interactable
{
    public override void Interact(PlayerController player)
    {
        var pm = PuzzleManager.Instance;
        if (pm == null || !pm.Ready || pm.Puzzle45Seed.Value == 0) return;
        if (pm.Puzzle5Solved.Value) { GameHUD.Instance.ShowToast("신호가 모두 맞았다.", 2f); return; }

        var t = PuzzleData.SignalTargets(pm.Puzzle45Seed.Value);
        int stage = Mathf.Clamp(pm.SignalStage.Value, 0, t.Length - 1);
        string body = "";
        for (int i = 0; i < 3; i++)
            body += $"{PuzzleData.LeverNames[i]}   {(((t[stage] >> i) & 1) == 1 ? "켜짐" : "꺼짐")}\n";
        GameHUD.Instance.ShowNote($"[ 관제 패널 · {stage + 1}/3 단계 ]\n\n{body}\n(옥상의 레버로 이 조합을 맞춰 송신하게 하자. 관람차 위의 램프가 옥상 레버의 현재 상태다)");
        GameHUD.Instance.Seen.Add("panel");
    }
}
