using UnityEngine;

public class HitBehaviour_KnockOutDefault : HitBehaviour
{
    private static readonly int AnimHash_KnockOut = Animator.StringToHash("KnockOut");
    private static readonly int AnimHash_Recovery = Animator.StringToHash("Recovery");
    public HitBehaviour_KnockOutDefault() { }

    private const float basicMoveTime = 0.4f;

    private float totalMoveTime; // = T
    private float totalMoveDistance; // = d

    private float currentTime; // = t
    private float currentVelocity; // = v

    private bool isInRecovery;

    /// <summary> Uniformly Accelerated Motion. </summary>
    public override void SetHit_EC(Vector2 _distanceVector)
    {
        float knockBackRes = (100 - enemyController.knockBackResX) / 100f;

        totalMoveDistance = _distanceVector.x * knockBackRes;
        totalMoveTime = basicMoveTime * knockBackRes;
        //totalMoveTime = Mathf.Sqrt(Mathf.Abs(-2f * _distanceVector.x / fraction)) * knockBackRes;
    }
    public override void TransitHit_EC(float _startVelocityX)
    {
        float knockBackRes = (100 - enemyController.knockBackResX) / 100f;

        totalMoveTime = basicMoveTime * knockBackRes;
        totalMoveDistance = _startVelocityX * totalMoveTime * 0.5f;
        currentVelocity = _startVelocityX; 

        //totalMoveDistance = _startVelocityX * _startVelocityX / (2f * fraction); //Do not have to multiply knockBackRes. It is already multiplied when Stun is set.
        //totalMoveTime = 2f * totalMoveDistance / _startVelocityX * knockBackRes; //This is constant value, so have to muliply knockBackRes.
    }

    public override void OnBehaviourEnter_EC()
    {
        //Play Animation
        enemyController.GetAnimator_EB().Play(AnimHash_KnockOut);

        //Reset variables
        currentTime = 0f;
        isInRecovery = false;
    }

    public override void OnBehaviourExit_EC()
    {
        enemyController.SetVelocityX_EB(0f);
    }

    public override void OnBehaviourUpdate_EC()
    {
        switch(isInRecovery)
        {
            case false: ProcessMove(); break;
            case true: ProcessRecovery(); break;
        }
    }
    private void ProcessMove()
    { 
        //#1 Process Wall bounce
        if (enemyController.isHitByWall) {
            totalMoveDistance *= -1f;
        }

        //#2 Process State transition — skip on the first frame (currentTime==0) to avoid a
        //   one-frame false-negative on slopes where vel.x=0 prevents proper ground detection.
        if (!enemyController.isGrounded && currentTime > 0) {
            //이거 근데 이렇게 체크하면, 이전 프레임 기준으로 되는데?
            enemyController.TransitHitBehaviour_EB(currentVelocity, this);
            return;
        }

        //#3 Calculate Velocity of this frame
        currentVelocity = 2f * (totalMoveDistance / totalMoveTime) * (1f - currentTime / totalMoveTime);

        //#4 Change Velocity
        enemyController.SetVelocityX_EB(currentVelocity);

        //#5 Add Time.
        currentTime += Time.deltaTime;

        //#6 Check if the timer ends
        if (currentTime >= totalMoveTime) {
            isInRecovery = true;
            currentTime = 0f;
            enemyController.GetAnimator_EB().Play(AnimHash_Recovery);
            return;
        }
    }

    private void ProcessRecovery()
    {
        //#1 Add Time
        currentTime += Time.deltaTime;

        //#2 No move
        enemyController.SetVelocityX_EB(0f);

        //#2 Check if the timer ends
        if (currentTime >= enemyController.stunRecoveryTime)
        {
            enemyController.ChangeBehaviourToIdle_EB(true);
            return;
        }
    }
}
