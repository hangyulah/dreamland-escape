using UnityEngine;

/// <summary>회전목마의 말. 색에 해당하는 말을 순서대로 눌러야 한다 (퍼즐 3).</summary>
public class HorseSeat : Interactable
{
    [SerializeField] int colorIndex;
    public int ColorIndex { get => colorIndex; set => colorIndex = value; }

    public override void Interact(PlayerController player)
    {
        var pm = PuzzleManager.Instance;
        if (pm == null || !pm.Ready) return;
        if (!pm.Puzzle2Solved.Value) { GameHUD.Instance.ShowToast("목마는 꿈쩍도 하지 않는다.", 2f); return; }
        if (pm.Puzzle3Solved.Value) return;
        pm.PressHorseRpc(colorIndex);
    }
}
