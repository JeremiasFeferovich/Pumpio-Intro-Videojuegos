#if UNITY_EDITOR
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Builder del feedback de daño: prefab del popup, EnemyHitFlash en enemigos, manager en escena.
public static class FeedbackBuilder
{
    const string PopupPrefabPath = "Assets/Prefabs/DamagePopup.prefab";
    static readonly string[] EnemyPrefabs = {
        "Assets/Prefabs/Gatito.prefab",
        "Assets/Prefabs/Enemy_Iguana.prefab",
    };

    // Fase 1: crea el prefab del popup y agrega EnemyHitFlash a los enemigos.
    public static string BuildAssets()
    {
        StringBuilder log = new StringBuilder();
        log.AppendLine(CreatePopupPrefab());
        foreach (string p in EnemyPrefabs)
            log.AppendLine(AddHitFlash(p));
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        log.Append("DONE BuildAssets");
        return log.ToString();
    }

    static string CreatePopupPrefab()
    {
        GameObject go = new GameObject("DamagePopup", typeof(RectTransform));
        TextMeshPro tmp = go.AddComponent<TextMeshPro>();
        tmp.text = "0";
        tmp.fontSize = 12f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.fontStyle = FontStyles.Bold;
        tmp.outlineWidth = 0.25f;
        tmp.outlineColor = Color.black;
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(3f, 1.2f);
        go.AddComponent<DamagePopup>();
        AssetDatabase.DeleteAsset(PopupPrefabPath);
        PrefabUtility.SaveAsPrefabAsset(go, PopupPrefabPath);
        Object.DestroyImmediate(go);
        bool ok = AssetDatabase.LoadAssetAtPath<GameObject>(PopupPrefabPath) != null;
        return "Popup prefab: " + (ok ? "ok" : "FALLO");
    }

    static string AddHitFlash(string prefabPath)
    {
        GameObject contents = PrefabUtility.LoadPrefabContents(prefabPath);
        if (contents == null)
            return prefabPath + ": no existe";
        bool added = false;
        if (contents.GetComponent<EnemyHitFlash>() == null)
        {
            contents.AddComponent<EnemyHitFlash>();
            added = true;
        }
        PrefabUtility.SaveAsPrefabAsset(contents, prefabPath);
        PrefabUtility.UnloadPrefabContents(contents);
        return System.IO.Path.GetFileNameWithoutExtension(prefabPath) + ": EnemyHitFlash " + (added ? "agregado" : "ya estaba");
    }

    // Fase 2: agrega/configura el DamagePopupManager en la escena abierta.
    public static string AddManagerToScene()
    {
        DamagePopupManager mgr = Object.FindFirstObjectByType<DamagePopupManager>();
        if (mgr == null)
        {
            GameObject go = new GameObject("DamagePopupManager");
            mgr = go.AddComponent<DamagePopupManager>();
        }
        GameObject popupPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PopupPrefabPath);
        DamagePopup popupComp = popupPrefab != null ? popupPrefab.GetComponent<DamagePopup>() : null;
        SerializedObject so = new SerializedObject(mgr);
        so.FindProperty("popupPrefab").objectReferenceValue = popupComp;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(mgr);
        EditorSceneManager.MarkSceneDirty(mgr.gameObject.scene);
        EditorSceneManager.SaveScene(mgr.gameObject.scene);
        return "DamagePopupManager en escena con popupPrefab=" + (popupComp != null ? "ok" : "NULL") + ". DONE";
    }
}
#endif
