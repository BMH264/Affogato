using UnityEngine;

public class HitBehaviour_StunDefault : HitBehaviour
{
    private static readonly int AnimHash_Stun = Animator.StringToHash("Stun");
    public HitBehaviour_StunDefault() { }

    private bool isKnockedUp;

    private float constantVelocityX;
    private float startVelocityY;
    public override void SetHit_EC(Vector2 _distanceVector)
    {
        if (_distanceVector.y < 0)
            return;

        float knockBackResX = (100 - enemyController.knockBackResX) / 100f;
        float knockBackRes = (100 - enemyController.knockBackResY) / 100f;
        _distanceVector.x *= knockBackResX;
        _distanceVector.y *= knockBackRes;

        float moveTimeToApexHeight = Mathf.Sqrt(Mathf.Abs(-2f * _distanceVector.y / enemyController.gravity));

        // x is interpreted as displacement; convert to constant horizontal velocity over total flight time (2 * timeToApex).
        constantVelocityX = _distanceVector.x / (2f * moveTimeToApexHeight);
        startVelocityY = -1f * moveTimeToApexHeight * enemyController.gravity;
    }
    public override void TransitHit_EC(float _startVelocityX)
    {
        constantVelocityX = _startVelocityX;
        startVelocityY = 0f;
    }

    public override void OnBehaviourEnter_EC()
    {
        enemyController.GetAnimator_EB().Play(AnimHash_Stun);

        isKnockedUp = false;
    }

    public override void OnBehaviourExit_EC()
    {
        enemyController.SetVelocityX_EB(0f);
    }

    public override void OnBehaviourUpdate_EC()
    {
        enemyController.SetVelocityX_EB(constantVelocityX);
        if (!isKnockedUp) {
            isKnockedUp = true;
            enemyController.SetVelocityY_EB(startVelocityY);
            return;
        }

        if (enemyController.isGrounded) {
            // #region agent log
            try { long _ts1=System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(); string _lp1=System.IO.Path.GetFullPath(UnityEngine.Application.dataPath+"/../debug-28cfb6.log"); System.IO.File.AppendAllText(_lp1,"{\"sessionId\":\"28cfb6\",\"hypothesisId\":\"B-D\",\"location\":\"StunDefault:55\",\"message\":\"Stun:TransitToKnockOut\",\"data\":{\"constantVelocityX\":"+constantVelocityX+",\"isGrounded\":true,\"isKnockedUp\":"+isKnockedUp.ToString().ToLower()+"},\"timestamp\":"+_ts1+"}\n"); } catch {}
            // #endregion
            enemyController.TransitHitBehaviour_EB(constantVelocityX, this);
            return;
        }
    }
}
