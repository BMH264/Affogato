using UnityEngine; 

public class PlayerController : EnemyController
{
    [SerializeField] private IdleBehaviour_Player idleBehaviour_Player;
    private IdleBehaviour_Player IdleBehaviour_Player => idleBehaviour_Player;
    public AttackBehaviour_Player attackBehaviour_Player;

    protected override void AssignVisionCommunicators() { }
    protected override void InstantiateVisionArray() { }
    protected override void InstantiateIdleBehaviour()
    {
        idleBehaviour = idleBehaviour_Player;
        idleBehaviour.Configure_EC(this);
    }

    protected override void InstantiateHitBehaviours()
    {
        staggerBehaviour = new HitBehaviour_StaggerDefault();
        staggerBehaviour.Configure_EC(this);

        stunBehaviour = new HitBehaviour_StunDefault();
        stunBehaviour.Configure_EC(this);

        knockOutBehaviour = new HitBehaviour_KnockOutDefault();
        knockOutBehaviour.Configure_EC(this);
    }
    protected override void ConfigureOtherBehaviours()
    {
        attackBehaviour_Player.Configure_EC(this);
    }

    protected override AttackResult HitCallback_US(ref AttackInfo _attackInfo)
        => base.HitCallback_US(ref _attackInfo);
}

[System.Serializable]
public class IdleBehaviour_Player : IdleBehaviour, IPlayerInput
{
    //private static readonly int AnimHash_Jump = Animator.StringToHash("Stun"); //이거 점프 애니메이션을 안만들어서 대충 다른 거 넣음
    //private static readonly int AnimHash_ShovelRun = Animator.StringToHash("ShovelRun");

    #region Fields
    [Header("Horizontal Movement")]
    private Vector2 directionalInput;
    private float directionXAxis;
    private float velocityY;

    [Header("Jump")]
    private float maxJumpVelocity;
    private float minJumpVelocity;

    public float jumpHeight = 10f;
    [SerializeField] private float timeToJumpApex = 0.4f;
    [SerializeField] private JumpBreaking jumpBreaking;
    [System.Serializable]
    private struct JumpBreaking
    {
        public JumpBreakType jumpBreakType;
        public float minJumpHeight;
        public float divideValue;
        public enum JumpBreakType { MinJumpHeight, DivedVelocityY }
    }

    [Header("Idle Animation Control")]
    private int currentAnimation;
    #endregion

    #region IPlayerInput
    void IPlayerInput.OnHorizontalInput(Vector2 _directionalInput, float _horizontalAxis)
        => OnHorizontalInput(_directionalInput, _horizontalAxis);
    void IPlayerInput.OnJumpInput()
        => OnJumpInput();
    void IPlayerInput.OnJumpBreak()
        => OnJumpBreak();

    void IPlayerInput.OnAttackInput()
        => OnAttackInput();
    #endregion

    #region State Machine
    public override void OnBehaviourEnter_EC()
    {
        CalculateGravity();
        enemyController.GetAnimator_EB().Play(AnimHash_Idle);
    }

    public override void OnBehaviourExit_EC()
    {
        enemyController.SetVelocityX_EB(0);
    }

