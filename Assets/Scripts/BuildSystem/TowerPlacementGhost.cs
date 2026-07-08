using System.Collections.Generic;
using UnityEngine;

public class TowerPlacementGhost : MonoBehaviour
{
    public TowerBlueprint Blueprint { get; private set; }

    [Header("Tinte del ghost")]
    [SerializeField] Color validTint = new Color(0.82f, 1f, 0.86f, 0.85f);
    [SerializeField] Color invalidTint = new Color(1f, 0.80f, 0.80f, 0.85f);

    [Header("Tinte del disco de rango")]
    [SerializeField] Color validRangeTint = new Color(0.55f, 0.95f, 0.65f, 0.22f);
    [SerializeField] Color invalidRangeTint = new Color(1f, 0.55f, 0.55f, 0.22f);

    GameObject visualRoot;
    TowerRangeIndicator rangeIndicator;
    readonly List<Material> ghostMaterials = new List<Material>();

    public void Setup(TowerBlueprint blueprint, Material sharedGhostMaterial)
    {
        LevelContrastTheme theme = LevelContrastTheme.Resolve();
        if (theme != null && theme.overrideGhost)
        {
            validTint = theme.ghostValidTint;
            invalidTint = theme.ghostInvalidTint;
            validRangeTint = theme.rangeValidTint;
            invalidRangeTint = theme.rangeInvalidTint;
        }
        Blueprint = blueprint;
        BuildGhostVisual(sharedGhostMaterial);
        BuildRangeIndicator();
        ApplyTint(true);
        SubscribeToBuildManager();
    }

    void OnDestroy()
    {
        UnsubscribeFromBuildManager();
        foreach (Material m in ghostMaterials)
        {
            if (m != null) Destroy(m);
        }
    }

    void SubscribeToBuildManager()
    {
        BuildManager bm = BuildManager.instance;
        if (bm == null) return;
        bm.OnGhostMoved += HandleGhostMoved;
        bm.OnPinned += HandlePinned;
        bm.OnDragStarted += HandleDragStarted;
    }

    void UnsubscribeFromBuildManager()
    {
        BuildManager bm = BuildManager.instance;
        if (bm == null) return;
        bm.OnGhostMoved -= HandleGhostMoved;
        bm.OnPinned -= HandlePinned;
        bm.OnDragStarted -= HandleDragStarted;
    }

    void HandleGhostMoved(Vector3 position, bool valid)
    {
        transform.position = position;
        ApplyTint(valid);
    }

    void HandlePinned(Vector3 position, bool valid)
    {
        transform.position = position;
        ApplyTint(valid);
    }

    void HandleDragStarted(TowerBlueprint blueprint)
    {
        ApplyTint(true);
    }

    void BuildGhostVisual(Material sharedGhostMaterial)
    {
        if (Blueprint == null || Blueprint.towerPrefab == null)
            return;
        visualRoot = Instantiate(Blueprint.towerPrefab, transform);
        visualRoot.name = "GhostVisual";
        visualRoot.transform.localPosition = Vector3.zero;
        visualRoot.transform.localRotation = Quaternion.identity;
        StripGameplayComponents(visualRoot);
        ApplyGhostMaterials(visualRoot, sharedGhostMaterial);
    }

    void BuildRangeIndicator()
    {
        GameObject rangeGo = new GameObject("RangeIndicator");
        rangeGo.transform.SetParent(transform, false);
        rangeIndicator = rangeGo.AddComponent<TowerRangeIndicator>();
        float range = ResolveRangeRadius();
        rangeIndicator.SetRadius(range);
    }

    float ResolveRangeRadius()
    {
        if (Blueprint == null)
            return 0f;
        if (Blueprint.displayRangeOverride > 0f)
            return Blueprint.displayRangeOverride;
        if (Blueprint.towerPrefab == null)
            return 0f;
        SphereCollider sc = Blueprint.towerPrefab.GetComponentInChildren<SphereCollider>(true);
        return sc != null ? sc.radius : 3f;
    }

    void StripGameplayComponents(GameObject root)
    {
        foreach (TowerShoot ts in root.GetComponentsInChildren<TowerShoot>(true)) ts.enabled = false;
        foreach (TowerTargeting tt in root.GetComponentsInChildren<TowerTargeting>(true)) tt.enabled = false;
        foreach (TowerUpgrade tu in root.GetComponentsInChildren<TowerUpgrade>(true)) tu.enabled = false;
        foreach (Collider c in root.GetComponentsInChildren<Collider>(true)) c.enabled = false;
        foreach (AudioSource a in root.GetComponentsInChildren<AudioSource>(true)) a.enabled = false;
        foreach (Rigidbody rb in root.GetComponentsInChildren<Rigidbody>(true))
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }
    }

    void ApplyGhostMaterials(GameObject root, Material sharedGhostMaterial)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r == null) continue;
            Material[] mats = r.sharedMaterials;
            Material[] newMats = new Material[mats.Length];
            for (int j = 0; j < mats.Length; j++)
            {
                Material baseMat = sharedGhostMaterial != null
                    ? new Material(sharedGhostMaterial)
                    : CreateFallbackGhostMaterial(mats[j]);
                newMats[j] = baseMat;
                ghostMaterials.Add(baseMat);
            }
            r.materials = newMats;
        }
    }

    Material CreateFallbackGhostMaterial(Material source)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) shader = Shader.Find("Unlit/Color");
        Material mat = new Material(shader);
        if (mat.HasProperty("_Surface"))
            mat.SetFloat("_Surface", 1f);
        if (mat.HasProperty("_SrcBlend"))
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        if (mat.HasProperty("_DstBlend"))
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        if (mat.HasProperty("_ZWrite"))
            mat.SetInt("_ZWrite", 0);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        Color baseColor = Color.white;
        if (source != null && source.HasProperty("_BaseColor"))
            baseColor = source.GetColor("_BaseColor");
        else if (source != null && source.HasProperty("_Color"))
            baseColor = source.color;
        baseColor.a = 0.55f;
        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", baseColor);
        else
            mat.color = baseColor;
        mat.renderQueue = 3000;
        return mat;
    }

    void ApplyTint(bool valid)
    {
        Color ghostColor = valid ? validTint : invalidTint;
        for (int i = 0; i < ghostMaterials.Count; i++)
        {
            Material m = ghostMaterials[i];
            if (m == null) continue;
            if (m.HasProperty("_BaseColor"))
                m.SetColor("_BaseColor", ghostColor);
            else
                m.color = ghostColor;
        }
        if (rangeIndicator != null)
            rangeIndicator.SetTint(valid ? validRangeTint : invalidRangeTint);
    }
}
