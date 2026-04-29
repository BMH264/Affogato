using UnityEngine;

[CreateAssetMenu(fileName = "DamageParticleDatabase", menuName = "DatabaseSO/DamageParticle", order = 2)]
public class DamageParticleSpriteSO : ScriptableObject
{
    [SerializeField] private Sprite[] bloodDrops = new Sprite[4];
    [SerializeField] private Sprite[] bloodStains = new Sprite[5];
    public Sprite GetBloodDrop_DP() => bloodDrops[Random.Range(0, bloodDrops.Length - 1)];
    public Sprite GetBloodStain_DP() => bloodStains[Random.Range(0, bloodStains.Length - 1)];
}
