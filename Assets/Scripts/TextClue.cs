using UnityEngine;

/// <summary>고정된 글을 보여주는 단서: 안내도, 보호자 메모, 함정(가짜) 단서 등.</summary>
public class TextClue : Interactable
{
    [TextArea(3, 20)] public string text = "";
    public bool needRadio;                 // 무전 연결 전에는 읽을 수 없다
    public string lockedText = "불이 나가 있어 읽을 수 없다.";
    public string flag = "";               // 읽었음을 HUD 목표에 알리는 이름

    public override void Interact(PlayerController player)
    {
        var pm = PuzzleManager.Instance;
        if (needRadio && (pm == null || !pm.Ready || !pm.RadioConnected.Value))
        {
            GameHUD.Instance.ShowToast(lockedText, 2.5f);
            return;
        }
        GameHUD.Instance.ShowNote(text);
        if (!string.IsNullOrEmpty(flag)) GameHUD.Instance.Seen.Add(flag);
    }
}
