#if UNITY_EDITOR
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

// Builder programatico de las torres nuevas (Bombardero + Shooter).
// Idempotente: sobreescribe assets/prefabs si ya existen.
public static class TowerBuilder
{
    const string BombarderoModelGuid = "80b961b3f8240475f9b55ef45fb4acbe";
    const string ShooterModelGuid    = "95d79e9c177f74aff9e81eeaea6f9f8f";
    const string StoneBulletGuid     = "bb87739e46f8b41308476f5e7ef24a0f";
    const string BulletGuid          = "8850b0836fa7648e7bced07854e34a6d";

    const string BombarderoStatsPath = "Assets/ScriptableObjects/Bombardero_Stats.asset";
    const string ShooterStatsPath    = "Assets/ScriptableObjects/Shooter_Stats.asset";
    const string BombarderoPrefabPath = "Assets/Prefabs/Bombardero.prefab";
    const string ShooterPrefabPath    = "Assets/Prefabs/Shooter.prefab";
    const string CannonClipPath       = "Assets/Animations/Clips/CannonRecoil.anim";
    const string CannonControllerPath = "Assets/Animations/BombarderoAC.controller";

    public static string BuildAssetsAndPrefabs()
    {
        StringBuilder log = new StringBuilder();

        TowerStats bombStats = CreateStats(BombarderoStatsPath, "Bombardero_Stats", StoneBulletGuid,
            damage: 3, fireRate: 0.6f, projSpeed: 8f, aoe: true, aoeRadius: 2.0f);
        TowerStats shooterStats = CreateStats(ShooterStatsPath, "Shooter_Stats", BulletGuid,
            damage: 6, fireRate: 0.5f, projSpeed: 18f, aoe: false, aoeRadius: 0f);
        log.AppendLine("Stats: " + (bombStats != null && shooterStats != null ? "ok" : "FALLO"));

        AnimatorController cannonController = CreateCannonController();
        log.AppendLine("Cannon controller: " + (cannonController != null ? "ok" : "FALLO"));

        bool b1 = BuildTowerPrefab("Bombardero", BombarderoModelGuid, BombarderoStatsPath, BombarderoPrefabPath,
            rangeRadius: 6f, tracks: BombarderoTracks(), cannonController: cannonController);
        bool b2 = BuildTowerPrefab("Shooter", ShooterModelGuid, ShooterStatsPath, ShooterPrefabPath,
            rangeRadius: 8f, tracks: ShooterTracks(), cannonController: null);
        log.AppendLine("Prefabs: bombardero=" + b1 + " shooter=" + b2);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        log.Append("DONE BuildAssetsAndPrefabs");
        return log.ToString();
    }

