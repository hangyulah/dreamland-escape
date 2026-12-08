using UnityEngine;

/// <summary>
/// 아이가 그린 그림. 네 가지 색의 순서가 그려져 있다.
/// 진짜 그림(하나)은 서버가 뽑은 순서를, 함정 그림(민수)은 고정된 가짜 순서를 보여준다.
/// </summary>
public class ColorDrawing : Interactable
{
    public string artist = "하나";
    public bool decoy;
    public Renderer[] squares;   // 그림 속 색 네모 4개 (런타임에 색을 칠한다)

    int[] Order()
    {
        if (decoy) return Palette.DecoyOrder;
        var pm = PuzzleManager.Instance;
        return pm != null && pm.Ready && pm.ColorSeed.Value != 0 ? Palette.Sequence(pm.ColorSeed.Value) : null;
    }

    void Update()
    {
        var order = Order();
        if (order == null || squares == null) return;
        for (int i = 0; i < squares.Length && i < order.Length; i++)
        {
            if (squares[i] == null) continue;
            var block = new MaterialPropertyBlock();
            squares[i].GetPropertyBlock(block);
            block.SetColor("_Color", Palette.Colors[order[i]]);
            squares[i].SetPropertyBlock(block);
        }
    }

    public override void Interact(PlayerController player)
    {
        var order = Order();
        if (order == null) return;

        var colors = new Color[order.Length];
        for (int i = 0; i < order.Length; i++) colors[i] = Palette.Colors[order[i]];

        string body = decoy
            ? "삐뚤빼뚤한 글씨로 '민수'라고 적혀 있다.\n\n목마 네 마리를 이 순서로 그렸다."
            : $"'{artist}'라고 적힌 그림이다.\n\n목마 네 마리를 이 순서로 그렸다.";
        GameHUD.Instance.ShowColors($"[ {artist}의 그림 ]\n\n{body}", colors);
    }
}
