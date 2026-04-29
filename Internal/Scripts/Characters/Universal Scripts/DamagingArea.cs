using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider2D), typeof(Rigidbody2D))]
public class DamagingArea : MonoBehaviour
{
    //Seperate actual targets and previous targets in immunity time.
    private HashSet<IDamageable> targetsInRange = new HashSet<IDamageable>();
    private Dictionary<IDamageable, float> invincibleIDamageables = new Dictionary<IDamageable, float>();

    private List<IDamageable> iterationBuffer = new List<IDamageable>();

    private Collider2D col;
    public bool isColliderActive => col != null && col.enabled;

    private float currentTime;
    
    public float LastDealDamageTime { get; private set; } = float.NegativeInfinity;

    #region MonoBehaviour
    private void Awake()
    {
        if (col == null)
            col = GetComponent<Collider2D>();

        col.isTrigger = true;
        col.enabled = true;
        Clear();

        // Simulated must be true or this body does not participate in physics/triggers (prefabs may leave it off).
        Rigidbody2D rb = GetComponent<Rigidbody2D>();
        if (rb != null)
            rb.simulated = true;
    }
    private void Update()
    {
        currentTime += Time.deltaTime;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        IDamageable damageable = collision.GetComponent<IDamageable>();
 
        if (damageable != null) {
            targetsInRange.Add(damageable);
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        IDamageable damageable = collision.GetComponent<IDamageable>();
        if (targetsInRange.Contains(damageable)) {
            targetsInRange.Remove(damageable);
        }
    }

    private void OnDisable()
    {
        Clear();
    }
    #endregion

    #region Deal Damage Methods
    public AttackResult DealDamage(AttackInfo _attackInfo, float _immunityTime, bool _checkDeath = true)
    {
        AttackResult finalAttackResult = AttackResult.Missed;

        LastDealDamageTime = Time.time;

        iterationBuffer.Clear();
        iterationBuffer.AddRange(targetsInRange);

        foreach(IDamageable damageable in iterationBuffer) {

            //#0 Ignore if target is ally.
            if(damageable.AllyMarker == _attackInfo.allyMarker) {
                continue;
            }
            
            //#1 Skip or reset if target is in immunity period.
            if (invincibleIDamageables.ContainsKey(damageable)) {
                if (currentTime < invincibleIDamageables[damageable]) {
                     //#2 Still within immunity window; skip.
                    continue;
                }
                else {
                    //#3 Immunity expired; remove to allow re-damage below.
                    invincibleIDamageables.Remove(damageable);
                }
            }

            //#4 Register immunity window for this hit.
            float immunityExpireTime = currentTime + _immunityTime;
            invincibleIDamageables.Add(damageable, immunityExpireTime);

            //#5 Process damage.
            AttackResult currentAttackResult = damageable.OnAttackHit(_attackInfo, _checkDeath);

            //#6 Collect results.
            if((int)finalAttackResult < (int)currentAttackResult) {
                finalAttackResult = currentAttackResult;
            }
        }

        return finalAttackResult;
    }

    #endregion

    #region Other Public Methods
    public void Clear()
    {
        currentTime = 0f;
        targetsInRange.Clear();
        invincibleIDamageables.Clear(); 
    }

    public void SetCollider_Box(Vector2 _newOffset, Vector2 _newSize)
    { 
        if (col is BoxCollider2D boxCollider)
        {
            boxCollider.offset = _newOffset;
            boxCollider.size = _newSize;
        }
        else
        {
            print("");
        }
    }
    #endregion
}
