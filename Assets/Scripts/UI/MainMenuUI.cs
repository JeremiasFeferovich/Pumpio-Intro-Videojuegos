using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MainMenuUI : MonoBehaviour
{
    [Header("Botones principales")]
    public Button startButton;
    public Button exitButton;

    [Header("Selector de dificultad (asignar en el Inspector)")]
    [Tooltip("Cargá los 3 botones que armaste en la escena con el estilo del menú.")]
    public List<DifficultyButtonBinding> difficultyButtons = new List<DifficultyButtonBinding>();

    [Header("Selector de nivel (asignar en el Inspector)")]
    [Tooltip("Cargá los botones de selección de nivel. El campo level es el índice (0 = nivel 1).")]
    public List<LevelButtonBinding> levelButtons = new List<LevelButtonBinding>();

    [Header("Estilo del botón seleccionado")]
    [Tooltip("Color del Image del botón cuando esa dificultad está seleccionada.")]
    public Color selectedBackgroundColor = new Color(1f, 0.84f, 0f);
    [Tooltip("Color del Image del botón cuando esa dificultad NO está seleccionada. Si dejás (0,0,0,0) se mantiene el color original del botón.")]
    public Color unselectedBackgroundColor = new Color(0f, 0f, 0f, 0f);
    [Tooltip("Color del texto del botón cuando esa dificultad está seleccionada.")]
    public Color selectedTextColor = new Color(0.15f, 0.10f, 0f);
    [Tooltip("Color del texto del botón cuando NO está seleccionada. Si dejás (0,0,0,0) se mantiene el color original del texto.")]
    public Color unselectedTextColor = new Color(0f, 0f, 0f, 0f);

    private readonly Dictionary<Button, Color> originalBackgroundColors = new Dictionary<Button, Color>();
    private readonly Dictionary<Button, Color> originalLabelColors = new Dictionary<Button, Color>();

    void Start()
    {
        if (startButton != null)
            startButton.onClick.AddListener(OnStartClicked);
        if (exitButton != null)
            exitButton.onClick.AddListener(OnExitClicked);
        WireDifficultyButtons();
        RefreshDifficultyHighlight();
        WireLevelButtons();
        RefreshLevelHighlight();
    }

    void OnStartClicked()
    {
        if (SceneController.instance != null)
            SceneController.instance.LoadGame();
    }

    void OnExitClicked()
    {
        if (SceneController.instance != null)
            SceneController.instance.ExitGame();
    }

    void WireDifficultyButtons()
    {
        foreach (DifficultyButtonBinding binding in difficultyButtons)
        {
            if (binding == null || binding.button == null) continue;
            Image img = binding.button.GetComponent<Image>();
            if (img != null && !originalBackgroundColors.ContainsKey(binding.button))
                originalBackgroundColors[binding.button] = img.color;
            TMP_Text label = binding.button.GetComponentInChildren<TMP_Text>(true);
            if (label != null && !originalLabelColors.ContainsKey(binding.button))
                originalLabelColors[binding.button] = label.color;
            Difficulty captured = binding.difficulty;
            binding.button.onClick.AddListener(() => OnDifficultySelected(captured));
        }
    }

    void OnDifficultySelected(Difficulty difficulty)
    {
        GameSettings.SelectedDifficulty = difficulty;
        RefreshDifficultyHighlight();
    }

    void RefreshDifficultyHighlight()
    {
        Difficulty current = GameSettings.SelectedDifficulty;
        foreach (DifficultyButtonBinding binding in difficultyButtons)
        {
            if (binding == null || binding.button == null) continue;
            bool selected = binding.difficulty == current;
            Image img = binding.button.GetComponent<Image>();
            if (img != null)
                img.color = selected
                    ? selectedBackgroundColor
                    : ResolveUnselected(originalBackgroundColors, binding.button, unselectedBackgroundColor);
            TMP_Text label = binding.button.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
                label.color = selected
                    ? selectedTextColor
                    : ResolveUnselected(originalLabelColors, binding.button, unselectedTextColor);
        }
    }

    void WireLevelButtons()
    {
        foreach (LevelButtonBinding binding in levelButtons)
        {
            if (binding == null || binding.button == null) continue;
            Image img = binding.button.GetComponent<Image>();
            if (img != null && !originalBackgroundColors.ContainsKey(binding.button))
                originalBackgroundColors[binding.button] = img.color;
            TMP_Text label = binding.button.GetComponentInChildren<TMP_Text>(true);
            if (label != null && !originalLabelColors.ContainsKey(binding.button))
                originalLabelColors[binding.button] = label.color;
            int captured = binding.level;
            binding.button.onClick.AddListener(() => OnLevelSelected(captured));
        }
    }

    void OnLevelSelected(int level)
    {
        GameSettings.SelectedLevel = level;
        RefreshLevelHighlight();
    }

    void RefreshLevelHighlight()
    {
        int current = GameSettings.SelectedLevel;
        foreach (LevelButtonBinding binding in levelButtons)
        {
            if (binding == null || binding.button == null) continue;
            bool selected = binding.level == current;
            Image img = binding.button.GetComponent<Image>();
            if (img != null)
                img.color = selected
                    ? selectedBackgroundColor
                    : ResolveUnselected(originalBackgroundColors, binding.button, unselectedBackgroundColor);
            TMP_Text label = binding.button.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
                label.color = selected
                    ? selectedTextColor
                    : ResolveUnselected(originalLabelColors, binding.button, unselectedTextColor);
        }
    }

    static Color ResolveUnselected(Dictionary<Button, Color> originals, Button btn, Color overrideColor)
    {
        if (overrideColor.a > 0f) return overrideColor;
        return originals.TryGetValue(btn, out Color original) ? original : Color.white;
    }
}

[Serializable]
public class DifficultyButtonBinding
{
    public Difficulty difficulty;
    public Button button;
}

[Serializable]
public class LevelButtonBinding
{
    public int level;
    public Button button;
}
