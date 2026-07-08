using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class EndGameUI : MonoBehaviour
{
    [Header("UI Elements")]
    public Image resultImage;
    public TMP_Text statsText;
    public Button menuButton;

    [Header("Result Sprites")]
    public Sprite victorySprite;
    public Sprite defeatSprite;

    void Start()
    {
        if (menuButton != null)
            menuButton.onClick.AddListener(OnMenuClicked);

        DisplayStats();
    }

    bool IsVictoryResult()
    {
        if (PlayerPrefs.HasKey(GameManager.PrefsEndScreenVictory))
            return PlayerPrefs.GetInt(GameManager.PrefsEndScreenVictory) == 1;
        if (StatsManager.instance != null)
            return StatsManager.instance.IsVictory;
        return false;
    }

    void DisplayStats()
    {
        bool victory = IsVictoryResult();

        if (resultImage != null)
        {
            if (victory)
            {
                if (victorySprite != null) resultImage.sprite = victorySprite;
            }
            else
            {
                if (defeatSprite != null) resultImage.sprite = defeatSprite;
            }
        }

        if (StatsManager.instance != null && statsText != null)
        {
            if (!victory)
            {
                statsText.gameObject.SetActive(false);
            }
            else
            {
                statsText.gameObject.SetActive(true);
                StringBuilder sb = new StringBuilder();
                
                // Unify naming to Shooter/Bombardero and show conditional unlocks
                int currentLevel = GameSettings.SelectedLevel;
                if (currentLevel == 0) // Level 1 victory
                {
                    sb.AppendLine("¡HAS DESBLOQUEADO EL SHOOTER PARA EL NIVEL 2!\n");
                }
                else if (currentLevel == 1) // Level 2 victory
                {
                    sb.AppendLine("¡HAS DESBLOQUEADO EL BOMBARDERO PARA EL NIVEL 3!\n");
                }
                else if (currentLevel == 2) // Level 3 victory
                {
                    sb.AppendLine("¡HAS COMPLETADO EL JUEGO! ¡FELICITACIONES!\n");
                }

                sb.AppendLine("DAÑO POR TORRE:");
                foreach (var kvp in StatsManager.instance.GetTowerDamage())
                {
                    sb.AppendLine($"{FormatName(kvp.Key)}: {kvp.Value}");
                }

                statsText.text = sb.ToString();
            }
        }

        // Add Next Level button conditionally on victory for levels 1 and 2
        if (victory && menuButton != null && GameSettings.SelectedLevel < 2)
        {
            GameObject nextLevelButtonGo = Instantiate(menuButton.gameObject, menuButton.transform.parent);
            nextLevelButtonGo.name = "NextLevelButton";

            TMP_Text nextBtnText = nextLevelButtonGo.GetComponentInChildren<TMP_Text>();
            if (nextBtnText != null)
            {
                nextBtnText.text = "Siguiente Nivel";
            }

            Button nextBtn = nextLevelButtonGo.GetComponent<Button>();
            nextBtn.onClick.RemoveAllListeners();
            nextBtn.onClick.AddListener(() => {
                Time.timeScale = 1f;
                if (StatsManager.instance != null)
                    StatsManager.instance.ResetStats();

                GameSettings.SelectedLevel++;

                if (SceneController.instance != null)
                    SceneController.instance.LoadGame();
                else
                    SceneManager.LoadScene("LoadingScene");
            });

            RectTransform menuRT = menuButton.GetComponent<RectTransform>();
            RectTransform nextRT = nextLevelButtonGo.GetComponent<RectTransform>();

            // Destroy layout constraints on the parent to prevent position overrides
            LayoutGroup lg = menuRT.parent.GetComponent<LayoutGroup>();
            if (lg != null)
            {
                DestroyImmediate(lg);
            }
            ContentSizeFitter csf = menuRT.parent.GetComponent<ContentSizeFitter>();
            if (csf != null)
            {
                DestroyImmediate(csf);
            }

            // Enforce manual side-by-side positioning with 520px spacing (-260 and 260)
            float buttonSpacing = 520f;
            menuRT.anchoredPosition = new Vector2(-buttonSpacing / 2f, menuRT.anchoredPosition.y);
            nextRT.anchoredPosition = new Vector2(buttonSpacing / 2f, menuRT.anchoredPosition.y);
        }
    }

    string FormatName(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return "Desconocido";
        string cleaned = raw;
        if (cleaned.StartsWith("Enemy_")) cleaned = cleaned.Substring("Enemy_".Length);
        cleaned = cleaned.Replace('_', ' ').Trim();
        return cleaned;
    }

    void OnMenuClicked()
    {
        Time.timeScale = 1f;

        if (SceneController.instance != null)
        {
            SceneController.instance.LoadMainMenu();
            return;
        }

        if (StatsManager.instance != null)
            StatsManager.instance.ResetStats();

        SceneManager.LoadScene("MainMenu");
    }
}
