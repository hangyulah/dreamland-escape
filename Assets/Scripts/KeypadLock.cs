using UnityEngine;

/// <summary>병실 문 옆 번호 자물쇠. 맞는 병실 번호를 입력하면 병원 문과 공원 문이 함께 열린다.</summary>
public class KeypadLock : Interactable
{
    public override void Interact(PlayerController player)
    {
        var pm = PuzzleManager.Instance;
        if (pm == null || !pm.Ready) return;

        if (pm.Puzzle2Solved.Value)
        {
            GameHUD.Instance.ShowToast("이미 열려 있다.", 2f);
            return;
        }

        GameHUD.Instance.ShowInput("병실 번호 입력  (3자리 숫자)", text =>
        {
            if (!int.TryParse(text.Trim(), out int room))
            {
                GameHUD.Instance.ShowToast("숫자를 입력하세요.", 2f);
                return;
            }
            pm.SubmitRoomRpc(room);
        });
    }
}
