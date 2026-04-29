using UnityEngine;

public interface IDamageable
{
    int AllyMarker { get; set; }
    AttackResult OnAttackHit(AttackInfo attackInfo, bool checkDeath = true);
}
