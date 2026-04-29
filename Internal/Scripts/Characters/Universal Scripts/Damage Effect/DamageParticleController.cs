using UnityEngine;

[RequireComponent(typeof(SpriteRenderer), typeof(PhysicalObject))]
public abstract class DamageParticleController: MonoBehaviour
{
    protected SpriteRenderer spriteRenderer;
    protected PhysicalObject physicalObejct;

    protected Vector2 velocity;
    protected Vector2 input;
    protected float gravity;
    protected bool isLanded = false;

    #region Mono Behaviour
    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        physicalObejct = GetComponent<PhysicalObject>();
    }

    private void Update()
    {
        if (!isLanded)
            OnFlightUpdate();
        else
            OnLandedUpdate();
    }
    #endregion

    #region Instantiation Receivers
    /// <summary> Spawns a particle at the given transform and applies velocity and gravity to the new instance only. </summary>
    public void InstantiateParticle_DP(Transform _instantiatePosition, Vector2 _velocity, float _gravity)
    {
        if (_instantiatePosition == null)
        {
            Debug.LogWarning($"{nameof(DamageParticleController)}: instantiate transform is null.", this);
            return;
        }

        DamageParticleController instance = Instantiate(this, _instantiatePosition.position, _instantiatePosition.rotation);
        instance.ApplySpawnParameters(_velocity, _gravity);
        instance.OnInstatiated();
    }

    /// <summary> Sets movement parameters for a newly spawned particle instance. </summary>
    private void ApplySpawnParameters(Vector2 _velocity, float _gravity)
    {
        isLanded = false;
        velocity = _velocity;
        gravity = _gravity;
    }
    #endregion


    /// <summary> Get sprite and reset values. </summary>
    protected abstract void OnInstatiated();
    protected abstract void OnFlightUpdate();
    protected abstract void OnLandedUpdate();
}
