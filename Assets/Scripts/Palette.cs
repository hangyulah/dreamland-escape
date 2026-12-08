using UnityEngine;

/// <summary>퍼즐 3 (회전목마) 에서 쓰는 네 가지 색. 말, 그림, 메모가 모두 같은 색을 쓴다.</summary>
public static class Palette
{
    public static readonly string[] Names = { "분홍", "하늘", "노랑", "초록" };
    public static readonly Color[] Colors =
    {
        new Color(0.95f, 0.5f, 0.65f),
        new Color(0.45f, 0.78f, 0.95f),
        new Color(0.98f, 0.85f, 0.35f),
        new Color(0.5f, 0.85f, 0.5f),
    };

    /// <summary>함정 그림("민수의 그림")에 그려진 순서. 진짜 정답은 이 순서와 다르게 뽑는다.</summary>
    public static readonly int[] DecoyOrder = { 2, 0, 3, 1 };

    /// <summary>시드에서 4가지 색의 순서(순열)를 뽑는다. 함정 그림과 같은 순서는 피한다.</summary>
    public static int[] Sequence(int seed)
    {
        var rng = new System.Random(seed);
        int[] seq;
        do
        {
            seq = new[] { 0, 1, 2, 3 };
            for (int i = 3; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (seq[i], seq[j]) = (seq[j], seq[i]);
            }
        } while (Same(seq, DecoyOrder));
        return seq;
    }

    static bool Same(int[] a, int[] b)
    {
        for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
        return true;
    }
}

/// <summary>퍼즐 4(약제실 금고), 퍼즐 5(옥상 신호)의 시드 기반 데이터.</summary>
public static class PuzzleData
{
    // 함정 단서(오래된 처방전, 지난주 점수판)에 적힌 가짜 숫자. 진짜 정답은 이와 겹치지 않게 뽑는다.
    public static readonly int[] DecoyRx = { 7, 3 };
    public static readonly int[] DecoyScore = { 1, 9 };

    /// <summary>금고 4자리. 앞 두 자리는 병원 처방전, 뒤 두 자리는 공원 점수판에 있다.</summary>
    public static int[] SafeCode(int seed)
    {
        var rng = new System.Random(seed ^ 0x5AFE);
        int[] d;
        do
        {
            d = new[] { rng.Next(1, 10), rng.Next(1, 10), rng.Next(1, 10), rng.Next(1, 10) };
        } while ((d[0] == DecoyRx[0] && d[1] == DecoyRx[1]) || (d[2] == DecoyScore[0] && d[3] == DecoyScore[1]));
        return d;
    }

    public static int SafeValue(int seed)
    {
        var d = SafeCode(seed);
        return d[0] * 1000 + d[1] * 100 + d[2] * 10 + d[3];
    }

    /// <summary>레버 3개(빨강=1, 초록=2, 파랑=4)의 목표 조합 3단계. 연속된 단계는 서로 달라야 한다.</summary>
    public static int[] SignalTargets(int seed)
    {
        var rng = new System.Random(seed ^ 0x51A1);
        var t = new int[3];
        int prev = 0;
        for (int i = 0; i < 3; i++)
        {
            int v;
            do { v = rng.Next(1, 8); } while (v == prev || v == 7);
            t[i] = v;
            prev = v;
        }
        return t;
    }

    public static readonly string[] LeverNames = { "빨강", "초록", "파랑" };
    public static readonly Color[] LeverColors =
    {
        new Color(1f, 0.25f, 0.22f), new Color(0.3f, 1f, 0.4f), new Color(0.35f, 0.5f, 1f)
    };
}

/// <summary>엔딩(합류 탈출) 장소 좌표. 병원(x≈0)과 공원(x≈100) 사이의 빈 공간에 만든다.</summary>
public static class FinaleSpots
{
    public static readonly Vector3 StartA = new Vector3(39f, 0.1f, 6f);   // 병원 플레이어: 서쪽에서 동쪽을 향해
    public static readonly Vector3 StartB = new Vector3(61f, 0.1f, 6f);   // 공원 플레이어: 동쪽에서 서쪽을 향해
    public static readonly Vector3 Meet = new Vector3(50f, 0.1f, 6f);
    public static readonly Vector3 ExitCenter = new Vector3(50f, 1.5f, 36f);
    public static readonly Vector3 ExitSize = new Vector3(10f, 4f, 8f);
    public static Bounds ExitBounds => new Bounds(ExitCenter, ExitSize);
}
