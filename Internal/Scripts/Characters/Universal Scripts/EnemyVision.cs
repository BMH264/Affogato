using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class EnemyVision : MonoBehaviour
{
    private Collider2D col;
    public System.Action onTargetDetected;
    public bool isTargetInRange {  get; private set; }

    private void Awake()
    {
        col = GetComponent<Collider2D>();
    }
    private void OnTriggerEnter2D(Collider2D playerLayer)
    {
        isTargetInRange = true;
    }

    private void OnTriggerExit2D(Collider2D playerLayer)
    {
        isTargetInRange = false;
    }
}
