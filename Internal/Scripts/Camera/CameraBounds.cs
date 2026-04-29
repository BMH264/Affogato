using UnityEngine;

public class CameraBounds : MonoBehaviour
{
    //Created by Cursor - Claude 3.5 sonnet.
    public enum BoundaryType
    {
        Rectangle,
        Polygon
    }

    [Header("Boundary Settings")]
    [SerializeField] private BoundaryType boundaryType = BoundaryType.Rectangle;

    [Header("Rectangle Bounds")]
    [SerializeField] private Vector2 boundsSize = new Vector2(10f, 10f);

    [Header("Polygon Bounds")]
    [SerializeField] private Vector2[] boundaryPoints;

    [Header("Debug")]
    [SerializeField] private bool showGizmos = true;
    [SerializeField] private Color gizmoColor = new Color(1f, 1f, 0f, 0.3f);

    public Vector2 ClampPointToBounds(Vector2 point, float cameraWidth, float cameraHeight)
    {
        switch (boundaryType)
        {
            case BoundaryType.Rectangle:
                Vector2 min = (Vector2)transform.position - boundsSize * 0.5f + new Vector2(cameraWidth, cameraHeight);
                Vector2 max = (Vector2)transform.position + boundsSize * 0.5f - new Vector2(cameraWidth, cameraHeight);
            return new Vector2(
                Mathf.Clamp(point.x, min.x, max.x),
                Mathf.Clamp(point.y, min.y, max.y)
            );

            case BoundaryType.Polygon:
                if (IsPointWithinPolygon(point))
                    return point;
                return FindNearestPointOnPolygon(point);

            default:
                return point;
        }
    }

    private bool IsPointWithinPolygon(Vector2 point)
    {
        if (boundaryPoints == null || boundaryPoints.Length < 3)
            return true;

        bool inside = false;
        for (int i = 0, j = boundaryPoints.Length - 1; i < boundaryPoints.Length; j = i++)
        {
            Vector2 vertI = transform.TransformPoint(boundaryPoints[i]);
            Vector2 vertJ = transform.TransformPoint(boundaryPoints[j]);

            if (((vertI.y > point.y) != (vertJ.y > point.y)) &&
                (point.x < (vertJ.x - vertI.x) * (point.y - vertI.y) / (vertJ.y - vertI.y) + vertI.x))
            {
                inside = !inside;
            }
        }
        return inside;
    }

    private Vector2 FindNearestPointOnPolygon(Vector2 point)
    {
        if (boundaryPoints == null || boundaryPoints.Length < 2)
            return point;

        Vector2 nearest = point;
        float minDist = float.MaxValue;

        for (int i = 0; i < boundaryPoints.Length; i++)
        {
            int nextI = (i + 1) % boundaryPoints.Length;
            Vector2 start = transform.TransformPoint(boundaryPoints[i]);
            Vector2 end = transform.TransformPoint(boundaryPoints[nextI]);

            Vector2 nearestOnSegment = FindNearestPointOnSegment(point, start, end);
            float dist = Vector2.Distance(point, nearestOnSegment);

            if (dist < minDist)
            {
                minDist = dist;
                nearest = nearestOnSegment;
            }
        }

        return nearest;
    }

    private Vector2 FindNearestPointOnSegment(Vector2 point, Vector2 start, Vector2 end)
    {
        Vector2 segment = end - start;
        Vector2 pointVector = point - start;
        float segmentLength = segment.magnitude;
        Vector2 segmentDirection = segment / segmentLength;

        float projection = Vector2.Dot(pointVector, segmentDirection);
        projection = Mathf.Clamp(projection, 0f, segmentLength);

        return start + segmentDirection * projection;
    }

    private void OnDrawGizmos()
    {
        if (!showGizmos) return;

        Gizmos.color = gizmoColor;

        switch (boundaryType)
        {
            case BoundaryType.Rectangle:
                Gizmos.DrawWireCube(transform.position, boundsSize);
                if (Camera.main != null)
                {
                    Gizmos.color = new Color(gizmoColor.r, gizmoColor.g, gizmoColor.b, 0.5f);
                    float cameraHeight = Camera.main.orthographicSize;
                    float cameraWidth = cameraHeight * Camera.main.aspect;
                    Vector2 movableSize = boundsSize - new Vector2(cameraWidth * 2, cameraHeight * 2);
                    Gizmos.DrawWireCube(transform.position, movableSize);
                }
                break;

            case BoundaryType.Polygon:
                if (boundaryPoints == null || boundaryPoints.Length < 3) return;

                for (int i = 0; i < boundaryPoints.Length; i++)
                {
                    Vector2 current = transform.TransformPoint(boundaryPoints[i]);
                    Vector2 next = transform.TransformPoint(boundaryPoints[(i + 1) % boundaryPoints.Length]);
                    Gizmos.DrawLine(current, next);
                }
                break;
        }
    }
}
