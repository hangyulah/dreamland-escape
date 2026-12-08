using UnityEngine;

/// <summary>E키로 상호작용 가능한 오브젝트의 기반 클래스.</summary>
public abstract class Interactable : MonoBehaviour
{
    [SerializeField] string prompt = "상호작용";
    public virtual string Prompt => prompt;
    public abstract void Interact(PlayerController player);
}
