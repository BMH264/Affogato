using UnityEngine;
using UnityEngine.WSA;

public class DamageParticle : MonoBehaviour
{
    private enum ParticleDirection { Random = 0, DirectionOfAttack = 1, OppositeFromAttack = 2, Custom = 3 }
    [Header("Trajectory Setting")]
    [SerializeField] private ParticleDirection shootingOption;
    [SerializeField, Range(-90f, 90f)] private int deviationDegA = -45;
    [SerializeField, Range(-90f, 90f)] private int deviationDegB = +85;
    [SerializeField] private float particleSpeed = 20f; //gonna be const //이거 고각도면 별도로 보정해주고 싶은데
    [SerializeField] private float gravityY = -50f; //gonna be const 

    [Header("Instantiate Setting")]
    [SerializeField] private DamageParticleController damageParticleController;
    [SerializeField] private Transform instantiatePosition;

    #region Mono Behaviour
    private void Awake()
    {
        if (damageParticleController == null)
            return;

        UnitStatus status = GetComponent<UnitStatus>();
        if (status != null)
            status.OnDamaged += InstantiateParticle_US;
    }
    private void OnDestroy()
    {
        UnitStatus status = GetComponent<UnitStatus>();
        if (status != null)
            status.OnDamaged -= InstantiateParticle_US;
    }
    #endregion

    #region InstantiateParticle
    private void InstantiateParticle_US(AttackInfo _attack)
    {
        Transform spawnTransform = (instantiatePosition != null) ? instantiatePosition : gameObject.transform;

        int minDeviationDeg = Mathf.Min(deviationDegA, deviationDegB);
        int maxDeviationDeg = Mathf.Max(deviationDegA, deviationDegB);

        Vector2 particleVelocity = CalculateLaunchAngle(minDeviationDeg, maxDeviationDeg, _attack.attackDirectionX);
        damageParticleController.InstantiateParticle_DP(spawnTransform, particleVelocity, gravityY);

        if (CheckHeavyStrike(_attack.knockBackVector)) {
            particleVelocity = CalculateLaunchAngle(minDeviationDeg, maxDeviationDeg, _attack.attackDirectionX);
            damageParticleController.InstantiateParticle_DP(spawnTransform, particleVelocity, gravityY);

            particleVelocity = CalculateLaunchAngle(minDeviationDeg, maxDeviationDeg, _attack.attackDirectionX);
            damageParticleController.InstantiateParticle_DP(spawnTransform, particleVelocity, gravityY);
        }
    }

    #endregion

    #region Calculating Methods
    private bool CheckHeavyStrike(Vector2 _knockBack)
    {
        return (_knockBack.y != 0) || (0.15f < Mathf.Abs(_knockBack.x));
    }

    private Vector2 CalculateLaunchAngle(int _minDeviationDeg, int _maxDeviationDeg, int _attackDirectionX)
    {
        int deviationDeg = Random.Range(_minDeviationDeg, _maxDeviationDeg);

        float x = Mathf.Cos(deviationDeg * Mathf.Deg2Rad);
        float y = Mathf.Sin(deviationDeg * Mathf.Deg2Rad);

        switch (shootingOption)
        {
            case ParticleDirection.Random:
                x *= (Random.value <= 0.5f) ? 1 : -1;
                break;
            case ParticleDirection.DirectionOfAttack:
                x *= (int)Mathf.Sign(_attackDirectionX);
                break;
            case ParticleDirection.OppositeFromAttack:
                x *= -(int)Mathf.Sign(_attackDirectionX);
                break;
        }

        return new Vector2(x, y) * particleSpeed;
    }

    #endregion
}
