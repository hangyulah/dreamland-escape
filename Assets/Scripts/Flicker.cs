using UnityEngine;

/// <summary>고장 난 형광등처럼 깜빡이는 조명. 연결된 발광 렌더러도 함께 어두워진다.</summary>
public class Flicker : MonoBehaviour
{
    [SerializeField] Light target;
    [SerializeField] Renderer glowRenderer;
    [SerializeField] Color glowColor = Color.white;
    [SerializeField, Range(0f, 1f)] float instability = 0.5f;
    [SerializeField] float seed;

    float baseIntensity;
    float blackoutUntil;
    MaterialPropertyBlock block;
    static readonly int EmissionId = Shader.PropertyToID("_Emission");

    void Awake()
    {
        if (target == null) target = GetComponentInChildren<Light>();
        if (target != null) baseIntensity = target.intensity;
        block = new MaterialPropertyBlock();
        if (seed == 0f) seed = Random.value * 100f;
    }

    void Update()
    {
        float t = Time.time;
        float level = 0.85f + 0.15f * Mathf.PerlinNoise(seed, t * 3f);

        if (t > blackoutUntil && Random.value < instability * 0.6f * Time.deltaTime)
            blackoutUntil = t + Random.Range(0.05f, 0.35f);
        if (t < blackoutUntil) level *= Random.value < 0.5f ? 0.05f : 0.5f;

        if (target != null) target.intensity = baseIntensity * level;
        if (glowRenderer != null)
        {
            glowRenderer.GetPropertyBlock(block);
            block.SetColor(EmissionId, glowColor * level);
            glowRenderer.SetPropertyBlock(block);
        }
    }
}
