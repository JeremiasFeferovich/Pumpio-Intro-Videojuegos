using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Pasto válido: relleno uniforme de toda la zona construible + líneas de grilla (no sobre el camino).
/// </summary>
public class PlacementGridVisualizer : MonoBehaviour
{
    [SerializeField]
    [Tooltip("Relleno semitransparente de toda el área donde podés colocar torres.")]
    Color _buildZoneTint = new Color(0.42f, 0.78f, 0.55f, 0.22f);

    [SerializeField]
    [Tooltip("Color de las líneas de la grilla (verde claro).")]
    Color _gridLineColor = new Color(0.62f, 0.95f, 0.68f, 0.5f);

    BuildManager _buildManager;
    Mesh _zoneMesh;
    Mesh _lineMesh;
    MeshFilter _zoneFilter;
    MeshFilter _lineFilter;
    MeshRenderer _zoneRend;
    MeshRenderer _lineRend;
    Bounds _lastBounds;
    bool _initialized;
    float _lastCell;
    Vector2 _lastOrigin;
    int _lastScreenW = -1;
    int _lastScreenH = -1;

    void Awake()
    {
        LevelContrastTheme theme = LevelContrastTheme.Resolve();
        if (theme != null && theme.overrideGrid)
        {
            _buildZoneTint = theme.buildZoneTint;
            _gridLineColor = theme.gridLineColor;
        }
        _zoneMesh = new Mesh { name = "PlacementBuildZoneFill" };
        _lineMesh = new Mesh { name = "PlacementGridLines" };

        var zoneGo = new GameObject("BuildZoneFill");
        zoneGo.transform.SetParent(transform, false);
        _zoneFilter = zoneGo.AddComponent<MeshFilter>();
        _zoneRend = zoneGo.AddComponent<MeshRenderer>();
        _zoneFilter.sharedMesh = _zoneMesh;

        var lineGo = new GameObject("GridLines");
        lineGo.transform.SetParent(transform, false);
        _lineFilter = lineGo.AddComponent<MeshFilter>();
        _lineRend = lineGo.AddComponent<MeshRenderer>();
        _lineFilter.sharedMesh = _lineMesh;

        SetupRenderer(_zoneRend, _buildZoneTint, 2998);
        SetupRenderer(_lineRend, _gridLineColor, 3000);

        _zoneRend.shadowCastingMode = ShadowCastingMode.Off;
        _lineRend.shadowCastingMode = ShadowCastingMode.Off;
        _zoneRend.receiveShadows = false;
        _lineRend.receiveShadows = false;
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        if (_zoneRend != null && _zoneRend.sharedMaterial != null)
            ApplyTintToRenderer(_zoneRend, _buildZoneTint);
        if (_lineRend != null && _lineRend.sharedMaterial != null)
            ApplyTintToRenderer(_lineRend, _gridLineColor);
    }

    static void ApplyTintToRenderer(MeshRenderer mr, Color color)
    {
        Material m = mr.sharedMaterial;
        if (m == null)
            return;
        if (m.HasProperty("_BaseColor"))
            m.SetColor("_BaseColor", color);
        else
            m.color = color;
    }
#endif

    static void SetupRenderer(MeshRenderer mr, Color color, int queue)
    {
        Shader shader = Shader.Find("TowerDefense/BuildOverlayUnlit");
        if (shader == null)
            shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null)
            shader = Shader.Find("Unlit/Color");
        if (shader == null)
            shader = Shader.Find("Sprites/Default");

        Material mat = new Material(shader);
        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", color);
        else
            mat.color = color;
        if (shader.name.Contains("Universal Render Pipeline/Unlit"))
        {
            if (mat.HasProperty("_Surface"))
                mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend"))
                mat.SetFloat("_Blend", 0f);
            if (mat.HasProperty("_AlphaClip"))
                mat.SetFloat("_AlphaClip", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.DisableKeyword("_SURFACE_TYPE_OPAQUE");
        }

        mat.renderQueue = queue;
        if (mat.HasProperty("_SrcBlend"))
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        if (mat.HasProperty("_DstBlend"))
            mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        if (mat.HasProperty("_ZWrite"))
            mat.SetInt("_ZWrite", 0);
        mr.material = mat;
    }

