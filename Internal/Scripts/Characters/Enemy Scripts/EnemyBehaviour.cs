using UnityEngine;
using System.Collections.Generic;

public abstract class UnitBehaviour 
{
    protected EnemyController enemyController { get; private set; }

    /// <summary> This is for Serialization and consistancy. Use it like Initializing Method.</summary>
    public void Configure_EC(EnemyController _enemyController)
        => enemyController = _enemyController;

    /// <summary> Play Animation and reset any internal values if they exist. </summary>
    public abstract void OnBehaviourEnter_EC();
    /// <summary> Clear Velocity values. </summary>
    public abstract void OnBehaviourExit_EC();
    /// <summary> Handle movemets. </summary>
    public abstract void OnBehaviourUpdate_EC();
}

public abstract class IdleBehaviour : UnitBehaviour
{
    protected static readonly int AnimHash_Idle = Animator.StringToHash("Idle");
    protected static readonly int AnimHash_Walk = Animator.StringToHash("Walk");
    protected static readonly int AnimHash_Run = Animator.StringToHash("Run");
    protected static readonly int AnimHash_JumUp = Animator.StringToHash("JumpUp");
    protected static readonly int AnimHash_JumpDown = Animator.StringToHash("JumpDown");

    protected bool isInRecovery;
    public bool IsInRecovery_EC() => isInRecovery;
    public void SetRecovery_EC(bool _processRecovery) => isInRecovery = _processRecovery;
    public override void OnBehaviourUpdate_EC()
    {
        switch (isInRecovery)
        {
            case false: OnNormalUpdate(); break;
            case true: OnRecoveryUpdate(); break;
        }
    }
    protected abstract void OnRecoveryUpdate();
    protected abstract void OnNormalUpdate();
}

public abstract class HitBehaviour : UnitBehaviour
{
    public abstract void SetHit_EC(Vector2 _distanceVector);
    public abstract void TransitHit_EC(float _startVelocityX);
}

public abstract class AttackBehaviour : UnitBehaviour
{
    protected abstract void OnAttackPerformed(AttackResult _attackResult);
   
