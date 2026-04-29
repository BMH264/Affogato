using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteAlways]
[DisallowMultipleComponent]
[RequireComponent(typeof(Collider2D))]
public class WorldColliderDebugGizmos : MonoBehaviour
{
    [Header("Debug Toggle")]
    [SerializeField] private bool enableInPlayMode = true;
    [SerializeField] private bool enableInEditMode = true;

    [Header("Rendering")]
    [SerializeField] private bool showDirectionArrow = true;
    [SerializeField] private float arrowSize = 1f;

    private Collider2D col;

    private static readonly Color PlatformFill = new Color(0.05f, 0.65f, 1.0f, 0.44f);
    private static readonly Color PlatformOutline = new Color(0.05f, 0.65f, 1.0f, 1.0f);
    private static readonly Color OneWayFill = new Color(1.0f, 0.55f, 0.1f, 0.44f);
    private static readonly Color OneWayOutline = new Color(1.0f, 0.55f, 0.1f, 1.0f);
    private static readonly Color ArrowColor = new Color(0.1f, 0.1f, 0.1f, 1.0f);

    private void Awake()
    {
        Cache();
    }

    private void OnEnable()
    {
        Cache();
    }

    private void Cache()
    {
        if (col == null) col = GetComponent<Collider2D>();
    }

    private void OnDrawGizmos()
    {
        bool isPlaying = Application.isPlaying;
        if (isPlaying && !enableInPlayMode) return;
        if (!isPlaying && !enableInEditMode) return;

        if (col == null) Cache();
        if (col == null) return;

        bool isOneWay = gameObject.CompareTag("OneWayPlatform");
        bool isDropThrough = gameObject.CompareTag("DropThroughPlatform");

        Color fill = (isOneWay || isDropThrough) ? OneWayFill : PlatformFill;
        Color outline = (isOneWay || isDropThrough) ? OneWayOutline : PlatformOutline;

        Matrix4x4 oldMatrix = Gizmos.matrix;
        Gizmos.matrix = transform.localToWorldMatrix;
        try
        {
            DrawColliderFilledAndOutlinedLocal(col, fill, outline);

            if (showDirectionArrow && (isOneWay || isDropThrough))
            {
                DrawDirectionalArrowLocal(GetArrowCenterLocal(col), arrowSize, isDropThrough);
            }
        }
        finally
        {
            Gizmos.matrix = oldMatrix;
        }
    }

    private static Vector2 GetArrowCenterLocal(Collider2D collider)
    {
        return collider.offset;
    }

    private static void DrawDirectionalArrowLocal(Vector2 center, float size, bool isBidirectional)
    {
        float arrowHeadSize = size * 0.25f;
        Vector2 arrowTop = center + Vector2.up * size;
        Vector2 arrowBottom = isBidirectional ? (center - Vector2.up * size) : center;

        Gizmos.color = ArrowColor;
        Gizmos.DrawLine(arrowBottom, arrowTop);

        Vector2 topLeft = arrowTop + new Vector2(-arrowHeadSize, -arrowHeadSize);
        Vector2 topRight = arrowTop + new Vector2(arrowHeadSize, -arrowHeadSize);
        Gizmos.DrawLine(arrowTop, topLeft);
        Gizmos.DrawLine(arrowTop, topRight);

        if (isBidirectional)
        {
            Vector2 bottomLeft = arrowBottom + new Vector2(-arrowHeadSize, arrowHeadSize);
            Vector2 bottomRight = arrowBottom + new Vector2(arrowHeadSize, arrowHeadSize);
            Gizmos.DrawLine(arrowBottom, bottomLeft);
            Gizmos.DrawLine(arrowBottom, bottomRight);
        }
    }

    private static void DrawColliderFilledAndOutlinedLocal(Collider2D collider, Color fill, Color outline)
    {
        switch (collider)
        {
            case BoxCollider2D box:
                DrawFilledBoxLocal(box, fill, outline);
                return;

            case PolygonCollider2D poly:
                DrawFilledPolygonLocal(poly, fill, outline);
                return;

            case EdgeCollider2D edge:
                DrawThickEdgeLocal(edge, outline);
                return;
        }

        DrawFallbackBoundsWorld(collider, fill, outline);
    }

