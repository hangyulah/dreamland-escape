using UnityEngine;

/// <summary>
/// 금고 번호의 절반이 적힌 종이. part 0 = 병원 처방전(앞 두 자리), part 1 = 공원 점수판(뒤 두 자리).
/// decoy 는 낡은 가짜 (함정).
/// </summary>
public class SafeNote : Interactable
{
    public int part;
    public bool decoy;

    public override void Interact(PlayerController player)
    {
        var pm = PuzzleManager.Instance;
        if (pm == null || !pm.Ready || pm.Puzzle45Seed.Value == 0) return;

        int[] code = PuzzleData.SafeCode(pm.Puzzle45Seed.Value);
        int a, b;
        if (decoy) { var d = part == 0 ? PuzzleData.DecoyRx : PuzzleData.DecoyScore; a = d[0]; b = d[1]; }
        else { a = code[part * 2]; b = code[part * 2 + 1]; }

        if (part == 0)
        {
            GameHUD.Instance.ShowNote(decoy
                ? $"[ 처방전 (2011년) ]\n\n오래되어 누렇게 바랜 처방전.\n\n약품 번호  {a}  {b}\n\n(날짜가 너무 오래됐다. 이건 아닌 것 같다)"
                : $"[ 처방전 (최근) ]\n\n약품 번호  {a}  {b}  ·  ·\n\n뒤의 두 칸은 얼룩져서 읽을 수 없다.\n('개봉하려면 앞 두 자리와 뒤 두 자리가 필요하다')");
            if (!decoy) GameHUD.Instance.Seen.Add("rx");
        }
        else
        {
            GameHUD.Instance.ShowNote(decoy
                ? $"[ 지난주 점수판 ]\n\n최고 기록   {a}  {b}\n\n(지난주 것이다. 최근 기록은 아니다)"
                : $"[ 이번 주 점수판 ]\n\n최고 기록   ·  ·  {a}  {b}\n\n앞의 두 칸은 지워져 있다.\n(이 숫자를 병원 쪽에 알려주자)");
            if (!decoy) GameHUD.Instance.Seen.Add("score");
        }
    }
}