    protected void PerformAttack(AttackAsset _attackAsset, bool _resetMeans = true)
    { 
        //#0 Prevent Null Ref error.
        if (enemyController == null || enemyController.damagingArea == null) {
            Debug.LogError(
                $"[{GetType().Name}] PerformAttack aborted: missing references. " +
                $"enemyController={(enemyController == null ? "null" : "ok")}, " +
                $"damagingArea={(enemyController != null && enemyController.damagingArea == null ? "null" : "ok")}");
            return;
        }

        //#1Extract attackInfo
        AttackInfo attackInfo = _attackAsset.CreateAttackInfo(enemyController.unitStatus, enemyController.facingDriectionX);

        //#2 Reset damaging means. The boolean is to ignore unnecessary resetings in some behaviours that call PerformAttack every single frame.
        if(_attackAsset is AreaAttackAsset _areaAttackAsset) {
            if(_resetMeans) {
                enemyController.damagingArea.SetCollider_Box(_areaAttackAsset.AreaOffset, _areaAttackAsset.AreaSize);
            }
            else if(enemyController.damagingArea.isColliderActive) {
                //#2.5 
                //return;
            }

            //#3 Now, Attack.
            AttackResult finalAttackResult = enemyController.damagingArea.DealDamage(attackInfo, _areaAttackAsset.DamageInterval);

            //#4 Process Callbacks.
            OnAttackPerformed(finalAttackResult);
            return;
        }

        /*
        if (_attack is AreaAttackAsset _areaAttack)
        {
            // #region agent log
            try { long _ts=System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(); System.IO.File.AppendAllText(System.IO.Path.GetFullPath(UnityEngine.Application.dataPath+"/../debug-a57db4.log"),"{\"sessionId\":\"a57db4\",\"runId\":\"run1\",\"hypothesisId\":\"H2-H5\",\"location\":\"EnemyBehaviour:PerformAttack_Area\",\"message\":\"AreaAttack_Executed\",\"data\":{\"dt\":"+UnityEngine.Time.deltaTime.ToString("F5")+",\"frame\":"+UnityEngine.Time.frameCount+",\"areaW\":"+_areaAttack.areaSize.x.ToString("F2")+",\"areaH\":"+_areaAttack.areaSize.y.ToString("F2")+"},\"timestamp\":"+_ts+"}\n"); } catch {}
            // #endregion
            //Scan Area, call hit method and get callback.
            HashSet<IDamageable> hitTagets = ScanTargetUnits(_areaAttack.areaSize, _areaAttack.areaOffset);

            if (hitTagets == null && hitTagets.Count == 0)
                return;

            //Attack and collect callbacks.
            AttackResult attackResult = AttackResult.Hit;
            foreach(IDamageable hitTaget in hitTagets)
            {
                AttackResult current = hitTaget.OnAttackHit(attackInfo);
                if ((int)attackResult < (int)current)
                    attackResult = current;
            }
            //Process callback.
            OnAttackPerformed(attackResult);
        }

        //If the attack is direct projectile attack:
        else if (_attack is ProjectileAttackSetup_Direct _directProjectile)
        {
            //Get target direction vector.
            Vector2 playerPosition = (Vector2)Manager_Player.Instance.GetPlayerTransform().position;
            Vector2 targetVector = playerPosition - _directProjectile.firePoint;

            Vector2 targetUnitVector = (1e-6f < targetVector.sqrMagnitude) ? targetVector.normalized : new Vector2(enemyController.facingDriectionX, 0f);

            //Limit direction vector based on angle limit variables.
            targetUnitVector = CalculateAngleLimitation(targetUnitVector, _directProjectile.angleLimitDegA, _directProjectile.angleLimitDegB);

            //Calculate velcotiy.
            Vector2 velocity = targetUnitVector * _directProjectile.projectileSpeed;

            //Commence Firing!
            _directProjectile.projectile.CommenceFiring(_directProjectile.firePoint, attackInfo, velocity);
        }

        //If the attack is parabolic projectile attack:
        else if (_attack is ProjectileAttackSetup_Parabolic _parabolicProjectile)
        {
            //Get impact point
            Vector2 playerPosition = (Vector2)Manager_Player.Instance.GetPlayerTransform().position;
            Vector2 targetVector = playerPosition - _parabolicProjectile.firePoint;

            //Get trajectory
            Vector2 ballisticVelocity = Vector2.zero;
            switch(_parabolicProjectile.parabolicPrecondition) {
                case ProjectileAttackSetup_Parabolic.ParabolicPrecondition.FlightTime:
                    ballisticVelocity = CalculateVelocityByFlightTime(targetVector, _parabolicProjectile.preconditionValue, _parabolicProjectile.gravity);
                    break;
                case ProjectileAttackSetup_Parabolic.ParabolicPrecondition.InitialSpeed:
                    ballisticVelocity = CalculateVelocityByInitialSpeed(targetVector, _parabolicProjectile.preconditionValue, _parabolicProjectile.gravity);
                    break;
                case ProjectileAttackSetup_Parabolic.ParabolicPrecondition.ApexHeight:
                    ballisticVelocity = CalculateVelocityByApexHeight(targetVector, _parabolicProjectile.preconditionValue, _parabolicProjectile.gravity);
                    break;
            }


            // Launch direction comes from ballistic solution; angle limits intentionally break exact hits when active.
            float projectileSpeed = ballisticVelocity.magnitude;
            Vector2 targetUnitVector = CalculateAngleLimitation(ballisticVelocity.normalized, _parabolicProjectile.angleLimitDegA, _parabolicProjectile.angleLimitDegB);

            //CommenceFiring!
            _parabolicProjectile.projectile.CommenceFiring(_parabolicProjectile.firePoint, attackInfo, targetUnitVector * projectileSpeed, _parabolicProjectile.gravity);
        }
    }


    #region Projectile Attack: Calculating Methods
    private Vector2 CalculateAngleLimitation(Vector2 _targetUnitVector, float _angleLimitDegA, float _angleLimitDegB)
    {

        //Calculate if target unit vector's angle is between angle limitation range.
        float angleLimitDegA = Mathf.Clamp(_angleLimitDegA, -90f, 90f);
        float angleLimitDegB = Mathf.Clamp(_angleLimitDegB, -90f, 90f);

        float angleLimitY1 = Mathf.Sin(angleLimitDegA * Mathf.Deg2Rad);
        float angleLimitY2 = Mathf.Sin(angleLimitDegB * Mathf.Deg2Rad);

        float minAngleLimit = Mathf.Min(angleLimitY1, angleLimitY2);
        float maxAngleLimit = Mathf.Max(angleLimitY1, angleLimitY2);

        //Calculate target unit vector.
        _targetUnitVector.y = Mathf.Clamp(_targetUnitVector.y, minAngleLimit, maxAngleLimit);
        _targetUnitVector.x = Mathf.Sqrt(1 - _targetUnitVector.y * _targetUnitVector.y); //This always result in positive value.
        _targetUnitVector.x *= enemyController.facingDriectionX;

        return _targetUnitVector;
    }

    private Vector2 CalculateVelocityByApexHeight(Vector2 _targetVector, float _maxHeight, float _gravity)
    {
        float x = _targetVector.x;
        float y = _targetVector.y;
        float h = _maxHeight;
        float g = _gravity;

        if (h <= 0f || Mathf.Approximately(g, 0f)) {
            return Vector2.zero;
        }

        if (h < y) {
            return Vector2.zero;
        }

        float vy = Mathf.Sqrt(2f * (-g) * h);

        float discriminant = vy * vy + 2f * g * y;
        if (discriminant < 0f) {
            return Vector2.zero;
        }

        float sqrtD = Mathf.Sqrt(discriminant);
        float tA = (-vy + sqrtD) / g;
        float tB = (-vy - sqrtD) / g;

        const float tMin = 0.0001f;
        // When two positive impact times exist, use the later one (high arc) so the projectile meets the target on descent.
        bool hasT = false;
        float t = 0f;
        if (tA > tMin) {
            t = tA;
            hasT = true;
        }
        if (tB > tMin) {
            t = hasT ? Mathf.Max(t, tB) : tB;
            hasT = true;
        }

        if (!hasT) {
            return Vector2.zero;
        }

        float vx = x / t;
        return new Vector2(vx, vy);
    }

    private Vector2 CalculateVelocityByFlightTime(Vector2 _targetVector, float _flightTime, float _gravity)
    {
        float x = _targetVector.x;
        float y = _targetVector.y;
        float g = _gravity;
        float t = _flightTime;

        if (t <= 0f) {
            return Vector2.zero;
        }

        float vx = x / t;
        float vy = (y - 0.5f * g * t * t) / t;
        return new Vector2(vx, vy);
    }

    private Vector2 CalculateVelocityByInitialSpeed(Vector2 _targetVector, float _initialSpeed, float _gravity)
    {
        //Solving Quadratic
        float x = _targetVector.x;
        float y = _targetVector.y;
        float v0 = _initialSpeed;
        float g = _gravity;

        float a = 0.25f * g * g;
        float b = -(y * g + v0 * v0);
        float c = x * x + y * y;

        float discriminant = b * b - 4f * a * c;
        if (discriminant < 0f || Mathf.Approximately(a, 0f)) {
            return Vector2.zero;
        }

        float sqrtD = Mathf.Sqrt(discriminant);
        float uA = (-b + sqrtD) / (2f * a);
        float uB = (-b - sqrtD) / (2f * a);

        // When two positive roots exist, larger u => longer flight => later impact (high arc).
        bool hasU = false;
        float u = 0f;
        if (uA > 0f) {
            u = uA;
            hasU = true;
        }
        if (uB > 0f) {
            u = hasU ? Mathf.Max(u, uB) : uB;
            hasU = true;
        }

        if (!hasU) {
            return Vector2.zero;
        }

        float t = Mathf.Sqrt(u);
        float vx = x / t;
        float vy = (y - 0.5f * g * t * t) / t;

        return new Vector2(vx, vy);
    }
    #endregion
        */
    }
}
public abstract class AttackAsset
{
    #region Fields
    [SerializeField, Tooltip("The percentage of the unit's Offense that is removed from/added to the attack. ")] private int damageModifier = 100;
    [SerializeField, Tooltip("Gain +10% elemental damage mod per level, based on physical damage.")] private int elementalLevel = 0;
    [SerializeField] private ElementType elementType;