    void LateUpdate()
    {
        _buildManager = BuildManager.instance;
        bool show = _buildManager != null && _buildManager.State == PlacementState.Dragging;

        _zoneRend.enabled = show;
        _lineRend.enabled = show;
        if (!show)
            return;

        GameObject plane = GameObject.Find("Plane");
        if (plane == null)
            return;

        Renderer planeRenderer = plane.GetComponent<Renderer>();
        if (planeRenderer == null)
            return;

        Bounds b = planeRenderer.bounds;
        float cell = _buildManager.GridCellSize;
        Vector2 origin = _buildManager.GridOriginOffset;

        bool screenChanged = _lastScreenW != Screen.width || _lastScreenH != Screen.height;
        if (screenChanged)
        {
            _lastScreenW = Screen.width;
            _lastScreenH = Screen.height;
        }

        if (!_initialized || BoundsChanged(b) || screenChanged || Mathf.Abs(_lastCell - cell) > 0.0001f
            || (_lastOrigin - origin).sqrMagnitude > 0.0001f)
        {
            RebuildMeshes(b, cell, origin);
            _lastBounds = b;
            _lastCell = cell;
            _lastOrigin = origin;
            _initialized = true;
        }
    }

    bool BoundsChanged(Bounds b)
    {
        return Vector3.SqrMagnitude(_lastBounds.center - b.center) > 0.0001f
            || Vector3.SqrMagnitude(_lastBounds.extents - b.extents) > 0.0001f;
    }

    void RebuildMeshes(Bounds bounds, float cell, Vector2 origin)
    {
        float yZone = bounds.center.y + 0.022f;
        float yLine = bounds.center.y + 0.038f;
        float ox = origin.x;
        float oz = origin.y;
        float minX = bounds.min.x;
        float maxX = bounds.max.x;
        float minZ = bounds.min.z;
        float maxZ = bounds.max.z;

        int iStart = Mathf.FloorToInt((minX - ox) / cell) - 1;
        int iEnd = Mathf.CeilToInt((maxX - ox) / cell) + 1;
        int kStart = Mathf.FloorToInt((minZ - oz) / cell) - 1;
        int kEnd = Mathf.CeilToInt((maxZ - oz) / cell) + 1;

        var validCells = new HashSet<(int i, int k)>();

        for (int i = iStart; i < iEnd; i++)
        {
            for (int k = kStart; k < kEnd; k++)
            {
                float cx = ox + (i + 0.5f) * cell;
                float cz = oz + (k + 0.5f) * cell;
                if (cx < minX || cx > maxX || cz < minZ || cz > maxZ)
                    continue;

                Vector3 test = new Vector3(cx, bounds.center.y, cz);
                if (GrassBuildRules.IsPointOverBuildableGrass(test))
                    validCells.Add((i, k));
            }
        }

        var zoneVerts = new List<Vector3>();
        var zoneTris = new List<int>();
        foreach ((int i, int k) in validCells)
        {
            Vector3 v0 = new Vector3(ox + i * cell, yZone, oz + k * cell);
            Vector3 v1 = new Vector3(ox + (i + 1) * cell, yZone, oz + k * cell);
            Vector3 v2 = new Vector3(ox + (i + 1) * cell, yZone, oz + (k + 1) * cell);
            Vector3 v3 = new Vector3(ox + i * cell, yZone, oz + (k + 1) * cell);
            int o = zoneVerts.Count;
            zoneVerts.Add(v0);
            zoneVerts.Add(v1);
            zoneVerts.Add(v2);
            zoneVerts.Add(v3);
            zoneTris.Add(o);
            zoneTris.Add(o + 1);
            zoneTris.Add(o + 2);
            zoneTris.Add(o);
            zoneTris.Add(o + 2);
            zoneTris.Add(o + 3);
        }

        var lineVerts = new List<Vector3>();
        var lineIndices = new List<int>();

        foreach ((int i, int k) in validCells)
        {
            if (validCells.Contains((i + 1, k)))
            {
                float x = ox + (i + 1) * cell;
                lineVerts.Add(new Vector3(x, yLine, oz + k * cell));
                lineVerts.Add(new Vector3(x, yLine, oz + (k + 1) * cell));
                int n = lineVerts.Count;
                lineIndices.Add(n - 2);
                lineIndices.Add(n - 1);
            }

            if (validCells.Contains((i, k + 1)))
            {
                float z = oz + (k + 1) * cell;
                lineVerts.Add(new Vector3(ox + i * cell, yLine, z));
                lineVerts.Add(new Vector3(ox + (i + 1) * cell, yLine, z));
                int n = lineVerts.Count;
                lineIndices.Add(n - 2);
                lineIndices.Add(n - 1);
            }
        }

        _zoneMesh.Clear();
        if (zoneVerts.Count > 0)
        {
            _zoneMesh.SetVertices(zoneVerts);
            _zoneMesh.SetTriangles(zoneTris, 0);
            _zoneMesh.RecalculateNormals();
            _zoneMesh.RecalculateBounds();
        }

        _lineMesh.Clear();
        if (lineVerts.Count > 0)
        {
            _lineMesh.SetVertices(lineVerts);
            _lineMesh.SetIndices(lineIndices.ToArray(), MeshTopology.Lines, 0);
            _lineMesh.RecalculateBounds();
        }
    }
}
