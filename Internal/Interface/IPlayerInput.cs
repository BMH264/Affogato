using UnityEngine;

public interface IPlayerInput
{
    void OnHorizontalInput(Vector2 _directionalInput, float _horizontalAxis);
    void OnJumpInput();
    void OnJumpBreak();
    void OnAttackInput();

}

