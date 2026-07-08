using UnityEngine;

/// <summary>
/// Grilla booleana de celdas no construibles por obstáculos (piedras, cactus, árboles).
/// Se pinta a mano con la herramienta del editor (ver ObstacleBuildMaskEditor). La consulta GrassBuildRules.
/// </summary>
public class ObstacleBuildMask : MonoBehaviour
{
    public float cellSize = 0.85f;
    public Vector2 origin;
    public int cols;
    public int rows;
    public float groundY = 0f;
    public bool[] blocked = new bool[0];

    public bool IsBlocked(Vector3 worldPoint)
    {
        if (blocked == null || blocked.Length == 0 || cols <= 0 || rows <= 0)
            return false;
        int cx = Mathf.FloorToInt((worldPoint.x - origin.x) / cellSize);
        int cz = Mathf.FloorToInt((worldPoint.z - origin.y) / cellSize);
        if (cx < 0 || cz < 0 || cx >= cols || cz >= rows)
            return false;
        return blocked[cz * cols + cx];
    }

    public bool TryWorldToCell(Vector3 worldPoint, out int cx, out int cz)
    {
        cx = Mathf.FloorToInt((worldPoint.x - origin.x) / cellSize);
        cz = Mathf.FloorToInt((worldPoint.z - origin.y) / cellSize);
        return cx >= 0 && cz >= 0 && cx < cols && cz < rows;
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        if (blocked == null || cols <= 0 || rows <= 0 || blocked.Length != cols * rows)
            return;
        Gizmos.color = new Color(1f, 0.15f, 0.1f, 0.45f);
        for (int k = 0; k < rows; k++)
            for (int i = 0; i < cols; i++)
                if (blocked[k * cols + i])
                {
                    Vector3 c = new Vector3(origin.x + (i + 0.5f) * cellSize, groundY + 0.06f, origin.y + (k + 0.5f) * cellSize);
                    Gizmos.DrawCube(c, new Vector3(cellSize * 0.9f, 0.02f, cellSize * 0.9f));
                }
    }
#endif
}
