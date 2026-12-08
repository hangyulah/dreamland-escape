using UnityEngine;

/// <summary>이동 속도에 맞춰 팔다리를 흔드는 간단한 걷기 애니메이션 (플레이어 루트의 이동량으로 판단).</summary>
public class AvatarAnimator : MonoBehaviour
{
    Transform legL, legR, armL, armR;
    Vector3 last;
    float phase, speed;

    Animation anim;   // 리깅된 모델이면 이 클립(걷기)을 이동 속도에 맞춰 재생한다

    void Awake()
    {
        legL = transform.Find("LegL"); legR = transform.Find("LegR");
        armL = transform.Find("ArmL"); armR = transform.Find("ArmR");
        anim = GetComponentInChildren<Animation>(true);
    }

    void OnEnable()
    {
        last = transform.position;
        if (anim != null && anim.clip != null)
        {
            anim.clip.wrapMode = WrapMode.Loop;
            anim.wrapMode = WrapMode.Loop;
            anim.cullingType = AnimationCullingType.AlwaysAnimate;
            anim.Play(anim.clip.name);
        }
    }

    void LateUpdate()
    {
        var p = transform.position;
        var d = p - last;
        d.y = 0f;
        float v = Time.deltaTime > 0f ? d.magnitude / Time.deltaTime : 0f;
        last = p;
        if (v > 20f) v = 0f; // 순간이동은 걷기로 치지 않는다

        speed = Mathf.Lerp(speed, Mathf.Clamp01(v / 4f), 10f * Time.deltaTime);
        phase += v * 2.2f * Time.deltaTime;
        if (anim != null && anim.clip != null)
        {
            var st = anim[anim.clip.name];
            if (st != null) st.speed = speed;   // 멈추면 포즈도 멈춘다
            return;
        }
        float swing = Mathf.Sin(phase * Mathf.PI) * 38f * speed;

        if (legL) legL.localRotation = Quaternion.Euler(swing, 0, 0);
        if (legR) legR.localRotation = Quaternion.Euler(-swing, 0, 0);
        if (armL) armL.localRotation = Quaternion.Euler(-swing * 0.8f, 0, 2f);
        if (armR) armR.localRotation = Quaternion.Euler(swing * 0.8f, 0, -2f);
    }
}
