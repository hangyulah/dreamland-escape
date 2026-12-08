using UnityEngine;

/// <summary>옥상 송신 버튼. 현재 레버 조합을 관제 패널로 보낸다.</summary>
public class SendButton : Interactable
{
    public override void Interact(PlayerController player)
    {
        var pm = PuzzleManager.Instance;
        if (pm == null || !pm.Ready || pm.Puzzle5Solved.Value) return;
        pm.SendSignalRpc();
        GameHUD.Instance.ShowToast("신호를 보냈다.", 1.5f);
    }
}
