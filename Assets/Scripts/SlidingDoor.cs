using UnityEngine;

/// <summary>퍼즐이 풀리면 위로 올라가며 열리는 문. 어떤 퍼즐에 반응할지는 trigger로 정한다.</summary>
public class SlidingDoor : MonoBehaviour
{
    public enum Trigger { Radio, Patient, Puzzle3, Puzzle4 }

    [SerializeField] Trigger trigger = Trigger.Radio;
    [SerializeField] Vector3 openOffset = new Vector3(0, 3.2f, 0);
    [SerializeField] float speed = 2f;

    Vector3 closedPos;

    void Awake() => closedPos = transform.position;

    public bool IsOpen
    {
        get
        {
            var pm = PuzzleManager.Instance;
            if (pm == null || !pm.Ready) return false;
            switch (trigger)
            {
                case Trigger.Radio: return pm.RadioConnected.Value;
                case Trigger.Patient: return pm.Puzzle2Solved.Value;
                case Trigger.Puzzle3: return pm.Puzzle3Solved.Value;
                default: return pm.Puzzle4Solved.Value;
            }
        }
    }

    void Update()
    {
        var target = IsOpen ? closedPos + openOffset : closedPos;
        transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);
    }
}
