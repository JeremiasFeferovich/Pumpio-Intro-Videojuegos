using System;
using UnityEngine;

public class EventManager : Singleton<EventManager>
{
    protected override void OnSingletonAwake()
    {
        GameAudio.WarmUp();
    }

    public event Action<int> OnCoinsChanged;
    public event Action<int> OnEggsChanged;
    public event Action<int> OnWaveChanged;
    public event Action<string> OnBossPhaseStarted;
    public event Action OnBossDefeated;
    public event Action OnGameOver;
    public event Action OnVictory;

    public void RaiseCoinsChanged(int value) => OnCoinsChanged?.Invoke(value);
    public void RaiseEggsChanged(int value) => OnEggsChanged?.Invoke(value);
    public void RaiseWaveChanged(int value) => OnWaveChanged?.Invoke(value);
    public void RaiseBossPhaseStarted(string bossName) => OnBossPhaseStarted?.Invoke(bossName);
    public void RaiseBossDefeated() => OnBossDefeated?.Invoke();
    public void RaiseGameOver() => OnGameOver?.Invoke();
    public void RaiseVictory() => OnVictory?.Invoke();
}
