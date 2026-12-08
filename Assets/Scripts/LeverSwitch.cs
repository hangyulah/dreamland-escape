using UnityEngine;

/// <summary>옥상 레버 (퍼즐 5). 빨강/초록/파랑 중 하나를 올리거나 내린다.</summary>
public class LeverSwitch : Interactable
{
    public int index;
    public Transform handle;

    public override void Interact(PlayerController player)
    {
        var pm = PuzzleManager.Instance;
        if (pm == null || !pm.Ready) return;
        if (pm.Puzzle5Solved.Value) return;
        pm.ToggleLeverRpc(index);
    }

    void Update()
    {
        var pm = PuzzleManager.Instance;
        if (handle == null || pm == null || !pm.Ready) return;
        bool on = (pm.LeverMask.Value & (1 << index)) != 0;
        var target = Quaternion.Euler(on ? -40f : 40f, 0, 0);
        handle.localRotation = Quaternion.Slerp(handle.localRotation, target, 10f * Time.deltaTime);
    }
}
