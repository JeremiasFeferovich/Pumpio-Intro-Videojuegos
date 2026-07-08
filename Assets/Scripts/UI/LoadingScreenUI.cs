using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Adjuntá este script al Canvas de la escena LoadingScene.
// SceneController escribe el nombre de la escena destino en PlayerPrefs antes de cargar LoadingScene.
public class LoadingScreenUI : MonoBehaviour
{
    [SerializeField] private Image progressFill;
    [SerializeField] private TMP_Text progressText;
    [SerializeField] private float minimumLoadTime = 0f;

    const string TargetSceneKey = "LoadingTarget";

    void Start()
    {
        string target = PlayerPrefs.GetString(TargetSceneKey, "");
        if (string.IsNullOrEmpty(target))
        {
            Debug.LogWarning("LoadingScreenUI: no hay escena destino en PlayerPrefs.");
            return;
        }
        StartCoroutine(LoadAsync(target));
    }

    IEnumerator LoadAsync(string sceneName)
    {
        AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
        op.allowSceneActivation = false;

        float elapsed = 0f;

        while (!op.isDone)
        {
            elapsed += Time.unscaledDeltaTime;

            // Combina el progreso real con el tiempo mínimo para que la barra se vea.
            float loadProgress  = Mathf.Clamp01(op.progress / 0.9f);
            float timeProgress  = minimumLoadTime > 0f ? Mathf.Clamp01(elapsed / minimumLoadTime) : 1f;
            float displayProgress = Mathf.Min(loadProgress, timeProgress);
            SetProgress(displayProgress);

            bool loadDone = op.progress >= 0.9f;
            bool timeDone = elapsed >= minimumLoadTime;

            if (loadDone && timeDone)
            {
                SetProgress(1f);
                op.allowSceneActivation = true;
            }

            yield return null;
        }
    }

    void SetProgress(float t)
    {
        if (progressFill != null)
            progressFill.rectTransform.anchorMax = new Vector2(t, 1f);

        if (progressText != null)
            progressText.text = $"Cargando... {Mathf.RoundToInt(t * 100f)}%";
    }
}
