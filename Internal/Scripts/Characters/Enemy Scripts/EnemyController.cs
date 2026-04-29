using UnityEngine;
using System;
using System.Diagnostics.CodeAnalysis;

[RequireComponent(typeof(UnitStatus), typeof(PhysicalObject))]
public abstract class EnemyController : MonoBehaviour
{
    [Header("Unit Status")]
    public UnitStatus unitStatus {  get; private set; }
  
    [Header("Physical Conditions")]
    private PhysicalObject physicalObject;
    private Vector2 currentVelocity;
    private Vector2 input = new Vector2(0, 0); //This is used when moving down an one-way platform.
    /// <summary>Maximum deltaTime used for physics to prevent large moves from frame spikes.</summary>
    private const float MaxPhysicsDeltaTime = 1f / 30f;

    public float gravity { get; protected set; } = -50f;
    public bool isGrounded => physicalObject.collisionInfo.below;
    public bool isHitByWall => physicalObject.collisionInfo.right || physicalObject.collisionInfo.left;
    /// <summary> Returns a sign value which represents current facing direction of unit, </summary>
    public int facingDriectionX => (int)Mathf.Sign(transform.localScale.x);

    [Header("Behaviour Settings")]
    [SerializeField] Animator animator;
    protected Transform enemyTransform;
    protected IdleBehaviour idleBehaviour;
    public UnitBehaviour currentBehaviour { get; private set; }
    protected HitBehaviour staggerBehaviour;
    protected HitBehaviour stunBehaviour;
    protected HitBehaviour knockOutBehaviour;
    [field: SerializeField] public float behaviourUpdateTime { get; private set; } = 1f; //얘 뭔가 마음에 안듦
    [field: SerializeField] public float stunRecoveryTime { get; private set; } = 0.4f;

    [Header("Movement Settings")]
    [SerializeField] public float moveSpeed = 3f; //이거 인터페이스로 뺄 예정
    [SerializeField][Range(0f, 80f)] public int knockBackResX;
    [SerializeField][Range(0f, 80f)] public int knockBackResY;

    [Header("Attack Settings")]
    [field: SerializeField] public DamagingArea damagingArea { get; private set; }

    [Header("Vision Controls")]
    protected EnemyVision[] EnemyVisionArray;

    #region MonoBehaviour
    private void OnEnable()
    {
        //Get Components
        unitStatus = gameObject.GetComponent<UnitStatus>();
        physicalObject = gameObject.GetComponent<PhysicalObject>();

        //Subscribe Hit Methods
        unitStatus.SetAttackInfoModifier_EC(HitCallback_US);
       
        //Handle Behaviour classes
        InstantiateIdleBehaviour();
        InstantiateHitBehaviours();
        ConfigureOtherBehaviours();

        //Handle Enemy Visions
        InstantiateVisionArray();
        AssignVisionCommunicators();

        //Get Components in children
        if (animator == null) {
            animator = gameObject.GetComponentInChildren<Animator>();
            if (animator == null) {
                Debug.LogError($"{name}: Animator not found in children.", this);
            }
        }

        if (damagingArea == null) {
            damagingArea = gameObject.GetComponentInChildren<DamagingArea>();
            if (damagingArea == null) {
                Debug.LogError($"{name}: DamagingArea not found in children.", this);
            }
        }

        //Go to default state
        currentBehaviour = idleBehaviour;
        currentBehaviour?.OnBehaviourEnter_EC();
    }
    private void Update()
    {
        //Apply Gravity
        float _dt = Mathf.Min(Time.deltaTime, MaxPhysicsDeltaTime);
        currentVelocity.y += gravity * _dt;

        CheckVisions_Update();
        currentBehaviour?.OnBehaviourUpdate_EC();

        //Move
        physicalObject.Move(currentVelocity * _dt, input);

        //Reset velocity y if the body hits the ground or ceilings.
        //Reason why this is below Move() is that while staning on a moving platform, the platform also calls Move(), thus they might change above/below value.
        if (physicalObject.collisionInfo.above || physicalObject.collisionInfo.below) {
            //Making sliding smoothly.
            if (!physicalObject.slopeInfo.slidingDownSlope) {
                currentVelocity.y = 0;
            }
        }
    }
    #endregion

