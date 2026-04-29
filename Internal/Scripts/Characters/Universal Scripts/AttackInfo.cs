using UnityEngine;

[System.Serializable]
public struct AttackInfo
{ 
    public AttackType attackType;
    public int attackDirectionX;

    public int allyMarker;

    public int damage;
    public int staminaReduction;
    public int criticalChance;

    public ElementType elementalType;
    public int elementalDamage;

    public Vector2 knockBackVector; //If the knockBackType is stagger, use x value as power.

    public bool isUnblockable;

    #region Damage Calculations
    public void ApplyDefense(float _defense) =>
        damage = Mathf.RoundToInt((float)damage * (100f / (100f + _defense)));

    public void ApplyTypeDefense(float _typeDefense) =>
        elementalDamage = Mathf.RoundToInt((float)elementalDamage * (100f / (100f + _typeDefense)));

    public void DoElementalThing(ElementType _hitElementalType, bool _isElemental)
    {
        if (_isElemental)
            damage = Mathf.RoundToInt((float)damage * 1/6);

        int hitElementalType = (int)_hitElementalType;
        if (hitElementalType == 0)
            return;

        int damageElementalType = (int)elementalType;

        if (hitElementalType == 5) {
            if(damageElementalType == 5) {
                elementalDamage *= 2;
            }
            else {
                elementalDamage = Mathf.RoundToInt((float)damage * 0.5f);
            }
            return;
        }

        int typeCompatibility = hitElementalType - damageElementalType;
        if (typeCompatibility < 0)
            typeCompatibility += 4;

        if(typeCompatibility == 3) {
            elementalDamage *= 2;
            return;
        }

        if(typeCompatibility == 1)
        {
            elementalDamage = Mathf.RoundToInt((float)damage * 0.5f);
            return;
        }
    }

    public void IsCritical()
    {
        damage = Mathf.RoundToInt(damage * 1.5f);
        elementalDamage = Mathf.RoundToInt(elementalDamage * 1.5f);
        staminaReduction = Mathf.RoundToInt(staminaReduction * 1.5f);
    }
    #endregion

    #region Field Initializer
    public AttackInfo(int _physicalDamage, int _elementalDamage, ElementType _elementType,
                      Vector2 _knockBackVector,
                      AttackType _attackType, int _attackDirectionX, bool _isUnblockable,
                      int _staminaReduction, int _ciriticalChance,
                      int _allyMarker)
    {
        damage = _physicalDamage;
        elementalDamage = (_elementType != ElementType.None) ? _elementalDamage : 0;
        elementalType = _elementType;

        knockBackVector = _knockBackVector;

        attackType = _attackType; attackDirectionX = _attackDirectionX; isUnblockable = _isUnblockable;

        staminaReduction = _staminaReduction; criticalChance = _ciriticalChance;
        allyMarker = _allyMarker;
    }
    #endregion

}
public enum AttackType { Cut, Blunt }

public enum ElementType { None = 0, Flame = 1, Water = 2, Electric = 3, Earth = 4, Aether = 5 }

/// <summary>Higher underlying value = higher priority when merging multi-target results (max selection).</summary>
public enum AttackResult { Missed = 0, Hit = 1, Blocked = 2, Deflected = 3 }
