using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.InputSystem;

public class PlayerInput : MonoBehaviour
{
    private EnemyController enemyController;
    private IPlayerInput receiverBehaviour
    {
        get
        {
            if(enemyController == null)
                return null;

            IPlayerInput currentUnitBehaviour = enemyController.currentBehaviour as IPlayerInput;
            return currentUnitBehaviour;
        }
    }
    
    private Vector2 horizontalInput;
    private float horizontalAxis; //Camera Controller - Stop looking forward needs 'Raw' directional input. The delay of GetAxis value cut into 0 causes problem of player's input checking.
    private Vector2 verticalInput;


    private void Awake()
    {
        enemyController = GetComponent<EnemyController>();
    }
    private void Update()
    {
        IPlayerInput PlayerInupt = receiverBehaviour;
        if (PlayerInupt == null)
            return;

        horizontalAxis = Input.GetAxis("Horizontal");
        horizontalInput.x = Input.GetAxisRaw("Horizontal");
        verticalInput.y = Input.GetAxisRaw("Vertical");


        if(Input.GetKey(KeyCode.Space))
        {
            PlayerInupt.OnJumpInput();
        }
        else if(Input.GetKeyUp(KeyCode.Space))
        {
            PlayerInupt.OnJumpBreak();
        }
        else if(Input.GetKeyDown(KeyCode.A))
        {
            PlayerInupt.OnAttackInput();
        }

        PlayerInupt.OnHorizontalInput(horizontalInput + verticalInput, horizontalAxis);
    }
}

/*
public class InputListener : MonoBehaviour
{
    private Dictionary<KeyCode, System.Action> bindedBehaviours_GetKeyDown = new Dictionary<KeyCode, System.Action>();
    private Dictionary<KeyCode, System.Action> bindedBehaviours_GetKeyHold = new Dictionary<KeyCode, System.Action>();
    private Dictionary<KeyCode, System.Action> bindedBehaviours_GetKeyUp = new Dictionary<KeyCode, System.Action>();

    #region MonoBehaviour
    private void Awake()
    {
        bindedBehaviours_GetKeyDown.Clear();
        bindedBehaviours_GetKeyHold.Clear();
        bindedBehaviours_GetKeyUp.Clear();
    }

    private void Update()
    {
        foreach(KeyCode keyCode in bindedBehaviours_GetKeyDown.Keys) {
            if(Input.GetKeyDown(keyCode)) {
                if(bindedBehaviours_GetKeyDown[keyCode] != null) {
                    bindedBehaviours_GetKeyDown[keyCode].Invoke();
                    return;
                }
            }
        }



    }
    #endregion

    public void BindBehaviour_GetKeyDown(KeyCode _keyCode, System.Action _action)
    {
        if (!bindedBehaviours_GetKeyDown.ContainsKey(_keyCode)) {
            bindedBehaviours_GetKeyDown.Add(_keyCode, _action);
        }
        else {
            Debug.LogWarning(gameObject.name + " requested duplicated key binds: KeyCode." + _keyCode);
        }
    }
    public void BindBehaviour_GetKeyUp(KeyCode _keyCode, System.Action _action)
    {
        if (!bindedBehaviours_GetKeyHold.ContainsKey(_keyCode)) {
            bindedBehaviours_GetKeyHold.Add(_keyCode, _action);
        }
        else {
            Debug.LogWarning(gameObject.name + " requested duplicated key binds: KeyCode." + _keyCode);
        }
    }
    
    public void BindBehaviour_GetKeyHold(KeyCode _keyCode, System.Action _action)
    {
        if (!bindedBehaviours_GetKeyUp.ContainsKey(_keyCode)) {
            bindedBehaviours_GetKeyUp.Add(_keyCode, _action);
        }
        else {
            Debug.LogWarning(gameObject.name + " requested duplicated key binds: KeyCode." + _keyCode);
        }
    }

}
*/