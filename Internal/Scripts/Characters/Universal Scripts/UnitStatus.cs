using UnityEngine; 
public class UnitStatus : MonoBehaviour, IDamageable //이거 인터페이스를 여기다 붙히는게 맞나?
{

    [Header("Stats"), SerializeField] private UnitStatsDatabaseSO unitStatsDatabaseSO;
    [SerializeField] private int iD;
    [field: SerializeField] public int allyMarker { get; private set; } = 1;
    int IDamageable.AllyMarker { get => allyMarker; set => allyMarker = value; }

    [SerializeField] Transform damageTextPosition;

    [SerializeField] private UnitStats runtimeCopy; // Not gonna use Database at this moment.
    public int maxHealth => Mathf.RoundToInt((runtimeCopy.maxHealth) * (isNight && isNocturnal ? 1.5f : 1f));
    public int maxStamina => Mathf.RoundToInt((runtimeCopy.maxStamina) * (isNight && isNocturnal ? 1.5f : 1f));
    public ElementType type => runtimeCopy.elementalType;
    public float offense => runtimeCopy.offense * (isNight && isNocturnal ? 1.5f : 1f);
    public float defense => runtimeCopy.defense * (isNight && isNocturnal ? 1.3f : 1f);
    public float typeDefense => runtimeCopy.typeDefense * (isNight && isNocturnal ? 1.3f : 1f);
    public bool isElemental => runtimeCopy.isElemental;
    public bool isNocturnal => runtimeCopy.isNocturnal;

    public bool isDead = false;

    private bool isNight;

    public int runTimeHealth;
    public int runTimeStamina;

    #region MonoBehaviour
    private void OnEnable()
    {
        if (unitStatsDatabaseSO?.DataList.Count < iD + 1 || iD < 0)
            return;

        //Apply Stats
        runtimeCopy = unitStatsDatabaseSO.DataList[iD];

        runTimeHealth = maxHealth;
        runTimeStamina = maxStamina;
        isDead = false;
    }
    #endregion

    # region IDamageable 

    public AttackResult OnAttackHit(AttackInfo _attack, bool _checkDeath = true) //IDamageable Interface
    {
        if (isDead)
            return AttackResult.Missed;

        AttackResult hitResult = AttackResult.Hit;

        //1. Apply Def
        _attack.ApplyDefense(defense);
        _attack.ApplyTypeDefense(typeDefense);
        _attack.DoElementalThing(type, isElemental);

        //2. Communicate with Behaviour
        if (hitCommuicator_EC != null)
            hitResult = hitCommuicator_EC(ref _attack); // <- Crit, Back attack, Guard check, Knockback here

        //4. Process Critical Hit
        bool isCritical = ((hitResult == AttackResult.Hit) && (_attack.criticalChance > UnityEngine.Random.Range(0, 100)));
        if (isCritical)
            _attack.IsCritical();

        //5. Process Stamina Loss
        ProcessStaminaDamage(_attack);

        //6. Process Health Loss and Check Death
        ProcessHealthDamage(_attack, _checkDeath);

        return hitResult;
    }

    private void ProcessHealthDamage(AttackInfo _attack, bool _checkDeath)
    {
        int damage = (_attack.damage + _attack.elementalDamage);
        runTimeHealth -= damage;
        OnDamaged?.Invoke(_attack);
        
        Manager_DamageBuffer.Instance.ShowDamageText(damage, transform.position);
       
        if (runTimeHealth <= 0 && !isDead) {
            if (_checkDeath) {
                OnDeath?.Invoke(_attack);
                isDead = true;
            }
            else { 
                runTimeHealth = 1;
            }
        }
    }

    private void ProcessStaminaDamage(AttackInfo _attack)
    {
        runTimeStamina -= _attack.staminaReduction;

        if (runTimeStamina <= 0) 
            OnStaminaDepleted?.Invoke(_attack);
    }

    #endregion

    #region Hit Communicators
    public delegate AttackResult AttackInfoModifier(ref AttackInfo _attackInfo);
    private event AttackInfoModifier hitCommuicator_EC;
    public void SetAttackInfoModifier_EC(AttackInfoModifier _attackInfoModifier)
        =>  hitCommuicator_EC = _attackInfoModifier;
    #endregion

    #region Hit Events
    public event System.Action<AttackInfo> OnDamaged;
    public event System.Action<AttackInfo> OnDeath;
    public event System.Action<AttackInfo> OnStaminaDepleted;
    #endregion

    #region Universial Communicators
    /// <summary> Check if current Health percentage is same or less then target threshold.</summary>
    public bool CheckHealthRatio_Multiple(int _threshold) => (float)runTimeHealth / (float)maxHealth * 100f <= _threshold;

    #endregion
}
