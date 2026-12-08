using UnityEngine;

/// <summary>
/// 신호 램프 3개 (빨강/초록/파랑). mode Echo = 옥상 레버의 현재 상태를 그대로 보여 준다 (공원에서도 보임).
/// mode Target = 이번 단계에서 맞춰야 할 목표 조합을 보여 준다 (관제 패널).
/// </summary>
public class SignalLamps : MonoBehaviour
{
    public enum Mode { Echo, Target }
    public Mode mode;
    public Renderer[] lamps;

    void Update()
    {
        var pm = PuzzleManager.Instance;
        if (pm == null || !pm.Ready || lamps == null) return;

        int mask = 0;
        if (mode == Mode.Echo) mask = pm.LeverMask.Value;
        else if (pm.Puzzle45Seed.Value != 0 && !pm.Puzzle5Solved.Value)
        {
            var t = PuzzleData.SignalTargets(pm.Puzzle45Seed.Value);
            mask = t[Mathf.Clamp(pm.SignalStage.Value, 0, t.Length - 1)];
        }
        else if (pm.Puzzle5Solved.Value) mask = 7;

        for (int i = 0; i < lamps.Length; i++)
        {
            if (lamps[i] == null) continue;
            bool on = (mask & (1 << i)) != 0;
            var block = new MaterialPropertyBlock();
            lamps[i].GetPropertyBlock(block);
            block.SetColor("_Emission", on ? PuzzleData.LeverColors[i] * 3f : PuzzleData.LeverColors[i] * 0.05f);
            block.SetColor("_Color", on ? PuzzleData.LeverColors[i] : PuzzleData.LeverColors[i] * 0.25f);
            lamps[i].SetPropertyBlock(block);
        }
    }
}
