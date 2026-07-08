using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform))]
public class PlacementConfirmUI : MonoBehaviour
{
    [Header("Layout")]
    [Tooltip("Separación entre los botones en pixels (de centro a centro horizontal).")]
    [SerializeField] float buttonSpacing = 38f;
    [Tooltip("Cuánto por encima del centro del ghost se posicionan los botones, en pixels.")]
    [SerializeField] float verticalOffsetAboveGhost = 48f;
    [SerializeField] Vector2 buttonSize = new Vector2(32f, 32f);
    [SerializeField] float labelFontSize = 16f;

    [Header("Estilo (opcionales)")]
    [Tooltip("Sprite de fondo de los botones. Si está vacío, se usa un cuadrado simple.")]
    [SerializeField] Sprite buttonBackgroundSprite;

    [Header("Confirmar")]
    [Tooltip("Sprite del botón Confirmar (ej. un check ✓). Si está vacío, se muestra el texto OK.")]
    [SerializeField] Sprite confirmIconSprite;
    [SerializeField] Vector2 confirmIconSize = new Vector2(20f, 20f);
    [SerializeField] Color confirmIconTint = Color.white;

    [Header("Cancelar")]
    [Tooltip("Sprite del botón Cancelar (ej. una X). Si está vacío, se muestra el texto X.")]
    [SerializeField] Sprite cancelIconSprite;
    [SerializeField] Vector2 cancelIconSize = new Vector2(16f, 16f);
    [SerializeField] Color cancelIconTint = new Color(0.95f, 0.95f, 0.95f, 1f);

    BuildManager buildManager;
    RectTransform rootRect;
    RectTransform confirmRect;
    RectTransform cancelRect;
    Button confirmButton;
    Button cancelButton;
    Image confirmImage;
    bool pinned;

    static readonly Color ConfirmEnabled = new Color(0.32f, 0.78f, 0.36f, 1f);
    static readonly Color ConfirmDisabled = new Color(0.32f, 0.78f, 0.36f, 0.35f);
    static readonly Color CancelColor = new Color(0.82f, 0.32f, 0.32f, 1f);

    void Awake()
    {
        ForceRootRectFullStretch();
        BuildButtons();
        SetVisible(false);
    }

    IEnumerator Start()
    {
        while (BuildManager.instance == null)
            yield return null;
        buildManager = BuildManager.instance;
        buildManager.OnPinned += HandlePinned;
        buildManager.OnGhostMoved += HandleGhostMoved;
        buildManager.OnPlacementEnded += HandlePlacementEnded;
        buildManager.OnDragStarted += HandleDragStarted;
    }

    void OnDestroy()
    {
        if (buildManager == null) return;
        buildManager.OnPinned -= HandlePinned;
        buildManager.OnGhostMoved -= HandleGhostMoved;
        buildManager.OnPlacementEnded -= HandlePlacementEnded;
        buildManager.OnDragStarted -= HandleDragStarted;
    }

