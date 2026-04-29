using UnityEngine;

public class CorridorCameraController : CameraControllerBase
{
    //Created and Edited by Cursor - Claude 3.5 sonnet

    [Header("Corridor Settings")]
    [SerializeField] private float fixedYPosition;

    [Header("Corridor Gizmo Settings")]
    [SerializeField] private bool showCorridorGizmos = true;
    [SerializeField] private Color corridorGizmoColor = new Color(1f, 1f, 0f, 0.5f);
    [SerializeField] private float corridorGizmoLength = 20f;

    private Camera cameraComponent;

    protected override void Start()
    {
        base.Start();
        cameraComponent = GetComponent<Camera>();
    }

    protected override float UpdateVerticalPosition(float _targetY)
    {
        // Y축은 항상 고정된 위치 사용
        return fixedYPosition;
    }

    protected override void OnDrawGizmos()
    {
        base.OnDrawGizmos();

        if (!showCorridorGizmos) return;

        Camera cam = Application.isPlaying ? cameraComponent : GetComponent<Camera>();
        if (cam == null) return;

        float cameraHeight = cam.orthographicSize;
        Vector3 cameraPos = Application.isPlaying ? transform.position : transform.position;
        cameraPos.y = fixedYPosition;

        Vector3 topLine = cameraPos + Vector3.up * cameraHeight;
        Vector3 bottomLine = cameraPos - Vector3.up * cameraHeight;

        Gizmos.color = corridorGizmoColor;

        // 상단 경계선
        Vector3 topStart = topLine + Vector3.left * (corridorGizmoLength * 0.5f);
        Vector3 topEnd = topLine + Vector3.right * (corridorGizmoLength * 0.5f);
        Gizmos.DrawLine(topStart, topEnd);

        // 하단 경계선
        Vector3 bottomStart = bottomLine + Vector3.left * (corridorGizmoLength * 0.5f);
        Vector3 bottomEnd = bottomLine + Vector3.right * (corridorGizmoLength * 0.5f);
        Gizmos.DrawLine(bottomStart, bottomEnd);
    }

    private void OnValidate()
    {
        // focusArea의 y값을 최소화
        focusAreaSize.y = Mathf.Min(focusAreaSize.y, 1f);
    }
}