 using UnityEngine;

/// <summary> Default Stagger. Go to Idle state when finished with recovery time. </summary>
public class HitBehaviour_StaggerDefault : HitBehaviour
{
    private static readonly int AnimHash_HitF = Animator.StringToHash("HitF");
    private static readonly int AnimHash_HitB = Animator.StringToHash("HitB");
    public HitBehaviour_StaggerDefault() { }

    private const float basicMoveTime = 0.4f;

    private float totalMoveTime; // = T
    private float totalMoveDistance; // = d

    private float movedTime; // = t
    private float currentVelocity; // = v

    private const float minimumSlideOffset = 0.15f;
    private bool isSlide;
    private bool hasMoved;

    /// <summary> Uniformly Accelerated Motion. </summary>
    public override void SetHit_EC(Vector2 _distanceVector)
    {
        float knockBackRes = (100 - enemyController.knockBackResX) / 100f;

        totalMoveDistance = _distanceVector.x * knockBackRes;
        totalMoveTime = basicMoveTime * knockBackRes;
        // #region agent log
        try { long _ts=System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(); System.IO.File.AppendAllText(System.IO.Path.GetFullPath(UnityEngine.Application.dataPath+"/../debug-a57db4.log"),"{\"sessionId\":\"a57db4\",\"runId\":\"run1\",\"hypothesisId\":\"H1-H4\",\"location\":\"StaggerDefault:SetHit_EC\",\"message\":\"Stagger_SetHit\",\"data\":{\"dt\":"+UnityEngine.Time.deltaTime.ToString("F5")+",\"frame\":"+UnityEngine.Time.frameCount+",\"dist\":"+totalMoveDistance.ToString("F4")+",\"time\":"+totalMoveTime.ToString("F4")+",\"isSlide_predicted\":\""+((UnityEngine.Mathf.Abs(totalMoveDistance) >= 0.15f ? "true" : "false"))+"\"},\"timestamp\":"+_ts+"}\n"); } catch {}
        // #endregion
        //totalMoveTime = Mathf.Sqrt(Mathf.Abs(-2f * _distanceVector.x / fraction)) * knockBackRes;
    }
    public override void TransitHit_EC(float _startVelocityX) { }
    public override void OnBehaviourEnter_EC()
    {
        //Play Animation
        if (enemyController.facingDriectionX == Mathf.Sign(totalMoveDistance)) {
            enemyController.GetAnimator_EB().Play(AnimHash_HitB);
        }
        else {
            enemyController.GetAnimator_EB().Play(AnimHash_HitF);
        }

        //Reset variables
        movedTime = 0f;
        isSlide = minimumSlideOffset <= Mathf.Abs(totalMoveDistance);
        hasMoved = false;
    }

    public override void OnBehaviourExit_EC()
    {
        enemyController.SetVelocityX_EB(0f);
    }

    public override void OnBehaviourUpdate_EC()
    {
        //#1 Process State transition
        if (enemyController.isGrounded == false)
        {
            enemyController.TransitHitBehaviour_EB(currentVelocity, this);
            return;
        }

        switch(isSlide)
        {
            case true:
                //#1 Process Wall bounce
                if (enemyController.isHitByWall) totalMoveDistance *= -1f;

                //#2 Calculate Velocity of this frame
                currentVelocity = 2f * (totalMoveDistance / totalMoveTime) * (1f - movedTime / totalMoveTime);

                //#3 Change Velocity
                enemyController.SetVelocityX_EB(currentVelocity);
                break;

            case false:
                if (!hasMoved) {
                    //#1 한 프레임에 totalMoveDistance만큼 이동 (EnemyController가 v * dt로 Move 호출하므로 v = 거리/dt).
                    hasMoved = true;
                    float dt = Mathf.Max(Time.deltaTime, 1e-5f);
                    // #region agent log
                    try { long _ts=System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(); System.IO.File.AppendAllText(System.IO.Path.GetFullPath(UnityEngine.Application.dataPath+"/../debug-a57db4.log"),"{\"sessionId\":\"a57db4\",\"runId\":\"run1\",\"hypothesisId\":\"H4\",\"location\":\"StaggerDefault:CaseFalse\",\"message\":\"Stagger_CaseFalse_Velocity\",\"data\":{\"dt\":"+dt.ToString("F5")+",\"totalMoveDist\":"+totalMoveDistance.ToString("F4")+",\"velocitySet\":"+((totalMoveDistance/dt)).ToString("F3")+"},\"timestamp\":"+_ts+"}\n"); } catch {}
                    // #endregion
                    enemyController.SetVelocityX_EB(totalMoveDistance / dt);
                    break;
                }
                enemyController.SetVelocityX_EB(0f);
                break;
        }

        //#5 Add Time.
        movedTime += Time.deltaTime;

        //#6 Check if the timer ends.
        if (movedTime >= totalMoveTime) {
            enemyController.ChangeBehaviourToIdle_EB(true);
            return;
        }
    }
}
