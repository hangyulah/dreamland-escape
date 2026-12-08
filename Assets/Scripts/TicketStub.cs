using UnityEngine;

/// <summary>놀이공원에 떨어진 찢어진 자유이용권. 환자 번호가 적혀 있다 (병원 쪽에 알려줘야 함).</summary>
public class TicketStub : Interactable
{
    public override void Interact(PlayerController player)
    {
        var pm = PuzzleManager.Instance;
        if (pm == null || !pm.Ready || pm.PatientSeed.Value == 0) return;

        PatientData.Generate(pm.PatientSeed.Value, out var ids, out _, out int target);
        GameHUD.Instance.ShowNote(
            "[ 찢어진 자유이용권 ]\n\n" +
            "이름 칸은 찢겨 나가고\n" +
            "번호만 남아 있다.\n\n" +
            $"No.  {ids[target]}\n\n" +
            "(이 번호를 병원 쪽에 알려주자)");
    }
}
