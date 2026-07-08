using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform))]
public class DraggableTowerIcon : MonoBehaviour, IPointerDownHandler
{
    public TowerBlueprint Blueprint { get; private set; }

    Image iconImage;
    Image backgroundImage;
    TMP_Text labelText;
    TMP_Text costText;
    CanvasGroup canvasGroup;
    bool affordable = true;

    static readonly Color AffordableBg = new Color(0.18f, 0.22f, 0.18f, 0.88f);
    static readonly Color UnaffordableBg = new Color(0.18f, 0.12f, 0.12f, 0.7f);
    static readonly Color AffordableCostText = new Color(0.78f, 0.94f, 0.55f, 1f);
    static readonly Color UnaffordableCostText = new Color(1f, 0.45f, 0.45f, 1f);

    public void Init(TowerBlueprint blueprint)
    {
        Blueprint = blueprint;
        BuildVisual();
        Refresh(BuildManager.instance != null && BuildManager.instance.CanAfford(blueprint));
    }

    public void Refresh(bool isAffordable)
    {
        affordable = isAffordable;
        if (canvasGroup != null)
            canvasGroup.alpha = isAffordable ? 1f : 0.45f;
        if (backgroundImage != null)
            backgroundImage.color = isAffordable ? AffordableBg : UnaffordableBg;
        if (costText != null)
            costText.color = isAffordable ? AffordableCostText : UnaffordableCostText;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (!affordable || Blueprint == null) return;
        if (BuildManager.instance == null) return;
        BuildManager.instance.BeginDrag(Blueprint);
    }

    void BuildVisual()
    {
        RectTransform rt = GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(74f, 90f);

        canvasGroup = gameObject.AddComponent<CanvasGroup>();

        backgroundImage = gameObject.AddComponent<Image>();
        backgroundImage.color = AffordableBg;

        GameObject iconGo = CreateChild("Icon");
        RectTransform iconRT = iconGo.GetComponent<RectTransform>();
        iconRT.anchorMin = new Vector2(0.5f, 1f);
        iconRT.anchorMax = new Vector2(0.5f, 1f);
        iconRT.pivot = new Vector2(0.5f, 1f);
        iconRT.anchoredPosition = new Vector2(0f, -6f);
        iconRT.sizeDelta = new Vector2(54f, 54f);
        iconImage = iconGo.AddComponent<Image>();
        iconImage.raycastTarget = false;
        if (Blueprint != null && Blueprint.icon != null)
        {
            iconImage.sprite = Blueprint.icon;
            iconImage.color = Color.white;
            iconImage.preserveAspect = true;
        }
        else
        {
            iconImage.color = new Color(0.42f, 0.78f, 0.55f, 1f);
        }

        GameObject labelGo = CreateChild("Label");
        RectTransform labelRT = labelGo.GetComponent<RectTransform>();
        labelRT.anchorMin = new Vector2(0f, 0f);
        labelRT.anchorMax = new Vector2(1f, 0f);
        labelRT.pivot = new Vector2(0.5f, 0f);
        labelRT.anchoredPosition = new Vector2(0f, 22f);
        labelRT.sizeDelta = new Vector2(0f, 16f);
        labelText = labelGo.AddComponent<TextMeshProUGUI>();
        labelText.text = Blueprint != null ? Blueprint.id : "?";
        labelText.fontSize = 12f;
        labelText.alignment = TextAlignmentOptions.Center;
        labelText.color = Color.white;
        labelText.raycastTarget = false;

        GameObject costGo = CreateChild("Cost");
        RectTransform costRT = costGo.GetComponent<RectTransform>();
        costRT.anchorMin = new Vector2(0f, 0f);
        costRT.anchorMax = new Vector2(1f, 0f);
        costRT.pivot = new Vector2(0.5f, 0f);
        costRT.anchoredPosition = new Vector2(0f, 4f);
        costRT.sizeDelta = new Vector2(0f, 18f);
        costText = costGo.AddComponent<TextMeshProUGUI>();
        costText.text = Blueprint != null ? Blueprint.cost.ToString() : "?";
        costText.fontSize = 14f;
        costText.fontStyle = FontStyles.Bold;
        costText.alignment = TextAlignmentOptions.Center;
        costText.color = AffordableCostText;
        costText.raycastTarget = false;
    }

    GameObject CreateChild(string name)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(transform, false);
        return go;
    }
}
