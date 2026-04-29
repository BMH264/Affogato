using UnityEngine;

public class TemoraryPlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 6f;
    private Vector2 directionalInput;
    private float directionXAxis;
    private Vector2 velocity;

    [Header("Jump Management")]
    public float jumpHeight = 5f;
    [SerializeField] private float timeToJumpApex = 0.2f;
    [SerializeField] private JumpBreaking jumpBreaking;
    [System.Serializable]
    private struct JumpBreaking
    {
        public JumpBreakType jumpBreakType;
        public float minJumpHeight;
        public float divideValue;
        public enum JumpBreakType { MinJumpHeight, DivedVelocityY }
    }
    private float gravity;
    private float maxjumpVelocity;
    private float minjumpVelocity;

    #region Requiring Components
    private PhysicalObject physicalObject;
    #endregion

    private void Awake()
    {
        physicalObject = GetComponent<PhysicalObject>();
        CalculateGravity();
    }

    void Update()
    {
        CalculateVelocity();

        physicalObject.Move(velocity * Time.deltaTime, directionalInput);

        //Reset velocity y if bodiy hits the ground or ceilings.
        //Reason why this is below Move() is that while staning on moving platform, platform also call Move() so they might change above/below value.
        if (physicalObject.collisionInfo.above || physicalObject.collisionInfo.below)
        {
            //Making sliding smoothly.
            if (!physicalObject.slopeInfo.slidingDownSlope)
            {
                velocity.y = 0;
            }
        }
    }

    private void CalculateGravity()
    {
        gravity = -(2 * jumpHeight) / Mathf.Pow(timeToJumpApex, 2);

        maxjumpVelocity = Mathf.Abs(gravity) * timeToJumpApex;
        minjumpVelocity = Mathf.Sqrt(2 * Mathf.Abs(gravity) * jumpBreaking.minJumpHeight);
    }
    private void CalculateVelocity()
    {
        float targetVelocityX = directionXAxis * moveSpeed;

        velocity.x = targetVelocityX;
        velocity.y += gravity * Time.deltaTime;
    }

    //Input Settings-----------------------------------------------------------------------------------------------------------
    public void SetDirectionalInput(Vector2 _input, float _directionXAxis)
    {
        directionalInput = _input;
        directionXAxis = _directionXAxis;
    }
    public void SetJumpInput()
    {
        if (physicalObject.collisionInfo.below)
        {
            velocity.y = maxjumpVelocity;
        }
    }
    public void SetJumpInputBreak()
    {
        if (!physicalObject.collisionInfo.below)
        {
            if (velocity.y < minjumpVelocity) return;

            switch (jumpBreaking.jumpBreakType)
            {
                case JumpBreaking.JumpBreakType.MinJumpHeight:
                    velocity.y = minjumpVelocity;
                    break;
                case JumpBreaking.JumpBreakType.DivedVelocityY:
                    velocity.y /= jumpBreaking.divideValue;
                    break;
            }
        }
    }
}
