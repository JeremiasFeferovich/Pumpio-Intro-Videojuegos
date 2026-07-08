using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform))]
public class UIHUD : MonoBehaviour
{
    [Header("Estética")]
    [SerializeField] private TMP_FontAsset hudFont;

    [Header("Íconos")]
    [SerializeField] private Sprite coinSprite;
    [SerializeField] private Sprite eggSprite;

    private TMP_Text coinsText;
    private TMP_Text eggsText;
    private TMP_Text waveText;
    private WaveManager waveManager;

    private Image btnPauseImg;
    private Image btnX1Img;
    private Image btnX2Img;

    void Awake()
    {
        if (coinSprite == null)
            coinSprite = Resources.Load<Sprite>("UI/coin");
        if (eggSprite == null)
            eggSprite = Resources.Load<Sprite>("UI/egg");

        BuildHUD();
    }

    void Start()
    {
        EventManager.instance.OnCoinsChanged += UpdateCoinsText;
        EventManager.instance.OnEggsChanged += UpdateEggsText;
        EventManager.instance.OnWaveChanged += UpdateWaveText;
        EventManager.instance.OnBossPhaseStarted += ShowBossPhase;
        EventManager.instance.OnBossDefeated += HideBossPhase;

        if (CurrencyManager.instance != null)
            UpdateCoinsText(CurrencyManager.instance.CurrentCoins);

        if (EggManager.instance != null)
            UpdateEggsText(EggManager.instance.CurrentEggs);

        waveManager = Object.FindFirstObjectByType<WaveManager>();
        if (waveManager != null)
        {
            UpdateWaveText(waveManager.CurrentWaveIndex + 1);
        }

        Time.timeScale = 1f;
        UpdateSpeedButtonsVisuals();
    }

    void OnDestroy()
    {
        if (EventManager.instance != null)
        {
            EventManager.instance.OnCoinsChanged -= UpdateCoinsText;
            EventManager.instance.OnEggsChanged -= UpdateEggsText;
            EventManager.instance.OnWaveChanged -= UpdateWaveText;
            EventManager.instance.OnBossPhaseStarted -= ShowBossPhase;
            EventManager.instance.OnBossDefeated -= HideBossPhase;
        }
    }

    void BuildHUD()
    {
        RectTransform root = GetComponent<RectTransform>();
        root.anchorMin = new Vector2(0f, 1f);
        root.anchorMax = new Vector2(1f, 1f);
        root.pivot = new Vector2(0.5f, 1f);
        root.anchoredPosition = Vector2.zero;
        root.sizeDelta = new Vector2(0f, 60f);

        GameObject topBar = CreateGO("TopBar", transform);
        Image topBarBg = topBar.AddComponent<Image>();
        topBarBg.color = new Color(0.08f, 0.08f, 0.08f, 0.82f);
        RectTransform topBarRT = topBar.GetComponent<RectTransform>();
        topBarRT.anchorMin = Vector2.zero;
        topBarRT.anchorMax = Vector2.one;
        topBarRT.offsetMin = Vector2.zero;
        topBarRT.offsetMax = Vector2.zero;

        HorizontalLayoutGroup topBarHLG = topBar.AddComponent<HorizontalLayoutGroup>();
        topBarHLG.padding = new RectOffset(12, 12, 8, 8);
        topBarHLG.spacing = 14f;
        topBarHLG.childAlignment = TextAnchor.MiddleLeft;
        topBarHLG.childForceExpandWidth = false;
        topBarHLG.childForceExpandHeight = true;
        topBarHLG.childControlWidth = true;
        topBarHLG.childControlHeight = true;

        coinsText = BuildStatPanel(topBar.transform, coinSprite, new Color(1f, 0.84f, 0f), 130f);
        eggsText = BuildStatPanel(topBar.transform, eggSprite, new Color(0.85f, 0.95f, 1f), 110f, 34f);

        GameObject spacer = CreateGO("Spacer", topBar.transform);
        LayoutElement spacerLE = spacer.AddComponent<LayoutElement>();
        spacerLE.flexibleWidth = 1f;

        waveText = BuildWavePanel(topBar.transform, 150f);

        BuildSpeedControlPanel(topBar.transform);

        GrassBuildRules.TopHudBlockScreenHeight = root.sizeDelta.y + 16f;
    }

