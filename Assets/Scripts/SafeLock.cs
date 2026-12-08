using UnityEngine;

/// <summary>약제실 금고. 4자리 숫자를 입력한다 (퍼즐 4).</summary>
public class SafeLock : Interactable
{
    public override void Interact(PlayerController player)
    {
        var pm = PuzzleManager.Instance;
        if (pm == null || !pm.Ready) return;
        if (pm.Puzzle4Solved.Value) { GameHUD.Instance.ShowToast("금고는 이미 열려 있다.", 2f); return; }

        GameHUD.Instance.ShowInput("금고 번호 입력  (4자리 숫자)", text =>
        {
            if (!int.TryParse(text.Trim(), out int code)) { GameHUD.Instance.ShowToast("숫자를 입력하세요.", 2f); return; }
            pm.SubmitSafeRpc(code);
        });
    }
}
