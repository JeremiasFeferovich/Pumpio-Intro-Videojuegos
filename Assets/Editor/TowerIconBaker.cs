#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public class TowerIconBaker : EditorWindow
{
    [SerializeField] int textureSize = 256;
    [SerializeField] Vector3 cameraEulerAngles = new Vector3(35f, -28f, 0f);
    [SerializeField] float cameraDistanceMultiplier = 1.45f;
    [SerializeField] float fieldOfView = 32f;
    [SerializeField] Vector3 prefabEulerAngles = new Vector3(0f, 180f, 0f);
    [SerializeField] float keyLightIntensity = 1.3f;
    [SerializeField] float fillLightIntensity = 0.45f;
    [SerializeField] float ambientIntensity = 0.55f;
    [SerializeField] Color backgroundColor = new Color(0f, 0f, 0f, 0f);
    [SerializeField] string outputFolder = "Assets/Texturas/TowerIcons";
    [SerializeField] bool assignToBlueprints = true;
    [SerializeField] int padding = 12;

    GameObject previewInstance;
    Texture2D previewTex;
    int previewBlueprintIndex;

    [MenuItem("Pumpio/Bake Tower Icons (Pro)")]
    public static void Open()
    {
        TowerIconBaker win = GetWindow<TowerIconBaker>("Tower Icon Baker");
        win.minSize = new Vector2(420f, 540f);
    }

    void OnGUI()
    {
        EditorGUILayout.LabelField("Render", EditorStyles.boldLabel);
        textureSize = EditorGUILayout.IntPopup("Resolución", textureSize, new[] { "64", "128", "256", "512", "1024" }, new[] { 64, 128, 256, 512, 1024 });
        fieldOfView = EditorGUILayout.Slider("Field of View", fieldOfView, 10f, 80f);
        cameraDistanceMultiplier = EditorGUILayout.Slider("Distancia cámara", cameraDistanceMultiplier, 0.8f, 4f);
        cameraEulerAngles = EditorGUILayout.Vector3Field("Cámara Euler", cameraEulerAngles);
        EditorGUILayout.LabelField("Rotación prefab", EditorStyles.miniLabel);
        prefabEulerAngles = EditorGUILayout.Vector3Field("  Euler (X/Y/Z)", prefabEulerAngles);
        EditorGUILayout.BeginHorizontal();
        GUILayout.Label("  Rotar Y:", GUILayout.Width(60));
        if (GUILayout.Button("-90°")) prefabEulerAngles.y -= 90f;
        if (GUILayout.Button("-45°")) prefabEulerAngles.y -= 45f;
        if (GUILayout.Button("+45°")) prefabEulerAngles.y += 45f;
        if (GUILayout.Button("+90°")) prefabEulerAngles.y += 90f;
        EditorGUILayout.EndHorizontal();
        padding = EditorGUILayout.IntSlider("Padding (px)", padding, 0, 64);
        backgroundColor = EditorGUILayout.ColorField("Background", backgroundColor);

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Luz", EditorStyles.boldLabel);
        keyLightIntensity = EditorGUILayout.Slider("Key Light", keyLightIntensity, 0f, 3f);
        fillLightIntensity = EditorGUILayout.Slider("Fill Light", fillLightIntensity, 0f, 3f);
        ambientIntensity = EditorGUILayout.Slider("Ambient", ambientIntensity, 0f, 2f);

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Output", EditorStyles.boldLabel);
        outputFolder = EditorGUILayout.TextField("Folder", outputFolder);
        assignToBlueprints = EditorGUILayout.Toggle("Asignar a TowerBlueprint.icon", assignToBlueprints);

        EditorGUILayout.Space();
        BuildManager bm = Object.FindFirstObjectByType<BuildManager>();
        bool hasBlueprints = bm != null && bm.availableTowers != null && bm.availableTowers.Count > 0;

        using (new EditorGUI.DisabledScope(!hasBlueprints))
        {
            if (hasBlueprints)
            {
                List<string> names = new List<string>();
                for (int i = 0; i < bm.availableTowers.Count; i++)
                {
                    TowerBlueprint b = bm.availableTowers[i];
                    names.Add(b != null ? (i + 1) + " - " + b.id : (i + 1) + " - (null)");
                }
                previewBlueprintIndex = EditorGUILayout.Popup("Preview", previewBlueprintIndex, names.ToArray());
            }
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Refrescar preview", GUILayout.Height(28)))
                RebuildPreview(bm);
            if (GUILayout.Button("Bake todos", GUILayout.Height(28)))
                BakeAll(bm);
            EditorGUILayout.EndHorizontal();
        }
        if (!hasBlueprints)
            EditorGUILayout.HelpBox("No hay BuildManager con torres en la escena activa.", MessageType.Warning);

        EditorGUILayout.Space();
        if (previewTex != null)
        {
            Rect r = GUILayoutUtility.GetRect(textureSize, textureSize, GUILayout.ExpandWidth(false));
            EditorGUI.DrawTextureTransparent(r, previewTex, ScaleMode.ScaleToFit);
        }
    }

    void OnDisable()
    {
        if (previewTex != null) DestroyImmediate(previewTex);
        previewTex = null;
    }

    void RebuildPreview(BuildManager bm)
    {
        if (bm == null || bm.availableTowers == null || bm.availableTowers.Count == 0) return;
        previewBlueprintIndex = Mathf.Clamp(previewBlueprintIndex, 0, bm.availableTowers.Count - 1);
        TowerBlueprint blueprint = bm.availableTowers[previewBlueprintIndex];
        if (blueprint == null || blueprint.towerPrefab == null) return;
        if (previewTex != null) DestroyImmediate(previewTex);
        previewTex = RenderPrefabToTexture(blueprint.towerPrefab);
        Repaint();
    }

    void BakeAll(BuildManager bm)
    {
        if (bm == null) return;
        if (!Directory.Exists(outputFolder))
            Directory.CreateDirectory(outputFolder);

        int total = bm.availableTowers.Count;
        for (int i = 0; i < total; i++)
        {
            TowerBlueprint blueprint = bm.availableTowers[i];
            if (blueprint == null || blueprint.towerPrefab == null) continue;
            EditorUtility.DisplayProgressBar("Tower Icon Baker", "Rendering " + blueprint.id, (float)i / total);
            Texture2D tex = RenderPrefabToTexture(blueprint.towerPrefab);
            if (tex == null) continue;
            byte[] png = tex.EncodeToPNG();
            string safeId = string.IsNullOrEmpty(blueprint.id) ? "tower_" + i : blueprint.id;
            string path = outputFolder + "/" + safeId + "_icon.png";
            File.WriteAllBytes(path, png);
            DestroyImmediate(tex);
            Debug.Log("Baker: guardado " + path);
        }
        EditorUtility.ClearProgressBar();
        AssetDatabase.Refresh();

        for (int i = 0; i < bm.availableTowers.Count; i++)
        {
            TowerBlueprint blueprint = bm.availableTowers[i];
            if (blueprint == null) continue;
            string safeId = string.IsNullOrEmpty(blueprint.id) ? "tower_" + i : blueprint.id;
            string path = outputFolder + "/" + safeId + "_icon.png";
            TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti != null)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.alphaIsTransparency = true;
                ti.mipmapEnabled = false;
                ti.spriteImportMode = SpriteImportMode.Single;
                TextureImporterSettings settings = new TextureImporterSettings();
                ti.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                settings.spritePixelsPerUnit = 100f;
                ti.SetTextureSettings(settings);
                ti.SaveAndReimport();
            }
            if (assignToBlueprints)
            {
                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite != null)
                    blueprint.icon = sprite;
            }
        }
        if (assignToBlueprints)
            EditorUtility.SetDirty(bm);
        AssetDatabase.SaveAssets();

        EditorUtility.DisplayDialog("Tower Icon Baker", "Listo. " + total + " íconos en " + outputFolder, "OK");
    }

    Texture2D RenderPrefabToTexture(GameObject prefab)
    {
        Scene previewScene = EditorSceneManager.NewPreviewScene();
        previewScene.name = "TowerIconBakerScene";

        GameObject instance = null;
        GameObject camGo = null;
        GameObject keyGo = null;
        GameObject fillGo = null;
        RenderTexture rt = null;
        Texture2D tex = null;

        try
        {
            instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            SceneManager.MoveGameObjectToScene(instance, previewScene);
            instance.transform.position = Vector3.zero;
            instance.transform.rotation = Quaternion.Euler(prefabEulerAngles);
            DisableGameplayBehaviours(instance);

            Bounds bounds = ComputeBounds(instance);
            Vector3 center = bounds.center;
            float maxExtent = Mathf.Max(bounds.extents.x, bounds.extents.y, bounds.extents.z);
            if (maxExtent < 0.05f) maxExtent = 0.5f;

            float fovRad = fieldOfView * Mathf.Deg2Rad;
            float distance = (maxExtent / Mathf.Tan(fovRad * 0.5f)) * cameraDistanceMultiplier;

            camGo = new GameObject("BakeCam");
            SceneManager.MoveGameObjectToScene(camGo, previewScene);
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = backgroundColor;
            cam.fieldOfView = fieldOfView;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = distance + maxExtent * 10f + 100f;
            cam.allowHDR = false;
            cam.allowMSAA = true;
            cam.cameraType = CameraType.Preview;
            cam.scene = previewScene;

            Quaternion camRot = Quaternion.Euler(cameraEulerAngles);
            Vector3 camDir = camRot * Vector3.forward;
            camGo.transform.position = center - camDir * distance;
            camGo.transform.rotation = camRot;

            keyGo = new GameObject("KeyLight");
            SceneManager.MoveGameObjectToScene(keyGo, previewScene);
            Light keyLight = keyGo.AddComponent<Light>();
            keyLight.type = LightType.Directional;
            keyLight.color = Color.white;
            keyLight.intensity = keyLightIntensity;
            keyGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            fillGo = new GameObject("FillLight");
            SceneManager.MoveGameObjectToScene(fillGo, previewScene);
            Light fillLight = fillGo.AddComponent<Light>();
            fillLight.type = LightType.Directional;
            fillLight.color = new Color(0.85f, 0.92f, 1f);
            fillLight.intensity = fillLightIntensity;
            fillGo.transform.rotation = Quaternion.Euler(-20f, 160f, 0f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(ambientIntensity, ambientIntensity, ambientIntensity, 1f);

            int sizeWithPad = textureSize + padding * 2;
            rt = new RenderTexture(sizeWithPad, sizeWithPad, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 8;
            rt.Create();
            cam.targetTexture = rt;

            RenderTexture prevActive = RenderTexture.active;
            cam.Render();
            RenderTexture.active = rt;

            tex = new Texture2D(textureSize, textureSize, TextureFormat.ARGB32, false);
            tex.ReadPixels(new Rect(padding, padding, textureSize, textureSize), 0, 0);
            tex.Apply();

            RenderTexture.active = prevActive;
            cam.targetTexture = null;
        }
        finally
        {
            if (rt != null)
            {
                rt.Release();
                DestroyImmediate(rt);
            }
            if (instance != null) DestroyImmediate(instance);
            if (camGo != null) DestroyImmediate(camGo);
            if (keyGo != null) DestroyImmediate(keyGo);
            if (fillGo != null) DestroyImmediate(fillGo);
            EditorSceneManager.ClosePreviewScene(previewScene);
        }
        return tex;
    }

    static Bounds ComputeBounds(GameObject obj)
    {
        Renderer[] renderers = obj.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
            return new Bounds(obj.transform.position, Vector3.one);
        Bounds b = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            b.Encapsulate(renderers[i].bounds);
        return b;
    }

    static void DisableGameplayBehaviours(GameObject root)
    {
        foreach (Collider c in root.GetComponentsInChildren<Collider>(true)) c.enabled = false;
        foreach (Rigidbody rb in root.GetComponentsInChildren<Rigidbody>(true))
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }
        foreach (TowerShoot ts in root.GetComponentsInChildren<TowerShoot>(true)) ts.enabled = false;
        foreach (TowerTargeting tt in root.GetComponentsInChildren<TowerTargeting>(true)) tt.enabled = false;
        foreach (TowerUpgrade tu in root.GetComponentsInChildren<TowerUpgrade>(true)) tu.enabled = false;
        foreach (AudioSource a in root.GetComponentsInChildren<AudioSource>(true)) a.enabled = false;
    }
}
#endif
