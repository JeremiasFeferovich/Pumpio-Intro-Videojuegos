using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : Singleton<GameManager>
{
    public const string PrefsEndScreenVictory = "Pumpio_EndScreenIsVictory";

    public bool IsGameOver { get; private set; }
    public bool IsVictory { get; private set; }

    void Start()
    {
        EventManager.instance.OnGameOver += HandleGameOver;
        EventManager.instance.OnVictory += HandleVictory;
    }

    void OnDestroy()
    {
        if (EventManager.instance != null)
        {
            EventManager.instance.OnGameOver -= HandleGameOver;
            EventManager.instance.OnVictory -= HandleVictory;
        }
    }

    void HandleGameOver()
    {
        if (IsGameOver)
            return;

        IsGameOver = true;
        Time.timeScale = 0f;
        Debug.Log("Game Over");

        if (StatsManager.instance != null)
            StatsManager.instance.IsVictory = false;

        PlayerPrefs.SetInt(PrefsEndScreenVictory, 0);
        PlayerPrefs.Save();

        StartCoroutine(LoadEndGameDelayed());
    }

    void HandleVictory()
    {
        if (IsGameOver)
            return;

        IsVictory = true;
        Time.timeScale = 0f;
        Debug.Log("Victory");

        if (StatsManager.instance != null)
            StatsManager.instance.IsVictory = true;

        PlayerPrefs.SetInt(PrefsEndScreenVictory, 1);
        PlayerPrefs.Save();

        StartCoroutine(LoadEndGameDelayed());
    }

    IEnumerator LoadEndGameDelayed()
    {
        yield return new WaitForSecondsRealtime(0.5f);
        if (SceneController.instance != null)
            SceneController.instance.LoadEndGame();
        else
            SceneManager.LoadScene("EndGame");
    }
}
