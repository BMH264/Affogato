using UnityEngine;


/// <summary> The most simple Idle Behaviour of moving toward player. No jump, no run and no guard.</summary>
public class IdleBehaviour_Standard : IdleBehaviour
{
    protected float currentTime = 0f;
    public IdleBehaviour_Standard() { }
    public override void OnBehaviourEnter_EC()
    {
        enemyController.GetAnimator_EB().Play(isInRecovery ? AnimHash_Idle : AnimHash_Walk);
        currentTime = 0f;
    }

    public override void OnBehaviourExit_EC()
    {
        enemyController.SetVelocityX_EB(0f);
    }

    protected override void OnNormalUpdate()
    {
        currentTime += Time.deltaTime;

        enemyController.SetVelocityX_EB(enemyController.moveSpeed * enemyController.facingDriectionX);

        if (currentTime > enemyController.behaviourUpdateTime)
        {
            currentTime = 0f;
            enemyController.LookTowardPlayer_EB();
        }
    }

    protected override void OnRecoveryUpdate()
    {
        currentTime += Time.deltaTime;

        if (currentTime > enemyController.behaviourUpdateTime)
        {
            currentTime = 0f;
            isInRecovery = false;
            enemyController.LookTowardPlayer_EB();
            enemyController.ChangeBehaviourToIdle_EB(false);
        }
    }

}


