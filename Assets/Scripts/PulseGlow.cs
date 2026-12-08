using UnityEngine;

/// <summary>상호작용 가능한 단서 오브젝트를 은은하게 맥동하는 빛으로 눈에 띄게 한다.</summary>
public class PulseGlow : MonoBehaviour
{
    [SerializeField] Color color = new Color(1f, 0.8f, 0.3f);
    [SerializeField] float speed = 1.6f;
    [SerializeField] float min = 0.15f;
    [SerializeField] float max = 0.9f;

    Renderer rend;
    MaterialPropertyBlock block;
    static readonly int EmissionId = Shader.PropertyToID("_Emission");

    void Awake()
    {
        rend = GetComponent<Renderer>();
        block = new MaterialPropertyBlock();
    }

    void Update()
    {
        if (rend == null) return;
        float k = Mathf.Lerp(min, max, 0.5f + 0.5f * Mathf.Sin(Time.time * speed));
        rend.GetPropertyBlock(block);
        block.SetColor(EmissionId, color * k);
        rend.SetPropertyBlock(block);
    }
}