    #region Behaviour Handlers
    protected abstract void InstantiateIdleBehaviour();
    protected abstract void InstantiateHitBehaviours();
    protected abstract void ConfigureOtherBehaviours();
    public void ChangeBehaviour(UnitBehaviour _newBehaviour)
    {
        currentBehaviour?.OnBehaviourExit_EC();
        currentBehaviour = _newBehaviour;
        currentBehaviour.OnBehaviourEnter_EC();
    }
    public void ChangeBehaviourToIdle_EB(bool _waitUntilNextBehaviourUpdate)
    {
        idleBehaviour.SetRecovery_EC(_waitUntilNextBehaviourUpdate);

        if (!_waitUntilNextBehaviourUpdate) {
            bool attackThisFrame = false;
            CheckVisions_IdleCheck(ref attackThisFrame);
            if (attackThisFrame)  {
                return;
            }
        }

        //이게 생각해보면, 업데이트 도중에 끊잖아? 그럼 1프레임을 쉼...
        currentBehaviour?.OnBehaviourExit_EC();
        currentBehaviour = idleBehaviour;
        currentBehaviour.OnBehaviourEnter_EC();
    }
    /// <summary>Stun �� KnockOut / Stagger, KnockOut �� Stun. </summary>
    public void TransitHitBehaviour_EB(float _startVelocityX, HitBehaviour _this)
    {
        if (_this == stunBehaviour) {
            knockOutBehaviour.TransitHit_EC(_startVelocityX);
            ChangeBehaviour(knockOutBehaviour);
        }
        else {
            stunBehaviour.TransitHit_EC(_startVelocityX);
            ChangeBehaviour(stunBehaviour);
        }
    }
    public void LookTowardPlayer_EB()
    {
        Transform playerTransform = Manager_Player.Instance.GetPlayerTransform();
        if(transform.position.x < playerTransform.position.x) {
            transform.localScale = new Vector3(0.25f, .25f, .25f);
        }
        else {
            transform.localScale = new Vector3(-0.25f, .25f, .25f);
        }
    }

    public Vector2 GetVelocity_EB() => currentVelocity;
    public void SetVelocityX_EB(float _targetVelocityX) => currentVelocity.x = _targetVelocityX;
    public void SetVelocityY_EB(float _targetVelocityY) => currentVelocity.y = _targetVelocityY;
    public void SetGravity_EB(float _gravityY) => gravity = _gravityY;
    public Animator GetAnimator_EB() => animator;

    #endregion

    #region Vision Handlers
    /// <summary> Put every single Visions in EnemyVisionArray for easy control. <para>
    /// ex) EnemyVisionArray = new EnemyVision[] { vision1, vision2, vision3 }; </para></summary>
    protected abstract void InstantiateVisionArray();
    /// <summary> Assign method, which activates behaviour when vision detects an enemy.  <para>
    /// Make private methods and put in into each corresponding enemyVision.onTargetDetected. </para>
    /// </summary>
    protected abstract void AssignVisionCommunicators();
    private void CheckVisions_Update()
    {
        if (EnemyVisionArray == null || EnemyVisionArray.Length == 0)
            return;

        if (currentBehaviour is IdleBehaviour && idleBehaviour.IsInRecovery_EC() == false) {
            foreach (EnemyVision enemyVision in EnemyVisionArray) {
                if (enemyVision.isTargetInRange) {
                    enemyVision?.onTargetDetected();
                    break;
                }
            }
        }
    }
    private void CheckVisions_IdleCheck(ref bool _attackThisFrame)
    {
        if (EnemyVisionArray == null || EnemyVisionArray.Length == 0)
            return;

        foreach (EnemyVision enemyVision in EnemyVisionArray) {
            if(enemyVision.isTargetInRange) {
                _attackThisFrame = true;
                enemyVision?.onTargetDetected();
                break;
            }
        }
    }

    #endregion

    #region Hit Handlers
    protected virtual AttackResult HitCallback_US(ref AttackInfo _attackInfo)
    { 
        return AttackResult.Hit;
    }
    protected virtual void HitReceiver_Stagger(Vector2 _distanceVector)
    {
        if (_distanceVector.y != 0)
            return;

        //Start stagger if the  body is grounded.
        if(isGrounded) {
            staggerBehaviour.SetHit_EC(_distanceVector);
            ChangeBehaviour(staggerBehaviour);
            return;
        }
        else{
            HitReceiver_Stun(_distanceVector);
        }
    }
    protected virtual void HitReceiver_Stun(Vector2 _distanceVector)
    {
        if (_distanceVector.y < 0)
            return;

        stunBehaviour.SetHit_EC(_distanceVector);
        ChangeBehaviour(stunBehaviour);
    }
    protected virtual void HitReceiver_KnockOut(Vector2 _distanceVector)
    {
        if (_distanceVector.y != -1)
            return;

        if (isGrounded) {
            knockOutBehaviour.SetHit_EC(_distanceVector);
            ChangeBehaviour(knockOutBehaviour);
            return;
        }

        _distanceVector.y = 0;
        HitReceiver_Stun(_distanceVector);
    }
    #endregion
}


