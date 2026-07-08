using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(ObstacleBuildMask))]
public class ObstacleBuildMaskEditor : Editor
{
    bool painting;

    public override void OnInspectorGUI()
    {
        ObstacleBuildMask mask = (ObstacleBuildMask)target;

        EditorGUILayout.LabelField("Grilla", EditorStyles.boldLabel);
        EditorGUILayout.LabelField("Tamaño celda", mask.cellSize.ToString("F2"));
        EditorGUILayout.LabelField("Cols x Rows", mask.cols + " x " + mask.rows);
        EditorGUILayout.LabelField("Origen", mask.origin.ToString("F1"));
        int count = 0;
        if (mask.blocked != null)
            for (int i = 0; i < mask.blocked.Length; i++) if (mask.blocked[i]) count++;
        EditorGUILayout.LabelField("Celdas bloqueadas", count.ToString());

        EditorGUILayout.Space();
        if (GUILayout.Button("Inicializar grilla desde el Plane"))
            InitGrid(mask);

        EditorGUILayout.Space();
        painting = GUILayout.Toggle(painting, painting ? "PINTANDO (click para terminar)" : "Activar modo pintar", "Button", GUILayout.Height(30));
        EditorGUILayout.HelpBox(
            "Modo pintar: en la Scene view (mirá de arriba), click izquierdo (o arrastrar) BLOQUEA celdas, click derecho DESBLOQUEA. Pintá sobre las piedras/cactus. Guardá la escena al terminar.",
            MessageType.Info);

        if (GUILayout.Button("Limpiar todo"))
        {
            Undo.RecordObject(mask, "Clear obstacle mask");
            if (mask.blocked != null)
                for (int i = 0; i < mask.blocked.Length; i++) mask.blocked[i] = false;
            MarkDirty(mask);
        }

        if (GUI.changed)
            SceneView.RepaintAll();
    }

    void InitGrid(ObstacleBuildMask mask)
    {
        float cs = mask.cellSize > 0f ? mask.cellSize : 0.85f;
        Vector2 gOff = Vector2.zero;
        BuildManager bm = FindFirstObjectByType<BuildManager>();
        if (bm != null) { cs = bm.GridCellSize; gOff = bm.GridOriginOffset; }
        GameObject plane = GameObject.Find("Plane");
        if (plane == null) { Debug.LogWarning("ObstacleBuildMask: no se encontró 'Plane'."); return; }
        Renderer rend = plane.GetComponent<Renderer>();
        Bounds b = rend.bounds;
        int iStart = Mathf.FloorToInt((b.min.x - gOff.x) / cs);
        int iEnd = Mathf.CeilToInt((b.max.x - gOff.x) / cs);
        int kStart = Mathf.FloorToInt((b.min.z - gOff.y) / cs);
        int kEnd = Mathf.CeilToInt((b.max.z - gOff.y) / cs);
        Undo.RecordObject(mask, "Init obstacle grid");
        mask.cellSize = cs;
        mask.cols = iEnd - iStart;
        mask.rows = kEnd - kStart;
        mask.origin = new Vector2(gOff.x + iStart * cs, gOff.y + kStart * cs);
        mask.groundY = b.center.y;
        mask.blocked = new bool[mask.cols * mask.rows];
        MarkDirty(mask);
    }

    void OnSceneGUI()
    {
        ObstacleBuildMask mask = (ObstacleBuildMask)target;
        if (mask.cols <= 0 || mask.rows <= 0 || mask.blocked == null || mask.blocked.Length != mask.cols * mask.rows)
            return;

        float y = mask.groundY + 0.05f;
        for (int k = 0; k < mask.rows; k++)
            for (int i = 0; i < mask.cols; i++)
            {
                bool b = mask.blocked[k * mask.cols + i];
                if (!painting && !b) continue;
                Vector3 c0 = new Vector3(mask.origin.x + i * mask.cellSize, y, mask.origin.y + k * mask.cellSize);
                Vector3 c1 = c0 + new Vector3(mask.cellSize, 0, 0);
                Vector3 c2 = c0 + new Vector3(mask.cellSize, 0, mask.cellSize);
                Vector3 c3 = c0 + new Vector3(0, 0, mask.cellSize);
                Color fill = b ? new Color(1f, 0.1f, 0.1f, 0.35f) : new Color(0.3f, 0.7f, 1f, 0.07f);
                Color line = b ? new Color(1f, 0.2f, 0.2f, 0.9f) : new Color(0.5f, 0.8f, 1f, 0.25f);
                Handles.DrawSolidRectangleWithOutline(new Vector3[] { c0, c1, c2, c3 }, fill, line);
            }

        if (!painting)
            return;

        int controlID = GUIUtility.GetControlID(FocusType.Passive);
        HandleUtility.AddDefaultControl(controlID);

        Event e = Event.current;
        if ((e.type == EventType.MouseDown || e.type == EventType.MouseDrag) && (e.button == 0 || e.button == 1))
        {
            Ray ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);
            Plane ground = new Plane(Vector3.up, new Vector3(0f, mask.groundY, 0f));
            if (ground.Raycast(ray, out float enter))
            {
                Vector3 hit = ray.GetPoint(enter);
                if (mask.TryWorldToCell(hit, out int cx, out int cz))
                {
                    bool val = e.button == 0;
                    int idx = cz * mask.cols + cx;
                    if (mask.blocked[idx] != val)
                    {
                        Undo.RecordObject(mask, "Paint obstacle cell");
                        mask.blocked[idx] = val;
                        MarkDirty(mask);
                    }
                    e.Use();
                }
            }
        }
        SceneView.RepaintAll();
    }

    static void MarkDirty(ObstacleBuildMask mask)
    {
        EditorUtility.SetDirty(mask);
        if (!Application.isPlaying)
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(mask.gameObject.scene);
    }
}
