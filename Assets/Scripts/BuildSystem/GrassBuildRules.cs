using UnityEngine;

/// <summary>
/// Valida si un punto del suelo es "pasto" construible: no sobre el camino ni bajo la barra superior (HUD).
/// </summary>
public static class GrassBuildRules
{
    public static float PathStripHalfWidth = 1.05f;

    /// <summary>Franja superior (px): no construible; alinear con el alto del HUD.</summary>
    public static float TopHudBlockScreenHeight = 40f;

    static Transform _waypointsRoot;
    static ObstacleBuildMask _obstacleMask;

    public static bool IsPointOverBuildableGrass(Vector3 worldPoint)
    {
        if (IsTooCloseToEnemyPath(worldPoint, PathStripHalfWidth))
            return false;
        if (IsWorldPointInTopHudScreenBand(worldPoint))
            return false;
        if (IsOverObstacle(worldPoint))
            return false;
        return true;
    }

    static ObstacleBuildMask EnsureObstacleMask()
    {
        if (_obstacleMask != null)
            return _obstacleMask;
        _obstacleMask = Object.FindFirstObjectByType<ObstacleBuildMask>();
        return _obstacleMask;
    }

    public static bool IsOverObstacle(Vector3 worldPoint)
    {
        ObstacleBuildMask mask = EnsureObstacleMask();
        return mask != null && mask.IsBlocked(worldPoint);
    }

    static Transform EnsureWaypointsRoot()
    {
        if (_waypointsRoot != null)
            return _waypointsRoot;
        GameObject root = GameObject.Find("Waypoints");
        _waypointsRoot = root != null ? root.transform : null;
        return _waypointsRoot;
    }

    /// <summary>True si el punto del mundo proyecta dentro de la franja superior (header UI).</summary>
    public static bool IsWorldPointInTopHudScreenBand(Vector3 worldPoint)
    {
        Camera cam = Camera.main;
        if (cam == null)
            return false;

        Vector3 sp = cam.WorldToScreenPoint(worldPoint);
        if (sp.z <= 0f)
            return false;

        return sp.y >= Screen.height - TopHudBlockScreenHeight;
    }

    public static bool IsTooCloseToEnemyPath(Vector3 worldPoint, float halfWidth)
    {
        Transform t = EnsureWaypointsRoot();
        if (t == null || t.childCount < 2)
            return false;

        int n = t.childCount;
        Vector2 p = new Vector2(worldPoint.x, worldPoint.z);
        float best = float.MaxValue;

        for (int i = 0; i < n - 1; i++)
        {
            Vector3 a = t.GetChild(i).position;
            Vector3 b = t.GetChild(i + 1).position;
            Vector2 a2 = new Vector2(a.x, a.z);
            Vector2 b2 = new Vector2(b.x, b.z);
            float d = DistancePointToSegment(p, a2, b2);
            if (d < best)
                best = d;
        }

        return best <= halfWidth;
    }

    static float DistancePointToSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float t = Vector2.Dot(p - a, ab) / (ab.sqrMagnitude + 1e-8f);
        t = Mathf.Clamp01(t);
        Vector2 proj = a + t * ab;
        return Vector2.Distance(p, proj);
    }
}