    protected override void OnNormalUpdate()
    {
        float targetVelocityX = directionXAxis * enemyController.moveSpeed;
        enemyController.SetVelocityX_EB(targetVelocityX);

        //좌우 반전시키기
        float currentInput = directionalInput.x;
        if(currentInput != 0) {
            currentInput = Mathf.Sign(currentInput);
            if(enemyController.facingDriectionX != (int)currentInput) {
                if (0 < currentInput) {
                    enemyController.transform.localScale = new Vector3(0.25f, .25f, .25f);
                }
                else {
                    enemyController.transform.localScale = new Vector3(-0.25f, .25f, .25f);
                }
            }
        }

        //이거 이렇게 하면 1프레임씩 밀리는데 괜찮나? 애매하면 LateUpdate 만들어야 함...
        if(enemyController.isGrounded) {
            if(directionXAxis != 0f) {
                if(CurrentAnimationHash() != AnimHash_Walk) {
                    enemyController.GetAnimator_EB().Play(AnimHash_Walk);
                }
            }
            else {
                if (CurrentAnimationHash() != AnimHash_Idle) {
                    enemyController.GetAnimator_EB().Play(AnimHash_Idle);
                }
            }
        }
        /*else {
            if(CurrentAnimationHash() != AnimHash_Jump) {
                enemyController.GetAnimator_EB().Play(AnimHash_Jump);
            }
        }
        */
    }
    protected override void OnRecoveryUpdate()
        => OnNormalUpdate();
    #endregion
    private void CalculateGravity()
    {
        float gravity = -(2 * jumpHeight) / Mathf.Pow(timeToJumpApex, 2);

        enemyController.SetGravity_EB(gravity);
        maxJumpVelocity = Mathf.Abs(gravity) * timeToJumpApex;
        minJumpVelocity = Mathf.Sqrt(2 * Mathf.Abs(gravity) * jumpBreaking.minJumpHeight);
    }

    #region Input Settings
    public void OnHorizontalInput(Vector2 _input, float _directionXAxis)
    {
        directionalInput = _input;
        directionXAxis = _directionXAxis;
    }
    public void OnJumpInput()
    {
        //이게 인터페이스로 접근하다보니, 이거 안해놓으면 다른 모션 중일 때도 점프가 됨
        if (enemyController.currentBehaviour != this)
            return;

            if (enemyController.isGrounded) {
            enemyController.SetVelocityY_EB(maxJumpVelocity);
        }
    }
    public void OnJumpBreak()
    {
        if (enemyController.currentBehaviour != this)
            return;

        if (enemyController.isGrounded)
            return;

        if (enemyController.GetVelocity_EB().y < minJumpVelocity)
            return;

        switch (jumpBreaking.jumpBreakType)
        {
            case JumpBreaking.JumpBreakType.MinJumpHeight:
                enemyController.SetVelocityY_EB(minJumpVelocity);
                break;
            case JumpBreaking.JumpBreakType.DivedVelocityY:
                enemyController.SetVelocityY_EB(enemyController.GetVelocity_EB().y / jumpBreaking.divideValue);
                break;
        }
    }
    void OnAttackInput()
    {
        if (enemyController.isGrounded)
        {
            if (enemyController is PlayerController playerController)
            {
                enemyController.ChangeBehaviour(playerController.attackBehaviour_Player);
            }
        }
    }

    #endregion

    #region Idle Animation Control
    private int CurrentAnimationHash()
    {
        const int BASE_LAYER = 0;
        Animator animator = enemyController.GetAnimator_EB();

        if (animator == null)
            return 0;

        AnimatorStateInfo stateInfo;

        if (animator.IsInTransition(BASE_LAYER))
            stateInfo = animator.GetNextAnimatorStateInfo(BASE_LAYER);
        else
            stateInfo = animator.GetCurrentAnimatorStateInfo(BASE_LAYER);

        return stateInfo.fullPathHash; // ← 가장 안전 (레이어 포함)
    }
    #endregion


}

[System.Serializable]
public class AttackBehaviour_Player : AttackBehaviour, IReceiveAnimationCallback
{
    [SerializeField] private AreaAttackAsset attackSetup;
    private static readonly int animHash_Attack = Animator.StringToHash("BasicA");

    public override void OnBehaviourEnter_EC()
    {
        enemyController.GetAnimator_EB().Play(animHash_Attack);
    }

    public override void OnBehaviourExit_EC()
    {

    }

    public override void OnBehaviourUpdate_EC()
    {
    }

    protected override void OnAttackPerformed(AttackResult _attackResult)
    {

    }

    public void OnAnimationCallback_AL()
        => PerformAttack(attackSetup);

    public void OnAnimationCallback_AL(int _num)
    {
        throw new System.NotImplementedException();
    }

    public void OnAnimationFinished_AL()
        => enemyController.ChangeBehaviourToIdle_EB(false);
}