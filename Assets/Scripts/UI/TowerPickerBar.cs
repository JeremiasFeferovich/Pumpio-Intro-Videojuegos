using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TowerPickerBar : MonoBehaviour
{
    [Tooltip("Contenedor donde se van a crear los íconos de torre. Si está vacío, se usa el propio transform.")]
    [SerializeField] RectTransform iconsContainer;

    BuildManager buildManager;
    readonly Dictionary<string, DraggableTowerIcon> iconsById = new Dictionary<string, DraggableTowerIcon>();

    IEnumerator Start()
    {
        if (iconsContainer == null)
            iconsContainer = transform as RectTransform;
        while (BuildManager.instance == null)
            yield return null;
        buildManager = BuildManager.instance;
        PopulateIcons();
        buildManager.OnAffordabilityChanged += HandleAffordabilityChanged;
    }

    void OnDestroy()
    {
        if (buildManager != null)
            buildManager.OnAffordabilityChanged -= HandleAffordabilityChanged;
    }

    void PopulateIcons()
    {
        if (buildManager == null || iconsContainer == null) return;
        for (int i = iconsContainer.childCount - 1; i >= 0; i--)
            Destroy(iconsContainer.GetChild(i).gameObject);
        List<TowerBlueprint> blueprints = buildManager.availableTowers;
        for (int i = 0; i < blueprints.Count; i++)
        {
            TowerBlueprint blueprint = blueprints[i];
            if (blueprint == null) continue;
            GameObject iconGo = new GameObject($"Icon_{blueprint.id}", typeof(RectTransform));
            iconGo.transform.SetParent(iconsContainer, false);
            DraggableTowerIcon icon = iconGo.AddComponent<DraggableTowerIcon>();
            icon.Init(blueprint);
            iconsById[blueprint.id] = icon;
        }
    }

    void HandleAffordabilityChanged(TowerBlueprint blueprint, bool affordable)
    {
        if (blueprint == null) return;
        DraggableTowerIcon icon;
        if (iconsById.TryGetValue(blueprint.id, out icon))
            icon.Refresh(affordable);
    }
}
