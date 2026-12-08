using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 이름이 붙은 구역. 플레이어가 들어가면 구역 이름이 표시되고,
/// ZoneClue 로 묶인 단서는 해당 구역 안에서만 나타난다.
/// </summary>
public class Zone : MonoBehaviour
{
    public static readonly List<Zone> All = new List<Zone>();

    public string id = "";
    public string displayName = "";
    public Bounds bounds;           // 월드 좌표 (씬 빌드 시 설정)

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    public static Zone At(Vector3 p)
    {
        foreach (var z in All)
            if (z.bounds.Contains(p)) return z;
        return null;
    }
}
