using UnityEngine;
using static UnityEngine.GraphicsBuffer;

public class DefaultCamera : CameraControllerBase
{
    [Header("Vertical Position Settings")]
    private float relativeTargetHeight = 0.3f; 

    private Camera cameraComponent;

    protected override void Start()
    {
        base.Start();
        cameraComponent = GetComponent<Camera>();
    }

    protected override float UpdateVerticalPosition(float _targetY)
    {
        float cameraHeight = cameraComponent.orthographicSize * 2;  
        float targetScreenHeight = cameraHeight * relativeTargetHeight;  
        float idealY = target.GetCollider_Camera().bounds.center.y - targetScreenHeight + (cameraHeight * 0.5f);

  
        
        return Mathf.SmoothDamp(transform.position.y, idealY, ref smoothVelocityY, verticalSmoothTime);
        
    }

    protected override void OnDrawGizmos()
    {
        base.OnDrawGizmos();

        Camera cam = Application.isPlaying ? cameraComponent : GetComponent<Camera>();
        if (cam == null) return;

        float cameraWidth = cam.orthographicSize * cam.aspect;
        Vector3 targetPosition = Application.isPlaying ? target.GetCollider_Camera().bounds.center : transform.position;
        float cameraHeight = cam.orthographicSize * 2;
        float targetScreenHeight = cameraHeight * relativeTargetHeight;

        Vector3 idealPosition = targetPosition;
        idealPosition.y = targetPosition.y - targetScreenHeight + (cameraHeight * 0.5f);

        Gizmos.color = Color.yellow;
        Vector3 targetLine = targetPosition;
        Gizmos.DrawLine(
            targetLine + Vector3.left * cameraWidth * 0.3f,
            targetLine + Vector3.right * cameraWidth * 0.3f
        );

        Gizmos.color = Color.cyan;
        Vector3 cameraLine = idealPosition;
        Gizmos.DrawLine(
            cameraLine + Vector3.left * cameraWidth * 0.3f,
            cameraLine + Vector3.right * cameraWidth * 0.3f
        );
    }

}
