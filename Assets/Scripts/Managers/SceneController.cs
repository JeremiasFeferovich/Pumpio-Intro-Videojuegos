using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneController : Singleton<SceneController>
{
    protected override bool PersistAcrossScenes => true;

    public string mainMenuSceneName = "MainMenu";
    public string endGameSceneName = "EndGame";
    public string loadingSceneName = "LoadingScene";

    [Tooltip("Escenas de niveles en orden, indexadas por GameSettings.SelectedLevel (0 = nivel 1).")]
    public string[] levelSceneNames = { "Level1", "Level2", "Level3" };

    const string TargetSceneKey = "LoadingTarget";

    public void LoadMainMenu()
    {
        Time.timeScale = 1f;
        StartCoroutine(GoViaLoading(mainMenuSceneName));
    }

    public void LoadGame()
    {
        Time.timeScale = 1f;
        if (StatsManager.instance != null)
            StatsManager.instance.ResetStats();
        StartCoroutine(GoViaLoading(ResolveLevelSceneName(GameSettings.SelectedLevel)));
    }

    public string ResolveLevelSceneName(int level)
    {
        if (levelSceneNames == null || levelSceneNames.Length == 0)
            return mainMenuSceneName;
        int index = Mathf.Clamp(level, 0, levelSceneNames.Length - 1);
        return levelSceneNames[index];
    }

    public void LoadEndGame()
    {
        StartCoroutine(GoViaLoading(endGameSceneName));
    }

    IEnumerator GoViaLoading(string targetScene)
    {
        PlayerPrefs.SetString(TargetSceneKey, targetScene);
        PlayerPrefs.Save();
        yield return SceneManager.LoadSceneAsync(loadingSceneName);
    }

    public void ExitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