    void LateUpdate()
    {
        if (!pinned || buildManager == null) return;
        Camera cam = Camera.main;
        if (cam == null) return;
        Vector3 screenPoint = cam.WorldToScreenPoint(buildManager.GhostPosition);
        if (screenPoint.z <= 0f)
        {
            SetVisible(false);
            return;
        }
        Vector2 localPoint;
        Canvas canvas = rootRect.GetComponentInParent<Canvas>();
        Camera uiCam = (canvas != null && canvas.renderMode == RenderMode.ScreenSpaceOverlay) ? null : cam;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rootRect, screenPoint, uiCam, out localPoint))
            return;
        float halfSpacing = buttonSpacing * 0.5f;
        SetAnchoredPos(confirmRect, new Vector2(localPoint.x - halfSpacing, localPoint.y + verticalOffsetAboveGhost));
        SetAnchoredPos(cancelRect, new Vector2(localPoint.x + halfSpacing, localPoint.y + verticalOffsetAboveGhost));
    }

    void SetAnchoredPos(RectTransform rt, Vector2 anchoredPx)
    {
        if (rt == null) return;
        rt.anchoredPosition = anchoredPx;
    }

    void ForceRootRectFullStretch()
    {
        rootRect = GetComponent<RectTransform>();
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.pivot = new Vector2(0.5f, 0.5f);
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;
        rootRect.localScale = Vector3.one;
        rootRect.localRotation = Quaternion.identity;
    }

    void HandlePinned(Vector3 position, bool valid)
    {
        pinned = true;
        SetVisible(true);
        UpdateConfirmAffordance(valid);
    }

    void HandleGhostMoved(Vector3 position, bool valid)
    {
        if (!pinned) return;
        UpdateConfirmAffordance(valid);
    }

    void HandleDragStarted(TowerBlueprint blueprint)
    {
        pinned = false;
        SetVisible(false);
    }

    void HandlePlacementEnded()
    {
        pinned = false;
        SetVisible(false);
    }

    void UpdateConfirmAffordance(bool valid)
    {
        if (confirmButton == null) return;
        confirmButton.interactable = valid;
        if (confirmImage != null)
            confirmImage.color = valid ? ConfirmEnabled : ConfirmDisabled;
    }

    void SetVisible(bool visible)
    {
        if (confirmRect != null) confirmRect.gameObject.SetActive(visible);
        if (cancelRect != null) cancelRect.gameObject.SetActive(visible);
    }

    void BuildButtons()
    {
        GameObject confirmGo = CreateButton("ConfirmBtn", "OK", ConfirmEnabled, confirmIconSprite, confirmIconSize, confirmIconTint, out confirmButton, out confirmImage);
        confirmRect = confirmGo.GetComponent<RectTransform>();
        GameObject cancelGo = CreateButton("CancelBtn", "X", CancelColor, cancelIconSprite, cancelIconSize, cancelIconTint, out cancelButton, out _);
        cancelRect = cancelGo.GetComponent<RectTransform>();
        confirmButton.onClick.AddListener(() =>
        {
            if (BuildManager.instance != null)
                BuildManager.instance.ConfirmPlacement();
        });
        cancelButton.onClick.AddListener(() =>
        {
            if (BuildManager.instance != null)
                BuildManager.instance.CancelPlacement();
        });
    }

    GameObject CreateButton(string name, string fallbackLabel, Color color, Sprite iconSprite, Vector2 iconSize, Color iconTint, out Button btn, out Image bgImage)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(transform, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.localScale = Vector3.one;
        rt.localRotation = Quaternion.identity;
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = buttonSize;
        rt.anchoredPosition = Vector2.zero;

        bgImage = go.AddComponent<Image>();
        bgImage.color = color;
        bgImage.raycastTarget = true;
        if (buttonBackgroundSprite != null)
        {
            bgImage.sprite = buttonBackgroundSprite;
            bgImage.type = Image.Type.Sliced;
        }

        Shadow shadow = go.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.45f);
        shadow.effectDistance = new Vector2(0f, -2f);

        btn = go.AddComponent<Button>();
        btn.targetGraphic = bgImage;
        ColorBlock cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
        cb.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
        cb.disabledColor = new Color(1f, 1f, 1f, 0.4f);
        cb.colorMultiplier = 1f;
        btn.colors = cb;

        if (iconSprite != null)
            BuildIcon(go.transform, iconSprite, iconSize, iconTint);
        else
            BuildLabel(go.transform, fallbackLabel);

        return go;
    }

    void BuildIcon(Transform parent, Sprite sprite, Vector2 size, Color tint)
    {
        GameObject iconGo = new GameObject("Icon", typeof(RectTransform));
        iconGo.transform.SetParent(parent, false);
        RectTransform iconRT = iconGo.GetComponent<RectTransform>();
        iconRT.localScale = Vector3.one;
        iconRT.localRotation = Quaternion.identity;
        iconRT.anchorMin = new Vector2(0.5f, 0.5f);
        iconRT.anchorMax = new Vector2(0.5f, 0.5f);
        iconRT.pivot = new Vector2(0.5f, 0.5f);
        iconRT.sizeDelta = size;
        iconRT.anchoredPosition = Vector2.zero;
        Image img = iconGo.AddComponent<Image>();
        img.sprite = sprite;
        img.color = tint;
        img.preserveAspect = true;
        img.raycastTarget = false;
    }

    void BuildLabel(Transform parent, string label)
    {
        GameObject txt = new GameObject("Label", typeof(RectTransform));
        txt.transform.SetParent(parent, false);
        RectTransform txtRT = txt.GetComponent<RectTransform>();
        txtRT.localScale = Vector3.one;
        txtRT.localRotation = Quaternion.identity;
        txtRT.anchorMin = Vector2.zero;
        txtRT.anchorMax = Vector2.one;
        txtRT.pivot = new Vector2(0.5f, 0.5f);
        txtRT.offsetMin = Vector2.zero;
        txtRT.offsetMax = Vector2.zero;
        TextMeshProUGUI tmp = txt.AddComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.enableAutoSizing = false;
        tmp.fontSize = labelFontSize;
        tmp.fontSizeMin = labelFontSize;
        tmp.fontSizeMax = labelFontSize;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.overflowMode = TextOverflowModes.Overflow;
    }
}
