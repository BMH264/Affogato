using UnityEngine;

[RequireComponent(typeof(Animator))]
public class AnimationListener : MonoBehaviour
{
    private EnemyController enemyController;
    private IReceiveAnimationCallback receiverBehaviour
    {
        get
        {
            if (enemyController == null)
                return null;

            IReceiveAnimationCallback currentUnitBehaviour = enemyController.currentBehaviour as IReceiveAnimationCallback;
            return currentUnitBehaviour;
        }
    }
    private void Awake()
    {
        // Animator can live on a child object, so look up the hierarchy.
        enemyController = GetComponentInParent<EnemyController>();
            if (enemyController == null) {
                Debug.LogError($"{nameof(AnimationListener)}: {nameof(EnemyController)} not found in parents.", this);
            }
    }

    public void AnimationFinished_AE()
    {
        if (receiverBehaviour == null)
            return;

        receiverBehaviour.OnAnimationFinished_AL();
         
    }
    public void AnimationCallbackType1_AE()
    {
        if (receiverBehaviour == null)
            return;

        receiverBehaviour.OnAnimationCallback_AL();
    }
    public void AnimationCallbackType2_AE(int _num)
    {
        if (receiverBehaviour == null)
            return; 

        receiverBehaviour.OnAnimationCallback_AL(_num);
    }
}
