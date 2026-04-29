using UnityEngine;

public class GgotMan : EnemyController
{
    [Header("Visions")]
    [SerializeField] private EnemyVision frontVision;

    [Header("Behaviours")]
    [SerializeField] private MeleeAttack meleeAttack;
    [SerializeField] private RangeAttack rangeAttack;
    [SerializeField] private RangeAttack2 rangeAttack2;

    [Header("Debug")]
    [SerializeField] private Vector2 knockBackDistance;
    private void LateUpdate()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1))
        {
            staggerBehaviour.SetHit_EC(knockBackDistance);
            ChangeBehaviour(staggerBehaviour);
        }
        else if (Input.GetKeyDown(KeyCode.Alpha2))
        {
            stunBehaviour.SetHit_EC(knockBackDistance);
            ChangeBehaviour(stunBehaviour);
        }
        else if (Input.GetKeyDown(KeyCode.Alpha3))
        {
            knockOutBehaviour.SetHit_EC(knockBackDistance);
            ChangeBehaviour(knockOutBehaviour);
        }
        else if(Input.GetKeyDown(KeyCode.Alpha4))
        {
        }
    }

    #region Instantiate Behaviours
    protected override void InstantiateIdleBehaviour()
    {
        idleBehaviour = new IdleBehaviour_Standard();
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
        meleeAttack.Configure_EC(this);

        rangeAttack.Configure_EC(this);

        rangeAttack2.Configure_EC(this);
    }
    #endregion

    #region Instantiate Visions
    protected override void InstantiateVisionArray()
    {
        EnemyVisionArray = new EnemyVision[] { frontVision };
    }
    protected override void AssignVisionCommunicators()
    {
        //frontVision.onTargetDetected = AssignedBehaviours_FrontVision;
        frontVision.onTargetDetected = AssignedBehaviours_FrontVision;
    }
    private void AssignedBehaviours_FrontVision()
    {
        ChangeBehaviour(meleeAttack);
    }

    private void DebugRangeAttack()
    {
        ChangeBehaviour(rangeAttack);
    }

    private void DebugRangeAttack2()
    {
        ChangeBehaviour(rangeAttack2);
    }

    #endregion

    #region Hit Receivers
    protected override AttackResult HitCallback_US(ref AttackInfo _attackInfo)
        => base.HitCallback_US(ref _attackInfo);

    #endregion

    #region Unique Behaviours
    [System.Serializable]
    private class MeleeAttack : AttackBehaviour, IReceiveAnimationCallback
    {
        [SerializeField] private AreaAttackAsset attackSetup;

        public static readonly int AnimHash_Attack = Animator.StringToHash("Attack");

        protected override void OnAttackPerformed(AttackResult _attackResult)
        {
        }

        public override void OnBehaviourEnter_EC()
        {
            enemyController.GetAnimator_EB().Play(AnimHash_Attack);
        }

        public override void OnBehaviourExit_EC()
        {
        }

        public override void OnBehaviourUpdate_EC()
        {
        }

        public void OnAnimationCallback_AL()
            => PerformAttack(attackSetup);

        public void OnAnimationCallback_AL(int _num) { }

        public void OnAnimationFinished_AL()
            => enemyController.ChangeBehaviourToIdle_EB(false);
    }

    [System.Serializable]
    private class RangeAttack : AttackBehaviour
    {
        [SerializeField] private ProjectileAttackSetup_Direct attackSetup;
        public static readonly int AnimHash_Attack = Animator.StringToHash("Attack");

        public override void OnBehaviourEnter_EC()
        {
            enemyController.GetAnimator_EB().Play(AnimHash_Attack);
        }

        public override void OnBehaviourExit_EC()
        { 
        }

        public override void OnBehaviourUpdate_EC()
        { 
        }

        protected override void OnAttackPerformed(AttackResult _attackResult)
        {
            throw new System.NotImplementedException();
        }
        public void OnAnimationCallback_AL()
            => PerformAttack(attackSetup);

        public void OnAnimationCallback_AL(int _num)
            => PerformAttack(attackSetup);

        public void OnAnimationFinished_AL()
            => enemyController.ChangeBehaviourToIdle_EB(false);
    }

    [System.Serializable]
    private class RangeAttack2 : AttackBehaviour
    {
        [SerializeField] private ProjectileAttackSetup_Parabolic attackSetup;
        public static readonly int AnimHash_Attack = Animator.StringToHash("Attack");

        public override void OnBehaviourEnter_EC()
        {
            enemyController.GetAnimator_EB().Play(AnimHash_Attack);
        }

        public override void OnBehaviourExit_EC()
        {
        }

        public override void OnBehaviourUpdate_EC()
        {
        }

        protected override void OnAttackPerformed(AttackResult _attackResult)
        {
            throw new System.NotImplementedException();
        }

        public void OnAnimationCallback_AL()
            => PerformAttack(attackSetup);

        public void OnAnimationCallback_AL(int _num) { }

        public void OnAnimationFinished_AL()
            => enemyController.ChangeBehaviourToIdle_EB(false);
    }
    #endregion

}
