using UnityEngine;

/// <summary>
/// 단서 묶음 하나를 "맞는 구역 + 맞는 단계"에서만 보이게/만질 수 있게 한다.
/// 엉뚱한 곳에서는 단서(와 문제) 자체가 존재하지 않는 것처럼 보인다.
/// </summary>
public class ZoneClue : MonoBehaviour
{
    public string zoneId = "";
    public bool needRadio = true;      // 무전 연결 이후에만 등장
    public int needPuzzle;             // 0이면 무관, n이면 퍼즐 n을 푼 뒤에만 등장

    Renderer[] renderers;
    Collider[] colliders;
    Light[] lights;
    ParticleSystem[] particles;
    bool? shown;
    float nextCheck;

    public bool Visible { get; private set; }

    void Awake()
    {
        renderers = GetComponentsInChildren<Renderer>(true);
        colliders = GetComponentsInChildren<Collider>(true);
        lights = GetComponentsInChildren<Light>(true);
        particles = GetComponentsInChildren<ParticleSystem>(true);
    }

    void Update()
    {
        if (Time.unscaledTime < nextCheck) return;
        nextCheck = Time.unscaledTime + 0.15f;

        bool vis = PlayerController.LocalSpawned && PlayerController.CurrentZoneId == zoneId;
        if (needRadio)
        {
            var pm = PuzzleManager.Instance;
            vis &= pm != null && pm.Ready && pm.RadioConnected.Value;
        }
        if (needPuzzle > 0)
        {
            var pm = PuzzleManager.Instance;
            vis &= pm != null && pm.Ready && pm.Solved(needPuzzle);
        }
        Visible = vis;
        if (shown == vis) return;
        shown = vis;

        foreach (var r in renderers) if (r != null) r.enabled = vis;
        foreach (var c in colliders) if (c != null) c.enabled = vis;
        foreach (var l in lights) if (l != null) l.enabled = vis;
        foreach (var p in particles)
        {
            if (p == null) continue;
            var em = p.emission; em.enabled = vis;
            if (!vis) p.Clear();
        }
    }
}
