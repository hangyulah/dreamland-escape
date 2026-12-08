using UnityEngine;

/// <summary>천천히 도는 오브젝트 (관람차, 회전목마 등).</summary>
public class Rotator : MonoBehaviour
{
    [SerializeField] Vector3 axis = Vector3.up;
    [SerializeField] float degreesPerSecond = 6f;

    void Update() => transform.Rotate(axis, degreesPerSecond * Time.deltaTime, Space.Self);
}
