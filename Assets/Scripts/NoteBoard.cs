using UnityEngine;

/// <summary>병원 게시판. 읽으면 무전 주파수가 나온다 (상대에게 읽어줘야 함).</summary>
public class NoteBoard : Interactable
{
    public override void Interact(PlayerController player)
    {
        var pm = PuzzleManager.Instance;
        if (pm == null || !pm.Ready || pm.RadioFrequency.Value == 0)
        {
            GameHUD.Instance.ShowNote("게시판이 먼지에 덮여 읽을 수 없다...\n(접속 중)");
            return;
        }

        float mhz = pm.RadioFrequency.Value / 10f;
        GameHUD.Instance.ShowNote(
            "[ 비상 연락 안내 ]\n\n" +
            "정전 시 공원 매표소 무전기와 교신할 것.\n\n" +
            $"주파수 :  {mhz:0.0} MHz\n\n" +
            "(이 숫자를 상대방에게 알려주자)");
    }
}