    [Header("Knockback Properties")]
    [SerializeField, Tooltip("Use y value as knockback type indicator. On negative value, internally the value is set as -1f for consistency.")]
    private Vector2 knockBackDistance = new Vector2(0.15f, 0);

    [Header("Guard Checkers")]
    [SerializeField] private AttackType attackType;
    [SerializeField, Range(-1, 1), Tooltip("This value is only used for guard checking. Does not affect the direction of Knockback.")]
    private int attackDirection = 1;
    [SerializeField] private bool isUnblockable = false;

    [Header("Others")]
    [SerializeField] private int staminaDamage;
    [SerializeField][Range(0,100)] private int criticalChance;
    #endregion

    #region CreateAttackInfo Method
    public AttackInfo CreateAttackInfo(UnitStatus _unitStatus, int _facingDirectionX)
    {
        //#1 Calculate Physical damage
        int physicalDamage = 0;
        if (0 < damageModifier)
        {
            float offense = Mathf.Max(1f, _unitStatus.offense);
            physicalDamage = Mathf.RoundToInt(offense * (float)damageModifier / 100f);
        }

        //#2 Calculate Elemental damage
        int elementalDamage = 0;
        if (elementType != ElementType.None && 0 < elementalLevel)
        {
            float floatElementalDamage = (float)physicalDamage * (0.1f * elementalLevel);

            float intPart = Mathf.Floor(floatElementalDamage);
            float frac = floatElementalDamage - intPart;
            const float epsilon = 1e-4f;
            int tenthsDigit = Mathf.FloorToInt(frac * 10f + epsilon);
            if (tenthsDigit >= 8)
                elementalDamage = Mathf.CeilToInt(floatElementalDamage);
            else
                elementalDamage = Mathf.FloorToInt(floatElementalDamage);
        }

        //#3 Calculate KnockBack
        int actualAttackDirectionX = attackDirection * _facingDirectionX;

        float x = knockBackDistance.x * _facingDirectionX;
        float y = knockBackDistance.y;

        Vector2 knockBackVector = new Vector2(x, y);

        //#4 Return AttackInfo
        return new AttackInfo(physicalDamage, elementalDamage, elementType,
                              knockBackVector, attackType, actualAttackDirectionX, isUnblockable,
                              staminaDamage, criticalChance,
                              _unitStatus.allyMarker);
    }
    #endregion

}