    TMP_Text BuildStatPanel(Transform parent, Sprite sprite, Color fallbackColor, float panelWidth, float iconSize = 26f)
    {
        GameObject panel = CreateGO("StatPanel", parent);
        panel.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.40f);

        LayoutElement panelLE = panel.AddComponent<LayoutElement>();
        panelLE.minWidth = panelWidth;
        panelLE.preferredWidth = panelWidth;
        panelLE.flexibleWidth = 0f;

        HorizontalLayoutGroup panelHLG = panel.AddComponent<HorizontalLayoutGroup>();
        panelHLG.padding = new RectOffset(10, 10, 4, 4);
        panelHLG.spacing = 8f;
        panelHLG.childAlignment = TextAnchor.MiddleLeft;
        panelHLG.childForceExpandWidth = false;
        panelHLG.childForceExpandHeight = true;
        panelHLG.childControlWidth = true;
        panelHLG.childControlHeight = true;

        GameObject icon = CreateGO("Icon", panel.transform);
        Image iconImg = icon.AddComponent<Image>();
        iconImg.sprite = sprite;
        iconImg.color = sprite != null ? Color.white : fallbackColor;
        iconImg.preserveAspect = true;
        LayoutElement iconLE = icon.AddComponent<LayoutElement>();
        iconLE.minWidth = iconSize;
        iconLE.preferredWidth = iconSize;
        iconLE.minHeight = iconSize;
        iconLE.preferredHeight = iconSize;
        iconLE.flexibleWidth = 0f;

        GameObject textGO = CreateGO("Value", panel.transform);
        TextMeshProUGUI tmp = textGO.AddComponent<TextMeshProUGUI>();
        if (hudFont != null) tmp.font = hudFont;
        tmp.text = "0";
        tmp.fontSize = 26f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = Color.white;
        tmp.alignment = TextAlignmentOptions.MidlineLeft;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.outlineWidth = 0.18f;
        tmp.outlineColor = Color.black;
        LayoutElement textLE = textGO.AddComponent<LayoutElement>();
        textLE.flexibleWidth = 1f;

