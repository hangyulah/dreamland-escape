using System.Text;
using UnityEngine;

/// <summary>병원 진료 기록 서랍장. 환자 번호 → 병실 번호 명부가 나온다.</summary>
public class RecordsCabinet : Interactable
{
    public override void Interact(PlayerController player)
    {
        var pm = PuzzleManager.Instance;
        if (pm == null || !pm.Ready || pm.PatientSeed.Value == 0) return;

        PatientData.Generate(pm.PatientSeed.Value, out var ids, out var rooms, out _);

        var sb = new StringBuilder("[ 입원 환자 명부 ]\n\n");
        for (int i = 0; i < PatientData.Count; i++)
            sb.AppendLine($"환자 No. {ids[i]}   →   {rooms[i]}호");
        sb.Append("\n(상대가 알려준 번호를 찾아보자)");

        GameHUD.Instance.ShowNote(sb.ToString());
    }
}
