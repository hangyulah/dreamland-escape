using System.Globalization;
using UnityEngine;

/// <summary>놀이공원 매표소 무전기. 주파수를 입력해 병원과 연결한다.</summary>
public class RadioDial : Interactable
{
    public override void Interact(PlayerController player)
    {
        var pm = PuzzleManager.Instance;
        if (pm == null || !pm.Ready) return;

        if (pm.RadioConnected.Value)
        {
            GameHUD.Instance.ShowToast("이미 연결되어 있다.", 2f);
            return;
        }

        GameHUD.Instance.ShowInput("무전기 주파수 입력  (예: 103.4)", text =>
        {
            text = text.Trim().Replace(',', '.');
            if (!float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float mhz))
            {
                GameHUD.Instance.ShowToast("숫자를 입력하세요.", 2f);
                return;
            }
            pm.SubmitFrequencyRpc(Mathf.RoundToInt(mhz * 10f));
        });
    }
}