[System.Serializable]
public class AreaAttackAsset : AttackAsset
{
    [HideInInspector] public Vector2 AreaOffset => areaOffset;
    [HideInInspector] public Vector2 AreaSize => areaSize;
    [HideInInspector] public float DamageInterval => damageInterval;

    [Header("Damaging Area")]
    [SerializeField] private Vector2 areaOffset;
    [SerializeField] private Vector2 areaSize;
    [SerializeField] private float damageInterval = 0.4f;
}


[System.Serializable]
public class ProjectileAttackSetup_Direct : AttackAsset
{
    [Header("Projectile Settings")]
    public ProjectileController projectile;
    [SerializeField] private Transform FirePoint;
    /// <summary> World position of the fire point transform. </summary>
    public Vector2 firePoint => FirePoint != null ? (Vector2)FirePoint.position : Vector2.zero;
    public float projectileSpeed = 10f;

    [Header("Trajectory Settings")]
    [SerializeField, Tooltip("Endpoint of allowed launch angle relative to facing, no backshout allowed. Paired with Angle Limit B; effective range is inclusive between both.")]
    [Range(-90f, 90f)] public int angleLimitDegA = -20;
    [SerializeField, Tooltip("Second endpoint. No backshot allowed. Example: 70 and 0 limits shots to 0° through 70° from forward.")]
    [Range(-90f, 90f)] public int angleLimitDegB = 40;
}

    [System.Serializable]
    public class ProjectileAttackSetup_Parabolic : AttackAsset
    {
        [Header("Projectile Settings")]
        public ProjectileController projectile;
        [SerializeField] private Transform firePointTransform;
        /// <summary> World position of the fire point transform. </summary>
        public Vector2 firePoint => firePointTransform != null ? (Vector2)firePointTransform.position : Vector2.zero;

        public enum ParabolicPrecondition { InitialSpeed, ApexHeight, FlightTime }

        [Header("Trajectory Settings")]
        public ParabolicPrecondition parabolicPrecondition;
        [Tooltip("Initial speed magnitude, apex height above launch, or flight time (seconds), depending on ParabolicPrecondition.")]
        public float preconditionValue = 10f;
        public float gravity = -50f;

        [SerializeField, Tooltip("Endpoint of allowed launch angle relative to facing. Paired with Angle Limit B.")]
        [Range(-90, 90)] public int angleLimitDegA = -20;
        [SerializeField, Tooltip("Second endpoint. When limits change the ballistic launch direction, the shot may miss the player.")]
        [Range(-90, 90)] public int angleLimitDegB = 40;
    }