    static TowerStats CreateStats(string path, string name, string bulletGuid,
        int damage, float fireRate, float projSpeed, bool aoe, float aoeRadius)
    {
        GameObject bullet = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(bulletGuid));
        TowerStats so = ScriptableObject.CreateInstance<TowerStats>();
        so.name = name;
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(so, path);
        SerializedObject sob = new SerializedObject(so);
        SerializedProperty st = sob.FindProperty("_struct");
        st.FindPropertyRelative("BulletPrefab").objectReferenceValue = bullet;
        st.FindPropertyRelative("Damage").intValue = damage;
        st.FindPropertyRelative("FireRate").floatValue = fireRate;
        st.FindPropertyRelative("ProjectileSpeed").floatValue = projSpeed;
        st.FindPropertyRelative("DoubleShotEnabled").boolValue = false;
        st.FindPropertyRelative("DoubleShotSeparation").floatValue = 0.3f;
        st.FindPropertyRelative("DoubleShotSymmetric").boolValue = true;
        st.FindPropertyRelative("AoeOnHitEnabled").boolValue = aoe;
        st.FindPropertyRelative("AoeRadius").floatValue = aoeRadius;
        sob.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(so);
        return so;
    }

    static AnimatorController CreateCannonController()
    {
        // Clip de retroceso: el hijo "Visual" patea hacia atras (localPosition.z) y vuelve.
        AnimationClip clip = new AnimationClip { name = "CannonRecoil" };
        AnimationCurve curve = new AnimationCurve(
            new Keyframe(0f, 0f),
            new Keyframe(0.06f, -0.35f),
            new Keyframe(0.30f, 0f));
        clip.SetCurve("Visual", typeof(Transform), "localPosition.z", curve);
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = false;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        AssetDatabase.DeleteAsset(CannonClipPath);
        AssetDatabase.CreateAsset(clip, CannonClipPath);

        AssetDatabase.DeleteAsset(CannonControllerPath);
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(CannonControllerPath);
        controller.AddParameter("Shoot", AnimatorControllerParameterType.Trigger);
        AnimatorStateMachine sm = controller.layers[0].stateMachine;

        AnimatorState idle = sm.defaultState;
        if (idle == null)
            idle = sm.AddState("Idle");
        idle.name = "Idle";
        idle.motion = null;

        AnimatorState shoot = sm.AddState("Shoot");
        shoot.motion = clip;

        AnimatorStateTransition toShoot = idle.AddTransition(shoot);
        toShoot.hasExitTime = false;
        toShoot.duration = 0f;
        toShoot.AddCondition(AnimatorConditionMode.If, 0f, "Shoot");

        AnimatorStateTransition toIdle = shoot.AddTransition(idle);
        toIdle.hasExitTime = true;
        toIdle.exitTime = 1f;
        toIdle.duration = 0f;

        EditorUtility.SetDirty(controller);
        return controller;
    }

    static bool BuildTowerPrefab(string towerName, string modelGuid, string statsPath, string prefabPath,
        float rangeRadius, List<TowerStatUpgradeTrack> tracks, AnimatorController cannonController)
    {
        string modelPath = AssetDatabase.GUIDToAssetPath(modelGuid);
        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
        TowerStats stats = AssetDatabase.LoadAssetAtPath<TowerStats>(statsPath);
        if (model == null || stats == null)
            return false;

        GameObject root = new GameObject(towerName);

        GameObject visual = (GameObject)PrefabUtility.InstantiatePrefab(model);
        visual.name = "Visual";
        visual.transform.SetParent(root.transform, false);
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localRotation = Quaternion.identity;

        GameObject firePoint = new GameObject("FirePoint");
        firePoint.transform.SetParent(root.transform, false);
        firePoint.transform.localPosition = new Vector3(0f, 0.8f, 0.6f);

        SphereCollider range = root.AddComponent<SphereCollider>();
        range.isTrigger = true;
        range.radius = rangeRadius;
        range.center = new Vector3(0f, 0.5f, 0f);

        TowerInfo info = root.AddComponent<TowerInfo>();
        info.towerId = towerName;

        TowerTargeting targeting = root.AddComponent<TowerTargeting>();
        targeting.rangeCollider = range;

        TowerShoot shoot = root.AddComponent<TowerShoot>();
        shoot.firePoint = firePoint.transform;
        SerializedObject sShoot = new SerializedObject(shoot);
        sShoot.FindProperty("_stats").objectReferenceValue = stats;
        sShoot.ApplyModifiedPropertiesWithoutUndo();

        TowerUpgrade upgrade = root.AddComponent<TowerUpgrade>();
        upgrade.tracks = tracks;
        upgrade.enableSpecialDoubleShot = false;

        root.AddComponent<TowerAnimator>();

        if (cannonController != null)
        {
            Animator animator = root.AddComponent<Animator>();
            animator.runtimeAnimatorController = cannonController;
        }

        AssetDatabase.DeleteAsset(prefabPath);
        PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        Object.DestroyImmediate(root);
        return true;
    }

    static List<TowerStatUpgradeTrack> BombarderoTracks()
    {
        return new List<TowerStatUpgradeTrack>
        {
            new TowerStatUpgradeTrack { displayName = "Daño", keyNumber = 1, maxLevel = 5, baseCost = 60, costIncreasePerLevel = 40, damageDeltaPerLevel = 1 },
            new TowerStatUpgradeTrack { displayName = "Radio AoE", keyNumber = 2, maxLevel = 3, baseCost = 80, costIncreasePerLevel = 60, aoeRadiusDeltaPerLevel = 0.3f },
            new TowerStatUpgradeTrack { displayName = "Cadencia", keyNumber = 3, maxLevel = 3, baseCost = 70, costIncreasePerLevel = 50, fireRateDeltaPerLevel = 0.15f },
        };
    }

    static List<TowerStatUpgradeTrack> ShooterTracks()
    {
        return new List<TowerStatUpgradeTrack>
        {
            new TowerStatUpgradeTrack { displayName = "Daño", keyNumber = 1, maxLevel = 5, baseCost = 70, costIncreasePerLevel = 45, damageDeltaPerLevel = 2 },
            new TowerStatUpgradeTrack { displayName = "Cadencia", keyNumber = 2, maxLevel = 3, baseCost = 80, costIncreasePerLevel = 55, fireRateDeltaPerLevel = 0.2f },
            new TowerStatUpgradeTrack { displayName = "Rango", keyNumber = 3, maxLevel = 2, baseCost = 90, costIncreasePerLevel = 70, rangeRadiusDeltaPerLevel = 0.5f },
        };
    }

    // Fase 2: registrar blueprints en la escena abierta + bakear iconos.
    public static string RegisterAndBakeIcons()
    {
        StringBuilder log = new StringBuilder();
        BuildManager bm = Object.FindFirstObjectByType<BuildManager>();
        if (bm == null)
            return "No hay BuildManager en la escena abierta (abrir Level1).";

        GameObject bombPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BombarderoPrefabPath);
        GameObject shooterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ShooterPrefabPath);

        UpsertBlueprint(bm, "Bombardero", bombPrefab, 250, TowerTargetingMode.FirstInRange);
        UpsertBlueprint(bm, "Shooter", shooterPrefab, 275, TowerTargetingMode.FirstInRange);

        EditorUtility.SetDirty(bm);
        EditorSceneManager.MarkSceneDirty(bm.gameObject.scene);
        EditorSceneManager.SaveScene(bm.gameObject.scene);
        log.AppendLine("Blueprints registrados: " + bm.availableTowers.Count + " torres");

        // Bakea SOLO las dos torres nuevas (no toca los iconos hechos a mano de Pollito/Lanzapiedras).
        try
        {
            TowerIconBaker baker = ScriptableObject.CreateInstance<TowerIconBaker>();
            System.Reflection.MethodInfo render = typeof(TowerIconBaker).GetMethod("RenderPrefabToTexture",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            log.AppendLine(BakeIconFor(bm, baker, render, "Bombardero", bombPrefab));
            log.AppendLine(BakeIconFor(bm, baker, render, "Shooter", shooterPrefab));
            Object.DestroyImmediate(baker);
        }
        catch (System.Exception e)
        {
            log.AppendLine("Bake fallo: " + e.Message);
        }
        EditorUtility.SetDirty(bm);
        EditorSceneManager.MarkSceneDirty(bm.gameObject.scene);
        EditorSceneManager.SaveScene(bm.gameObject.scene);
        log.Append("DONE RegisterAndBakeIcons");
        return log.ToString();
    }

    static string BakeIconFor(BuildManager bm, TowerIconBaker baker, System.Reflection.MethodInfo render,
        string id, GameObject prefab)
    {
        if (prefab == null) return id + ": prefab null";
        string dir = "Assets/Texturas/TowerIcons";
        if (!System.IO.Directory.Exists(dir))
            System.IO.Directory.CreateDirectory(dir);
        Texture2D tex = (Texture2D)render.Invoke(baker, new object[] { prefab });
        if (tex == null) return id + ": render null";
        string path = dir + "/" + id + "_icon.png";
        System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
        TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti != null)
        {
            ti.textureType = TextureImporterType.Sprite;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = false;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.SaveAndReimport();
        }
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        TowerBlueprint bp = bm.availableTowers.Find(b => b != null && b.id == id);
        if (bp != null && sprite != null)
            bp.icon = sprite;
        return id + ": icono " + (sprite != null ? "ok" : "FALLO");
    }

    // Mide la altura (bounds.y) de los modelos de las 4 torres para comparar tamaños.
    public static string MeasureTowers()
    {
        string[] paths = {
            "Assets/Prefabs/Pollito.prefab",
            "Assets/Prefabs/lanzapiedras2 1.prefab",
            BombarderoPrefabPath,
            ShooterPrefabPath,
        };
        StringBuilder sb = new StringBuilder();
        foreach (string p in paths)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(p);
            if (prefab == null) { sb.AppendLine(p + ": null"); continue; }
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            Renderer[] rends = inst.GetComponentsInChildren<Renderer>(true);
            if (rends.Length == 0) { sb.AppendLine(p + ": sin renderers"); Object.DestroyImmediate(inst); continue; }
            Bounds b = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
            sb.AppendLine(System.IO.Path.GetFileNameWithoutExtension(p) + ": alto=" + b.size.y.ToString("0.00") + " ancho=" + b.size.x.ToString("0.00"));
            Object.DestroyImmediate(inst);
        }
        return sb.ToString();
    }

    // Ajusta orientacion + escala del Visual de ambas torres y re-bakea iconos (sin play mode).
    public static string ReorientAndBake(float eulerX, float eulerY, float scale, float firePointY)
    {
        if (Application.isPlaying)
            return "No correr en Play Mode (parar primero).";
        SetVisualTransform(BombarderoPrefabPath, eulerX, eulerY, scale, firePointY);
        SetVisualTransform(ShooterPrefabPath, eulerX, eulerY, scale, firePointY);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return "Visual euler=(" + eulerX + "," + eulerY + ") scale=" + scale + ". " + RegisterAndBakeIcons();
    }

    static void SetVisualTransform(string prefabPath, float eulerX, float eulerY, float scale, float firePointY)
    {
        GameObject contents = PrefabUtility.LoadPrefabContents(prefabPath);
        Transform visual = contents.transform.Find("Visual");
        if (visual != null)
        {
            visual.localEulerAngles = new Vector3(eulerX, eulerY, 0f);
            visual.localScale = Vector3.one * scale;
        }
        Transform firePoint = contents.transform.Find("FirePoint");
        if (firePoint != null)
            firePoint.localPosition = new Vector3(0f, firePointY, 0.6f);
        PrefabUtility.SaveAsPrefabAsset(contents, prefabPath);
        PrefabUtility.UnloadPrefabContents(contents);
    }

    static void UpsertBlueprint(BuildManager bm, string id, GameObject prefab, int cost, TowerTargetingMode mode)
    {
        if (bm.availableTowers == null)
            bm.availableTowers = new List<TowerBlueprint>();
        TowerBlueprint existing = bm.availableTowers.Find(b => b != null && b.id == id);
        if (existing == null)
        {
            existing = new TowerBlueprint();
            bm.availableTowers.Add(existing);
        }
        existing.id = id;
        existing.towerPrefab = prefab;
        existing.cost = cost;
        existing.defaultTargetingMode = mode;
    }
}
#endif
