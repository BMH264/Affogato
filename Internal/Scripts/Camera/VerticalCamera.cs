using UnityEngine;

public class VerticalCamera : CameraControllerBase
{    
    [Header("Vertical Movement Settings")]
    [SerializeField] private float idealHeightOffset = 0f;  // 이상적인 높이 오프셋

    private Camera cameraComponent;

    protected override void Start()
    {
        base.Start();
        cameraComponent = GetComponent<Camera>();
    }

    protected override float UpdateVerticalPosition(float _targetY)
    {
        // 타겟의 중심 Y 위치 + 이상적인 높이 오프셋으로 이동
        float idealY = target.GetCollider_Camera().bounds.center.y + idealHeightOffset;
        return Mathf.SmoothDamp(transform.position.y, idealY, ref smoothVelocityY, verticalSmoothTime);
    }

    protected override void OnDrawGizmos()
    {
        base.OnDrawGizmos();

        // 카메라 컴포넌트 가져오기 (에디터/플레이 모드 모두 대응)
        Camera cam = Application.isPlaying ? cameraComponent : GetComponent<Camera>();
        if (cam == null) return;

        // 이상적인 높이를 나타내는 파란색 선 그리기
        Gizmos.color = Color.blue;
        float cameraWidth = cam.orthographicSize * cam.aspect;
        Vector3 idealPosition = transform.position;
        idealPosition.y = transform.position.y - idealHeightOffset;

        Vector3 lineStart = idealPosition + Vector3.left * cameraWidth;
        Vector3 lineEnd = idealPosition + Vector3.right * cameraWidth;
        Gizmos.DrawLine(lineStart, lineEnd);
    }
}