    private static void DrawFilledBoxLocal(BoxCollider2D box, Color fill, Color outline)
    {
        Vector3 center = box.offset;
        Vector3 size = new Vector3(box.size.x, box.size.y, 0.05f);

        Gizmos.color = fill;
        Gizmos.DrawCube(center, size);

        Gizmos.color = outline;
        Gizmos.DrawWireCube(center, size);
    }

    private static void DrawFilledPolygonLocal(PolygonCollider2D poly, Color fill, Color outline)
    {
#if UNITY_EDITOR
        Handles.zTest = UnityEngine.Rendering.CompareFunction.Always;

        int pathCount = Mathf.Max(1, poly.pathCount);
        for (int p = 0; p < pathCount; p++)
        {
            Vector2[] pts = poly.GetPath(p);
            if (pts == null || pts.Length < 3) continue;

            Vector3[] verts = new Vector3[pts.Length];
            for (int i = 0; i < pts.Length; i++)
            {
                verts[i] = (Vector3)(pts[i] + poly.offset);
            }

            using (new Handles.DrawingScope(fill, Gizmos.matrix))
            {
                Handles.DrawAAConvexPolygon(verts);
            }

            using (new Handles.DrawingScope(outline, Gizmos.matrix))
            {
                for (int i = 0; i < verts.Length; i++)
                {
                    Vector3 a = verts[i];
                    Vector3 b = verts[(i + 1) % verts.Length];
                    Handles.DrawAAPolyLine(3f, a, b);
                }
            }
        }
#else
        // In player builds we avoid UnityEditor APIs; fall back to outline.
        Gizmos.color = outline;
        Vector2[] points = poly.points;
        Vector2 offset = poly.offset;
        if (points != null && points.Length >= 2)
        {
            for (int i = 0; i < points.Length; i++)
            {
                Vector3 a = (Vector3)(points[i] + offset);
                Vector3 b = (Vector3)(points[(i + 1) % points.Length] + offset);
                Gizmos.DrawLine(a, b);
            }
        }
#endif
    }

    private static void DrawThickEdgeLocal(EdgeCollider2D edge, Color outline)
    {
#if UNITY_EDITOR
        Vector2[] pts = edge.points;
        if (pts == null || pts.Length < 2) return;

        Vector3[] verts = new Vector3[pts.Length];
        for (int i = 0; i < pts.Length; i++)
        {
            verts[i] = (Vector3)(pts[i] + edge.offset);
        }

        using (new Handles.DrawingScope(outline, Gizmos.matrix))
        {
            Handles.DrawAAPolyLine(6f, verts);
        }
#else
        Gizmos.color = outline;
        Vector2[] pts = edge.points;
        if (pts == null || pts.Length < 2) return;
        for (int i = 0; i < pts.Length - 1; i++)
        {
            Vector3 a = (Vector3)(pts[i] + edge.offset);
            Vector3 b = (Vector3)(pts[i + 1] + edge.offset);
            Gizmos.DrawLine(a, b);
        }
#endif
    }

    private static void DrawFallbackBoundsWorld(Collider2D collider, Color fill, Color outline)
    {
        Bounds b = collider.bounds;
        Vector3 worldCenter = b.center;
        Vector3 worldSize = new Vector3(b.size.x, b.size.y, 0.05f);

        Matrix4x4 old = Gizmos.matrix;
        Gizmos.matrix = Matrix4x4.identity;
        try
        {
            Gizmos.color = fill;
            Gizmos.DrawCube(worldCenter, worldSize);

            Gizmos.color = outline;
            Gizmos.DrawWireCube(worldCenter, worldSize);
        }
        finally
        {
            Gizmos.matrix = old;
        }
    }
}