        return tmp;
    }

    TMP_Text BuildWavePanel(Transform parent, float panelWidth)
    {
        GameObject panel = CreateGO("WavePanel", parent);
        panel.AddComponent<Image>().color = new Color(0.17f, 0.54f, 0.17f, 0.92f);

        LayoutElement panelLE = panel.AddComponent<LayoutElement>();
        panelLE.minWidth = panelWidth;
        panelLE.flexibleWidth = 1f;

        ContentSizeFitter csf = panel.AddComponent<ContentSizeFitter>();
        csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        csf.verticalFit = ContentSizeFitter.FitMode.Unconstrained;

        HorizontalLayoutGroup panelHLG = panel.AddComponent<HorizontalLayoutGroup>();
        panelHLG.padding = new RectOffset(16, 16, 4, 4); // Slightly larger padding for better aesthetics
        panelHLG.spacing = 0f;
        panelHLG.childAlignment = TextAnchor.MiddleLeft;
        panelHLG.childForceExpandWidth = true;
        panelHLG.childForceExpandHeight = true;
        panelHLG.childControlWidth = true;
        panelHLG.childControlHeight = true;

        GameObject textGO = CreateGO("WaveText", panel.transform);
        TextMeshProUGUI tmp = textGO.AddComponent<TextMeshProUGUI>();
        if (hudFont != null) tmp.font = hudFont;
        tmp.text = "Ronda 1";
        tmp.fontSize = 24f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = Color.white;
        tmp.alignment = TextAlignmentOptions.Midline;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.outlineWidth = 0.18f;
        tmp.outlineColor = Color.black;

        return tmp;
    }

    GameObject CreateGO(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        go.layer = 5;
        return go;
    }

    void UpdateCoinsText(int value) { if (coinsText != null) coinsText.text = value.ToString(); }
    void UpdateEggsText(int value) { if (eggsText != null) eggsText.text = value.ToString(); }
    void UpdateWaveText(int waveNumber)
    {
        if (waveText == null) return;
        if (waveManager == null)
            waveManager = Object.FindFirstObjectByType<WaveManager>();
        if (waveManager != null && waveManager.IsBossPhase)
            return;
        int total = waveManager != null ? waveManager.TotalWaves : 0;
        waveText.text = total > 0 ? $"Ronda {waveNumber} / {total}" : $"Ronda {waveNumber}";
        waveText.color = Color.white;
    }

    void ShowBossPhase(string bossName)
    {
        if (waveText == null) return;
        waveText.text = string.IsNullOrEmpty(bossName) ? "¡BOSS!" : $"¡BOSS! {bossName}";
        waveText.color = new Color(1f, 0.45f, 0.35f);
    }

    void HideBossPhase()
    {
        if (waveText == null) return;
        waveText.text = "Victoria";
        waveText.color = new Color(0.85f, 1f, 0.75f);
    }

    void BuildSpeedControlPanel(Transform parent)
    {
        GameObject panel = CreateGO("SpeedPanel", parent);
        HorizontalLayoutGroup hlg = panel.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 8f;
        hlg.childAlignment = TextAnchor.MiddleRight;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;

        LayoutElement panelLE = panel.AddComponent<LayoutElement>();
        panelLE.flexibleWidth = 0f;

        // Button Pause
        GameObject btnPause = CreateGO("BtnPause", panel.transform);
        btnPauseImg = btnPause.AddComponent<Image>();
        LayoutElement lePause = btnPause.AddComponent<LayoutElement>();
        lePause.preferredWidth = 44f;
        lePause.preferredHeight = 34f;
        Button buttonPause = btnPause.AddComponent<Button>();
        buttonPause.onClick.AddListener(() => {
            Time.timeScale = 0f;
            UpdateSpeedButtonsVisuals();
        });
        AddTextToButton(btnPause.transform, "||");

        // Button x1
        GameObject btnX1 = CreateGO("BtnX1", panel.transform);
        btnX1Img = btnX1.AddComponent<Image>();
        LayoutElement leX1 = btnX1.AddComponent<LayoutElement>();
        leX1.preferredWidth = 44f;
        leX1.preferredHeight = 34f;
        Button buttonX1 = btnX1.AddComponent<Button>();
        buttonX1.onClick.AddListener(() => {
            Time.timeScale = 1f;
            UpdateSpeedButtonsVisuals();
        });
        AddTextToButton(btnX1.transform, "x1");

        // Button x2
        GameObject btnX2 = CreateGO("BtnX2", panel.transform);
        btnX2Img = btnX2.AddComponent<Image>();
        LayoutElement leX2 = btnX2.AddComponent<LayoutElement>();
        leX2.preferredWidth = 44f;
        leX2.preferredHeight = 34f;
        Button buttonX2 = btnX2.AddComponent<Button>();
        buttonX2.onClick.AddListener(() => {
            Time.timeScale = 2f;
            UpdateSpeedButtonsVisuals();
        });
        AddTextToButton(btnX2.transform, "x2");
    }

    void AddTextToButton(Transform parent, string label)
    {
        GameObject textGO = CreateGO("Label", parent);
        TextMeshProUGUI tmp = textGO.AddComponent<TextMeshProUGUI>();
        if (hudFont != null) tmp.font = hudFont;
        tmp.text = label;
        tmp.fontSize = 15f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = Color.white;
        tmp.alignment = TextAlignmentOptions.Center;

        RectTransform textRT = textGO.GetComponent<RectTransform>();
        textRT.anchorMin = Vector2.zero;
        textRT.anchorMax = Vector2.one;
        textRT.offsetMin = Vector2.zero;
        textRT.offsetMax = Vector2.zero;
    }

    void UpdateSpeedButtonsVisuals()
    {
        Color activeColor = new Color(0.18f, 0.70f, 0.18f, 1f);
        Color inactiveColor = new Color(0.15f, 0.15f, 0.15f, 0.85f);

        if (btnPauseImg != null) btnPauseImg.color = Time.timeScale == 0f ? activeColor : inactiveColor;
        if (btnX1Img != null) btnX1Img.color = Time.timeScale == 1f ? activeColor : inactiveColor;
        if (btnX2Img != null) btnX2Img.color = Time.timeScale == 2f ? activeColor : inactiveColor;
    }

    [Header("Pause Menu State")]
    private GameObject pauseMenuOverlay;
    private float savedTimeScale = 1f;
    private bool isPaused = false;

    void Update()
    {
        if (InputHelper.WasEscapePressed())
        {
            TogglePauseMenu();
        }
    }

    public void TogglePauseMenu()
    {
        isPaused = !isPaused;

        if (isPaused)
        {
            // Open Pause Menu
            savedTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            UpdateSpeedButtonsVisuals();

            // Build Pause Menu UI
            Transform parentCanvas = transform.parent != null ? transform.parent : transform;
            pauseMenuOverlay = CreateGO("PauseMenuOverlay", parentCanvas);
            pauseMenuOverlay.transform.SetAsLastSibling();
            
            // Fullscreen stretch
            RectTransform overlayRT = pauseMenuOverlay.GetComponent<RectTransform>();
            overlayRT.anchorMin = Vector2.zero;
            overlayRT.anchorMax = Vector2.one;
            overlayRT.offsetMin = Vector2.zero;
            overlayRT.offsetMax = Vector2.zero;

            Image overlayImg = pauseMenuOverlay.AddComponent<Image>();
            overlayImg.color = new Color(0f, 0f, 0f, 0.75f);
            overlayImg.raycastTarget = true; // Blocks clicks to background UI/gameplay

            // Center Panel
            GameObject centerPanel = CreateGO("CenterPanel", pauseMenuOverlay.transform);
            Image centerPanelBg = centerPanel.AddComponent<Image>();
            centerPanelBg.color = new Color(0.12f, 0.12f, 0.12f, 0.95f);
            
            RectTransform centerRT = centerPanel.GetComponent<RectTransform>();
            centerRT.anchorMin = new Vector2(0.5f, 0.5f);
            centerRT.anchorMax = new Vector2(0.5f, 0.5f);
            centerRT.pivot = new Vector2(0.5f, 0.5f);
            centerRT.sizeDelta = new Vector2(280f, 220f);

            // Vertical Layout for title and buttons
            VerticalLayoutGroup vlg = centerPanel.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(20, 20, 20, 20);
            vlg.spacing = 15f;
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;

            // Title "PAUSA"
            GameObject titleGO = CreateGO("Title", centerPanel.transform);
            TextMeshProUGUI titleText = titleGO.AddComponent<TextMeshProUGUI>();
            if (hudFont != null) titleText.font = hudFont;
            titleText.text = "PAUSA";
            titleText.fontSize = 28f;
            titleText.fontStyle = FontStyles.Bold;
            titleText.color = Color.white;
            titleText.alignment = TextAlignmentOptions.Center;

            // Button Continuar
            GameObject btnContinue = CreateGO("BtnContinue", centerPanel.transform);
            Image btnContinueImg = btnContinue.AddComponent<Image>();
            btnContinueImg.color = new Color(0.18f, 0.70f, 0.18f, 1f);
            LayoutElement leContinue = btnContinue.AddComponent<LayoutElement>();
            leContinue.preferredHeight = 40f;
            Button buttonContinue = btnContinue.AddComponent<Button>();
            buttonContinue.onClick.AddListener(() => TogglePauseMenu());
            AddTextToButton(btnContinue.transform, "Continuar");

            // Button Salir
            GameObject btnQuit = CreateGO("BtnQuit", centerPanel.transform);
            Image btnQuitImg = btnQuit.AddComponent<Image>();
            btnQuitImg.color = new Color(0.70f, 0.18f, 0.18f, 1f);
            LayoutElement leQuit = btnQuit.AddComponent<LayoutElement>();
            leQuit.preferredHeight = 40f;
            Button buttonQuit = btnQuit.AddComponent<Button>();
            buttonQuit.onClick.AddListener(() => {
                Time.timeScale = 1f; // Restore time before changing scenes
                if (SceneController.instance != null)
                    SceneController.instance.LoadMainMenu();
                else
                    UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
            });
            AddTextToButton(btnQuit.transform, "Salir");
        }
        else
        {
            // Close Pause Menu
            if (pauseMenuOverlay != null)
            {
                Destroy(pauseMenuOverlay);
            }
            Time.timeScale = savedTimeScale;
            UpdateSpeedButtonsVisuals();
        }
    }
}
