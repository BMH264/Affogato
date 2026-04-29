using Unity.VisualScripting;
using UnityEngine;

[RequireComponent(typeof(PhysicalObject), typeof(SpriteRenderer))]
public class ProjectileController : MonoBehaviour
{
    [Header("Trajectory")]
    private PhysicalObject physicalObject;
    private Vector2 velocity;
    private Vector2 input => new Vector2(0f, Mathf.Sign(velocity.y));
    private float gravity;

    [Header("Damage")]
    private AttackInfo attackInfo;
    private int facingDireioctnX => (int)Mathf.Sign(transform.localScale.x);

    #region MonoBehaviour
    private void Awake()
    {
        physicalObject = GetComponent<PhysicalObject>();
    }
    private void Update()
    {
        velocity.y += gravity * Time.deltaTime;
        physicalObject.Move(velocity * Time.deltaTime, input);

        //Collision Check
    }
    #endregion


    public void CommenceFiring(Vector2 _positition, AttackInfo _attackInfo, Vector2 _initialVelocity, float _gravity = 0f)
    {
        transform.position = _positition;

        attackInfo = _attackInfo;
        velocity = _initialVelocity;
        gravity = _gravity;
    }
}
