using UnityEngine;
using Unity.Netcode;

/// <summary>
/// 소리 전부를 코드로 합성해서 재생한다 (외부 음원 파일 없음).
///  - 배경음: 병원(낮은 웅웅거림 + 물방울) / 공원(바람 + 오르골) / 엔딩(따뜻한 오르골 + 패드)
///  - 효과음: 발소리, 상호작용, 퍼즐 진행 차임
/// 런타임에 스스로 만들어지므로 씬 재생성이 필요 없다. M 키로 음소거.
/// </summary>
public class GameAudio : MonoBehaviour
{
    public static GameAudio I { get; private set; }

    const int SR = 22050;
    AudioSource ambHospital, ambPark, ambFinale, sfx, steps;
    AudioClip[] stepClips;
    AudioClip clickClip, chimeClip;
    bool muted;

    Vector3 lastPos;
    bool hasLast;
    float stepDist, lastProgress;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (I != null) return;
        var go = new GameObject("GameAudio");
        DontDestroyOnLoad(go);
        I = go.AddComponent<GameAudio>();
    }

    public static void Click() { if (I != null) I.PlaySfx(I.clickClip, 0.5f, Random.Range(0.95f, 1.05f)); }

    void Awake()
    {
        ambHospital = MakeLoop("AmbHospital", MakeHospitalAmbience());
        ambPark = MakeLoop("AmbPark", MakeParkAmbience(false));
        ambFinale = MakeLoop("AmbFinale", MakeParkAmbience(true));
        sfx = NewSource("Sfx", false);
        steps = NewSource("Steps", false);

        stepClips = new[] { MakeStep(1), MakeStep(2), MakeStep(3) };
        clickClip = MakeClick();
        chimeClip = MakeChime();
    }

    AudioSource NewSource(string n, bool loop)
    {
        var s = new GameObject(n).AddComponent<AudioSource>();
        s.transform.SetParent(transform, false);
        s.loop = loop; s.playOnAwake = false; s.spatialBlend = 0f;
        return s;
    }

    AudioSource MakeLoop(string n, AudioClip clip)
    {
        var s = NewSource(n, true);
        s.clip = clip; s.volume = 0f;
        s.Play();
        return s;
    }

    void PlaySfx(AudioClip c, float vol, float pitch = 1f)
    {
        if (c == null || muted) return;
        sfx.pitch = pitch;
        sfx.PlayOneShot(c, vol);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.M)) muted = !muted;

        var pm = PuzzleManager.Instance;
        bool ending = pm != null && pm.Ready && pm.EndingStage.Value >= 1;
        bool spawned = PlayerController.LocalSpawned;
        bool hospital = PlayerController.LocalRole == PlayerController.Role.Hospital;

        float k = Time.unscaledDeltaTime * 0.8f;   // 약 1.2초 크로스페이드
        float m = muted ? 0f : 1f;
        ambHospital.volume = Mathf.MoveTowards(ambHospital.volume, spawned && !ending && hospital ? 0.55f * m : 0f, k);
        ambPark.volume = Mathf.MoveTowards(ambPark.volume, spawned && !ending && !hospital ? 0.5f * m : 0f, k);
        ambFinale.volume = Mathf.MoveTowards(ambFinale.volume, spawned && ending ? 0.5f * m : 0f, k);

        if (!spawned) { hasLast = false; return; }

        // 퍼즐 진행 차임
        if (pm != null && pm.Ready)
        {
            float prog = (pm.RadioConnected.Value ? 1 : 0) + (pm.Puzzle2Solved.Value ? 1 : 0) + (pm.Puzzle3Solved.Value ? 1 : 0)
                       + (pm.Puzzle4Solved.Value ? 1 : 0) + (pm.Puzzle5Solved.Value ? 1 : 0) + pm.SignalStage.Value + pm.EndingStage.Value;
            if (prog > lastProgress) PlaySfx(chimeClip, 0.7f);
            lastProgress = prog;
        }

        FootstepUpdate();
    }

    void FootstepUpdate()
    {
        var nm = NetworkManager.Singleton;
        var player = nm != null && nm.LocalClient != null ? nm.LocalClient.PlayerObject : null;
        if (player == null) { hasLast = false; return; }

        var p = player.transform.position;
        if (!hasLast) { lastPos = p; hasLast = true; return; }
        var d = p - lastPos; d.y = 0f;
        lastPos = p;
        float dist = d.magnitude;
        if (dist > 3f) return;   // 순간이동은 걸음으로 치지 않는다

        stepDist += dist;
        if (stepDist >= 1.9f)
        {
            stepDist = 0f;
            if (!muted)
            {
                steps.pitch = Random.Range(0.88f, 1.08f);
                steps.PlayOneShot(stepClips[Random.Range(0, stepClips.Length)], 0.55f);
            }
        }
    }

    /// <summary>검사용: 합성한 소리를 WAV로 저장하고 최대 진폭/평균 크기를 로그로 찍는다 (1.0 넘으면 소리가 깨진다).</summary>
    public static void DumpWavs(string dir)
    {
        System.IO.Directory.CreateDirectory(dir);
        var clips = new[] { MakeHospitalAmbience(), MakeParkAmbience(false), MakeParkAmbience(true), MakeStep(1), MakeClick(), MakeChime() };
        foreach (var c in clips)
        {
            var data = new float[c.samples];
            c.GetData(data, 0);
            float peak = 0f; double sum = 0;
            foreach (var v in data) { peak = Mathf.Max(peak, Mathf.Abs(v)); sum += v * v; }
            Debug.Log($"[AUDIO] {c.name} len={c.length:F1}s peak={peak:F2} rms={Mathf.Sqrt((float)(sum / data.Length)):F3}");
            using (var fs = new System.IO.FileStream(System.IO.Path.Combine(dir, c.name + ".wav"), System.IO.FileMode.Create))
            using (var w = new System.IO.BinaryWriter(fs))
            {
                int bytes = data.Length * 2;
                w.Write(new[] { 'R', 'I', 'F', 'F' }); w.Write(36 + bytes); w.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
                w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(SR); w.Write(SR * 2); w.Write((short)2); w.Write((short)16);
                w.Write(new[] { 'd', 'a', 't', 'a' }); w.Write(bytes);
                foreach (var v in data) w.Write((short)(Mathf.Clamp(v, -1f, 1f) * 32767f));
            }
        }
    }

    // ───────────── 합성 ─────────────
    static AudioClip ToClip(string name, float[] data)
    {
        var c = AudioClip.Create(name, data.Length, 1, SR, false);
        c.SetData(data, 0);
        return c;
    }

    /// <summary>꼬리를 머리에 겹쳐서 이음새 없이 반복되게 만든다.</summary>
    static float[] MakeSeamless(float[] raw, int fade)
    {
        int n = raw.Length - fade;
        var o = new float[n];
        System.Array.Copy(raw, o, n);
        for (int i = 0; i < fade; i++)
        {
            float w = (float)i / fade;
            o[i] = raw[i] * w + raw[n + i] * (1f - w);
        }
        return o;
    }

    static void AddNote(float[] buf, int start, float freq, float amp, float dur, float bright = 1f)
    {
        int len = Mathf.Min((int)(dur * SR), buf.Length - start);
        for (int i = 0; i < len; i++)
        {
            float t = (float)i / SR;
            float env = Mathf.Exp(-t * 3.6f) * Mathf.Min(1f, t * 400f);
            float s = Mathf.Sin(2f * Mathf.PI * freq * t)
                    + 0.38f * bright * Mathf.Sin(2f * Mathf.PI * freq * 2f * t) * Mathf.Exp(-t * 6f)
                    + 0.12f * bright * Mathf.Sin(2f * Mathf.PI * freq * 3.01f * t) * Mathf.Exp(-t * 9f);
            buf[start + i] += s * env * amp;
        }
    }

    static AudioClip MakeHospitalAmbience()
    {
        const float len = 14f; const int fade = SR / 2;
        int n = (int)(len * SR) + fade;
        var d = new float[n];
        var rng = new System.Random(11);
        float brown = 0f, lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / SR;
            float swell = 0.65f + 0.35f * Mathf.Sin(2f * Mathf.PI * t / 7f);
            float hum = 0.5f * Mathf.Sin(2f * Mathf.PI * 55f * t) + 0.25f * Mathf.Sin(2f * Mathf.PI * 110f * t) + 0.1f * Mathf.Sin(2f * Mathf.PI * 165f * t);
            brown = brown * 0.996f + ((float)rng.NextDouble() * 2f - 1f) * 0.04f;
            lp += (brown - lp) * 0.2f;
            d[i] = (hum * 0.16f * swell + lp * 0.4f);
        }
        // 멀리서 떨어지는 물방울 / 낮은 쿵 소리
        foreach (var (sec, f) in new[] { (2.3f, 1500f), (6.1f, 1150f), (9.4f, 1700f), (12.0f, 1250f) })
        {
            int s0 = (int)(sec * SR);
            for (int i = 0; i < SR / 3 && s0 + i < n; i++)
            {
                float t = (float)i / SR;
                d[s0 + i] += Mathf.Sin(2f * Mathf.PI * (f - 500f * t) * t) * Mathf.Exp(-t * 18f) * 0.16f;
            }
        }
        var thump = (int)(7.7f * SR);
        for (int i = 0; i < SR / 2 && thump + i < n; i++)
        {
            float t = (float)i / SR;
            d[thump + i] += Mathf.Sin(2f * Mathf.PI * 48f * t) * Mathf.Exp(-t * 7f) * 0.35f;
        }
        return ToClip("ambHospital", MakeSeamless(d, fade));
    }

    static AudioClip MakeParkAmbience(bool finale)
    {
        const float len = 16f; const int fade = SR / 2;
        int n = (int)(len * SR) + fade;
        var d = new float[n];
        var rng = new System.Random(finale ? 41 : 23);
        float a = 0f, b = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / SR;
            float gust = 0.25f + 0.75f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * t / 8f + (finale ? 1f : 0f)), 2f);
            float w = (float)rng.NextDouble() * 2f - 1f;
            a += (w - a) * 0.05f; b += (a - b) * 0.08f;
            d[i] = b * 2.4f * gust * (finale ? 0.5f : 1f);
        }
        // 오르골 멜로디 (공원: 단조 / 엔딩: 장조)
        float[] mel = finale
            ? new[] { 523f, 659f, 784f, 659f, 587f, 698f, 523f, 0f, 523f, 659f, 784f, 1047f, 988f, 784f, 659f, 0f }
            : new[] { 440f, 523f, 659f, 523f, 494f, 587f, 440f, 0f, 440f, 523f, 659f, 880f, 831f, 659f, 523f, 0f };
        for (int k = 0; k < mel.Length; k++)
        {
            if (mel[k] <= 0f) continue;
            float detune = finale ? 1f : (k % 5 == 3 ? 0.985f : 1f);   // 공원은 가끔 음이 살짝 어긋난다
            AddNote(d, (int)(k * 1.0f * SR), mel[k] * detune, finale ? 0.2f : 0.17f, 1.6f);
        }
        if (finale)   // 따뜻한 패드 (C 화음)
        {
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                float sw = 0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * t / 8f);
                d[i] += (Mathf.Sin(2f * Mathf.PI * 130.81f * t) + 0.7f * Mathf.Sin(2f * Mathf.PI * 196f * t) + 0.5f * Mathf.Sin(2f * Mathf.PI * 329.63f * t)) * 0.05f * sw;
            }
        }
        return ToClip(finale ? "ambFinale" : "ambPark", MakeSeamless(d, fade));
    }

    static AudioClip MakeStep(int seed)
    {
        int n = (int)(0.16f * SR);
        var d = new float[n];
        var rng = new System.Random(seed * 17);
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / SR;
            float w = (float)rng.NextDouble() * 2f - 1f;
            lp += (w - lp) * (0.25f + 0.05f * seed);
            d[i] = (lp * Mathf.Exp(-t * 45f) * 0.7f + Mathf.Sin(2f * Mathf.PI * (62f + seed * 6f) * t) * Mathf.Exp(-t * 28f) * 0.5f);
        }
        return ToClip("step" + seed, d);
    }

    static AudioClip MakeClick()
    {
        int n = (int)(0.14f * SR);
        var d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / SR;
            d[i] = Mathf.Sin(2f * Mathf.PI * (760f - 900f * t) * t) * Mathf.Exp(-t * 32f) * 0.4f
                 + (i < 60 ? 0.25f * (1f - i / 60f) : 0f);
        }
        return ToClip("click", d);
    }

    static AudioClip MakeChime()
    {
        int n = (int)(1.5f * SR);
        var d = new float[n];
        float[] f = { 523.25f, 659.25f, 783.99f, 1046.5f };
        for (int k = 0; k < f.Length; k++) AddNote(d, (int)(k * 0.12f * SR), f[k], 0.28f, 1.2f);
        return ToClip("chime", d);
    }
}