/* 
[RequireComponent(typeof(UnitStatus), typeof(PhysicalObject))]
public abstract class EnemyController : MonoBehaviour
{
    [Header("Unit Status")]
    public UnitStatus unitStatus {  get; private set; }
  
    [Header("Physical Conditions")]
    private PhysicalObject physicalObject;
    private Vector2 currentVelocity;
    private Vector2 input = new Vector2(0, 0); //This is used when moving down an one-way platform.
    public float gravity { get; protected set; } = -50f;
    public bool isGrounded => physicalObject.collisionInfo.below;
    public bool isHitByWall => physicalObject.collisionInfo.right || physicalObject.collisionInfo.left;
    /// <summary> Returns a sign value which represents current facing direction of unit, </summary>
    public int facingDriectionX => (int)Mathf.Sign(transform.localScale.x);

    [Header("Behaviour Settings")]
    [SerializeField] Animator animator;
    protected Transform enemyTransform;
    protected IdleBehaviour idleBehaviour;
    public UnitBehaviour currentBehaviour { get; private set; }
    protected HitBehaviour staggerBehaviour;
    protected HitBehaviour stunBehaviour;
    protected HitBehaviour knockOutBehaviour;
    [field: SerializeField] public float behaviourUpdateTime { get; private set; } = 1f; //�� ��Ŀ���� Ÿ�ӵ�� Vision�� �����ϸ� �������� �÷��̾�� ���� ������. 
    [field: SerializeField] public float stunRecoveryTime { get; private set; } = 0.4f;

    [Header("Movement Settings")]
    [SerializeField] public float moveSpeed = 3f; //���� ����
    [SerializeField][Range(0f, 80f)] public int knockBackResX;
    [SerializeField][Range(0f, 80f)] public int knockBackResY;

    [Header("Vision Controls")]
    protected EnemyVision[] EnemyVisionArray;

    #region MonoBehaviour
    private void OnEnable()
    {
        //Get Components
        unitStatus = gameObject.GetComponent<UnitStatus>();
        physicalObject = gameObject.GetComponent<PhysicalObject>();

        //Subscribe Hit Methods
        unitStatus.SetAttackInfoModifier_EC(HitCallback_US);
       
        //Handle Behaviour classes
        InstantiateIdleBehaviour();
        InstantiateHitBehaviours();
        ConfigureOtherBehaviours();

        //Handle Enemy Visions
        InstantiateVisionArray();
        AssignVisionCommunicators();

        //Go to default state
        currentBehaviour = idleBehaviour;
        currentBehaviour?.OnBehaviourEnter_EC();
    }
    private void Update()
    {
        //Apply Gravity
        currentVelocity.y += gravity * Time.deltaTime;

        CheckVisions_Update();
        currentBehaviour?.OnBehaviourUpdate_EC();

        //Move
        physicalObject.Move(currentVelocity * Time.deltaTime, input);

        //Reset velocity y if the body hits the ground or ceilings.
        //Reason why this is below Move() is that while staning on a moving platform, the platform also calls Move(), thus they might change above/below value.
        if (physicalObject.collisionInfo.above || physicalObject.collisionInfo.below) {
            //Making sliding smoothly.
            if (!physicalObject.slopeInfo.slidingDownSlope) {
                currentVelocity.y = 0;
            }
        }
    }
    #endregion

    #region Behaviour Handlers
    protected abstract void InstantiateIdleBehaviour();
    protected abstract void InstantiateHitBehaviours();
    protected abstract void ConfigureOtherBehaviours();
    public void ChangeBehaviour(UnitBehaviour _newBehaviour)
    {
        currentBehaviour?.OnBehaviourExit_EC();
        currentBehaviour = _newBehaviour;
        currentBehaviour.OnBehaviourEnter_EC();
    }
    public void ChangeBehaviourToIdle_EB(bool _waitUntilNextBehaviourUpdate)
    {
        idleBehaviour.SetRecovery_EC(_waitUntilNextBehaviourUpdate);

        if (!_waitUntilNextBehaviourUpdate) {
            bool attackThisFrame = false;
            CheckVisions_IdleCheck(ref attackThisFrame);
            if (attackThisFrame)  {
                return;
            }
        }
        currentBehaviour?.OnBehaviourExit_EC();
        currentBehaviour = idleBehaviour;
        currentBehaviour.OnBehaviourEnter_EC();
    }
    /// <summary>Stun �� KnockOut / Stagger, KnockOut �� Stun. </summary>
    public void TransitHitBehaviour_EB(float _startVelocityX, HitBehaviour _this)
    {
        if (_this == stunBehaviour) {
            knockOutBehaviour.TransitHit_EC(_startVelocityX);
            ChangeBehaviour(knockOutBehaviour);
        }
        else {
            stunBehaviour.TransitHit_EC(_startVelocityX);
            ChangeBehaviour(stunBehaviour);
        }
    }
    public void LookTowardPlayer_EB()
    {
        Transform playerTransform = Manager_Player.Instance.GetPlayerTransform();
        if(transform.position.x < playerTransform.position.x) {
            transform.localScale = new Vector3(0.25f, .25f, .25f);
        }
        else {
            transform.localScale = new Vector3(-0.25f, .25f, .25f);
        }
    }

    public Vector2 GetVelocity_EB() => currentVelocity;
    public void SetVelocityX_EB(float _targetVelocityX) => currentVelocity.x = _targetVelocityX;
    public void SetVelocityY_EB(float _targetVelocityY) => currentVelocity.y = _targetVelocityY;
    public void SetGravity_EB(float _gravityY) => gravity = _gravityY;
    public Animator GetAnimator_EB() => animator;

    #endregion

    #region Vision Handlers
    /// <summary> Put every single Visions in EnemyVisionArray for easy control. <para>
    /// ex) EnemyVisionArray = new EnemyVision[] { vision1, vision2, vision3 }; </para></summary>
    protected abstract void InstantiateVisionArray();
    /// <summary> Assign method, which activates behaviour when vision detects an enemy.  <para>
    /// Make private methods and put in into each corresponding enemyVision.onTargetDetected. </para>
    /// </summary>
    protected abstract void AssignVisionCommunicators();
    private void CheckVisions_Update()
    {
        if (EnemyVisionArray == null || EnemyVisionArray.Length == 0)
            return;

        if (currentBehaviour is IdleBehaviour && idleBehaviour.IsInRecovery_EC() == false) {
            foreach (EnemyVision enemyVision in EnemyVisionArray) {
                if (enemyVision.isTargetInRange) {
                    enemyVision?.onTargetDetected();
                    break;
                }
            }
        }
    }
    private void CheckVisions_IdleCheck(ref bool _attackThisFrame)
    {
        if (EnemyVisionArray == null || EnemyVisionArray.Length == 0)
            return;

        foreach (EnemyVision enemyVision in EnemyVisionArray) {
            if(enemyVision.isTargetInRange) {
                _attackThisFrame = true;
                enemyVision?.onTargetDetected();
                break;
            }
        }
    }

    #endregion

    #region Hit Handlers
    protected abstract AttackResult HitCallback_US(ref AttackInfo _attackInfo);
    protected virtual void StaggerReceiver(Vector2 _distanceVector)
    {
        if (_distanceVector.y != 0)
            return;

        //Start stagger if the  body is grounded.
        if(isGrounded) {
            stunBehaviour.SetHit_EC(_distanceVector);
            ChangeBehaviour(staggerBehaviour);
            return;
        }

        StunReceiver(_distanceVector);
    }
    protected virtual void StunReceiver(Vector2 _distanceVector)
    {
        if (_distanceVector.y <= 0)
            return;

        stunBehaviour.SetHit_EC(_distanceVector);
        ChangeBehaviour(stunBehaviour);
    }
    protected virtual void KnockOutReceiver(Vector2 _distanceVector)
    {
        if (_distanceVector.y != -1)
            return;

        if (isGrounded) {
            knockOutBehaviour.SetHit_EC(_distanceVector);
            ChangeBehaviour(knockOutBehaviour);
            return;
        }

        _distanceVector.y = 0;
        StunReceiver(_distanceVector);
    }
    #endregion
}
*/
