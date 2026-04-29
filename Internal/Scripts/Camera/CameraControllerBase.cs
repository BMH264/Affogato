using UnityEngine;

public abstract class CameraControllerBase : MonoBehaviour
{
    #region Inspector Area
    [Header("Follow Settings")]
    public PhysicalObject target;
    public Vector2 focusAreaSize = new Vector2(1.2f, 3f);
    public Vector2 cameraOffset = new Vector2(0, 1f);
    protected PhysicalObject.CollisionInfo targetCollisionInfo => target.collisionInfo;
    protected bool targetIsGrounded => targetCollisionInfo.below;

    protected FocusArea focusArea;

    [Header("LookAhead Settings")]
    [SerializeField] float lookAheadDistanceX = 1f;
    [SerializeField] float lookAheadSmoothTimeX = 0.4f;
    [SerializeField] protected float verticalSmoothTime = 0.2f;

    private float currentLookAheadX;
    private float targetLookAheadX;
    private float lookAheadDirectionX;
    private float smoothLookVelocityX;
    private bool isLookAheadStopped;

    protected float smoothVelocityY;

    [Header("Camera Bounds")]
    [SerializeField] protected CameraBounds cameraBounds;

    [Header("Debug Settings"), SerializeField]
    private bool showGizmos;
    [SerializeField] private Color gizmoColor = new Color(1f, 0f, 0f, 0.3f);
    #endregion

    #region FocusArea Struct
    protected struct FocusArea {
        public Vector2 center;
        public Vector2 velocity;
        float left, right;
        float top, bottom;
        public FocusArea(Bounds targetBounds, Vector2 size) {
            left = targetBounds.center.x - size.x / 2;
            right = targetBounds.center.x + size.x / 2;
            bottom = targetBounds.min.y;
            top = targetBounds.min.y + size.y;

            velocity = Vector2.zero;
            center.x = (left + right) / 2;
            center.y = (top + bottom) / 2;
        }

        public void UpdateFocusArea(Bounds targetBounds)
        {
            float shiftX = 0;
            if (targetBounds.min.x < left) {
                shiftX = targetBounds.min.x - left;
            }
            else if (targetBounds.max.x > right) {
                shiftX = targetBounds.max.x - right;
            }
            left += shiftX;
            right += shiftX;

            float shiftY = 0;
            if (targetBounds.min.y < bottom)
            {
                shiftY = targetBounds.min.y - bottom;
            }
            else if (targetBounds.max.y > top)
            {
                shiftY = targetBounds.max.y - top;
            }
            bottom += shiftY;
            top += shiftY;

            center.x = (left + right) / 2;
            center.y = (top + bottom) / 2;

            velocity.x = shiftX;
            velocity.y = shiftY;
        }
    }
    #endregion

    #region MonoBehaviour
    protected virtual void Start()
    {
        focusArea = new FocusArea (target.GetCollider_Camera().bounds, focusAreaSize);
    }

    private void LateUpdate() {
        focusArea.UpdateFocusArea(target.GetCollider_Camera().bounds);

        UpdateLookForward();
        
        UpdateCameraMovement();
    }

    protected virtual void OnDrawGizmos()
    {
        if(target == null || target.GetCollider_Camera() == null || !showGizmos) return;

        Gizmos.color = gizmoColor;

        if (Application.isPlaying) {
            Gizmos.DrawCube(focusArea.center, focusAreaSize);
        }
        else {
            Gizmos.DrawCube(target.GetCollider_Camera().bounds.center, focusAreaSize);
        }
    }
    #endregion

    #region Camera Movement
    private void UpdateLookForward()
    {
        Vector2 focusPosition = focusArea.center + cameraOffset;

        if (focusArea.velocity.x != 0)
        {
            lookAheadDirectionX = Mathf.Sign(focusArea.velocity.x);
            if (Mathf.Sign(target.inputValue.x) == Mathf.Sign(focusArea.velocity.x) && target.inputValue.x != 0)
            {
                isLookAheadStopped = false;
                targetLookAheadX = lookAheadDistanceX * lookAheadDirectionX;
            }
            else
            {
                if (!isLookAheadStopped)
                {
                    isLookAheadStopped = true;
                    targetLookAheadX = currentLookAheadX + (lookAheadDistanceX * lookAheadDirectionX - currentLookAheadX) / 4f;
                }
            }
        }
        currentLookAheadX = Mathf.SmoothDamp(currentLookAheadX, targetLookAheadX, ref smoothLookVelocityX, lookAheadSmoothTimeX);
    }

    private void UpdateCameraMovement()
    {
        Vector2 focusPosition = focusArea.center + cameraOffset;

        focusPosition += Vector2.right * currentLookAheadX;

        focusPosition.y = UpdateVerticalPosition(focusPosition.y);

        
        ClampToBounds(ref focusPosition);

        this.transform.position = (Vector3)focusPosition + Vector3.forward * -10f;
    }

    protected virtual float UpdateVerticalPosition(float _targetY)
    {
        return Mathf.SmoothDamp(transform.position.y, _targetY, ref smoothVelocityY, verticalSmoothTime);
    }

    #endregion

    #region Camera Boundary
    protected virtual void ClampToBounds(ref Vector2 _focusPosition)
    {
        if (cameraBounds == null) return;
        float cameraHeight = Camera.main.orthographicSize;
        float cameraWidth = cameraHeight * Camera.main.aspect;

        _focusPosition = cameraBounds.ClampPointToBounds(_focusPosition, cameraWidth, cameraHeight);
    }

    #endregion
}
