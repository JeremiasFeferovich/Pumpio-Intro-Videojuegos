using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TowerUpgradeUI : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private Canvas canvas;
    [SerializeField] private TMP_FontAsset font;

    private GameObject panel;
    private TowerUpgrade currentTower;
    private readonly List<GameObject> buttons = new List<GameObject>();
    private TextMeshProUGUI titleText;

    void Awake()
    {
        if (canvas == null)
            canvas = GetComponentInParent<Canvas>();

        BuildPanel();
        SetVisible(false);
    }

    void OnEnable()
    {
        TowerUpgrade.OnUpgradeChoiceStarted += Show;
        TowerUpgrade.OnUpgradeChoiceEnded += Hide;
    }

    void OnDisable()
    {
        TowerUpgrade.OnUpgradeChoiceStarted -= Show;
        TowerUpgrade.OnUpgradeChoiceEnded -= Hide;
    }

    void Update()
    {
        if (panel == null || !panel.activeSelf) return;
        if (InputHelper.WasEscapePressed())
            Cancel();
    }

    // ── Panel base ────────────────────────────────────────────────────────────

    void BuildPanel()
    {
        panel = new GameObject("UpgradePanel", typeof(RectTransform));
        panel.transform.SetParent(transform, false);
        panel.layer = 5;

        RectTransform rt = panel.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(420f, 300f);

        Image bg = panel.AddComponent<Image>();
        bg.color = new Color(0.07f, 0.07f, 0.07f, 0.95f);

        VerticalLayoutGroup vlg = panel.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(16, 16, 14, 14);
        vlg.spacing = 10f;
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;

        ContentSizeFitter csf = panel.AddComponent<ContentSizeFitter>();
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // Título
        GameObject titleGO = MakeGO("Title", panel.transform);
        titleText = titleGO.AddComponent<TextMeshProUGUI>();
        if (font != null) titleText.font = font;
        titleText.text = "Mejorar Torre";
        titleText.fontSize = 22f;
        titleText.fontStyle = FontStyles.Bold;
        titleText.color = new Color(1f, 0.84f, 0f);
        titleText.alignment = TextAlignmentOptions.Center;
        LayoutElement titleLE = titleGO.AddComponent<LayoutElement>();
        titleLE.preferredHeight = 30f;
    }

    // ── Mostrar / ocultar ─────────────────────────────────────────────────────

    void Show(TowerUpgrade tower)
    {
        currentTower = tower;
        RebuildButtons();
        SetVisible(true);
        if (EventManager.instance != null)
        {
            EventManager.instance.OnCoinsChanged -= HandleCoinsChanged;
            EventManager.instance.OnCoinsChanged += HandleCoinsChanged;
        }
    }

    void Hide()
    {
        currentTower = null;
        SetVisible(false);
        if (EventManager.instance != null)
            EventManager.instance.OnCoinsChanged -= HandleCoinsChanged;
    }

    void HandleCoinsChanged(int value)
    {
        if (panel != null && panel.activeSelf && currentTower != null)
            RebuildButtons();
    }

    void SetVisible(bool visible)
    {
        if (panel != null)
            panel.SetActive(visible);
    }

    // ── Botones dinámicos ─────────────────────────────────────────────────────

    void RebuildButtons()
    {
        foreach (GameObject b in buttons)
            Destroy(b);
        buttons.Clear();

        if (currentTower == null) return;

        if (titleText != null)
            titleText.text = $"Mejorar ({currentTower.GetTotalUpgradesPurchased()}/5)";

        int coins = CurrencyManager.instance != null ? CurrencyManager.instance.CurrentCoins : 0;
        List<TowerStatUpgradeTrack> tracks = currentTower.GetAvailableTracks();
        foreach (TowerStatUpgradeTrack track in tracks)
        {
            TowerStatUpgradeTrack captured = track;
            int displayMax = Mathf.Min(track.maxLevel, 5 - currentTower.GetTotalUpgradesPurchased() + track.currentLevel);
            string label = $"[{track.keyNumber}] {track.displayName}   Lv {track.currentLevel}/{displayMax}   {track.GetNextCost()} monedas";
            AddButton(label, () =>
            {
                currentTower.ApplyTrackFromUI(captured);
            }, null, coins >= track.GetNextCost());
        }

        if (currentTower.HasSpecialAvailable())
        {
            AddButton($"[Especial] Doble Disparo   {currentTower.specialUnlockCost} monedas", () =>
            {
                currentTower.ApplySpecialFromUI();
            }, null, coins >= currentTower.specialUnlockCost);
        }

        AddButton("Cancelar", Cancel, new Color(0.55f, 0.12f, 0.12f));
    }

    void AddButton(string label, System.Action onClick, Color? color = null, bool interactable = true)
    {
        GameObject btnGO = MakeGO("Btn", panel.transform);
        Image btnImg = btnGO.AddComponent<Image>();
        btnImg.color = interactable ? (color ?? new Color(0.18f, 0.38f, 0.18f)) : new Color(0.16f, 0.16f, 0.16f, 0.9f);

        Button btn = btnGO.AddComponent<Button>();
        ColorBlock cb = btn.colors;
        cb.highlightedColor = new Color(0.28f, 0.55f, 0.28f);
        cb.pressedColor = new Color(0.12f, 0.25f, 0.12f);
        btn.colors = cb;
        btn.interactable = interactable;
        btn.onClick.AddListener(() => onClick());

        LayoutElement le = btnGO.AddComponent<LayoutElement>();
        le.preferredHeight = 44f;

        GameObject textGO = MakeGO("Label", btnGO.transform);
        TextMeshProUGUI tmp = textGO.AddComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.text = label;
        tmp.fontSize = 17f;
        tmp.color = interactable ? Color.white : new Color(1f, 1f, 1f, 0.35f);
        tmp.alignment = TextAlignmentOptions.Midline;

        RectTransform textRT = textGO.GetComponent<RectTransform>();
        textRT.anchorMin = Vector2.zero;
        textRT.anchorMax = Vector2.one;
        textRT.offsetMin = new Vector2(8f, 0f);
        textRT.offsetMax = new Vector2(-8f, 0f);

        buttons.Add(btnGO);
    }

    void Cancel()
    {
        if (currentTower != null)
            currentTower.CancelChoice();
        else
            Hide();
    }

    static GameObject MakeGO(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        go.layer = 5;
        return go;
    }
}
