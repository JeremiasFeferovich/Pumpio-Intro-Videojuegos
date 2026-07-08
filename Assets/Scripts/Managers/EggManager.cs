using System;
using UnityEngine;

public class EggManager : Singleton<EggManager>
{
    protected override void OnSingletonAwake()
    {
        CurrentEggs = startingEggs;
        OnEggsChanged?.Invoke(CurrentEggs);
    }

    public int startingEggs = 10;

    public int CurrentEggs { get; private set; }
    public int EggsCarriedByEnemies { get; private set; }

    public event Action<int> OnEggsChanged;
    public event Action OnGameOver;

    public bool TryStealEgg()
    {
        if (CurrentEggs <= 0)
            return false;

        CurrentEggs--;
        EggsCarriedByEnemies++;
        OnEggsChanged?.Invoke(CurrentEggs);
        EventManager.instance.RaiseEggsChanged(CurrentEggs);

        return true;
    }

    public int TryStealAllEggs()
    {
        if (CurrentEggs <= 0)
            return 0;

        int stolen = CurrentEggs;
        CurrentEggs = 0;
        EggsCarriedByEnemies += stolen;
        OnEggsChanged?.Invoke(CurrentEggs);
        EventManager.instance.RaiseEggsChanged(CurrentEggs);
        return stolen;
    }

    public void ReturnEggFromEnemy()
    {
        ReturnEggsFromEnemy(1);
    }

    public void ReturnEggsFromEnemy(int count)
    {
        if (count <= 0 || EggsCarriedByEnemies <= 0)
            return;

        if (count > EggsCarriedByEnemies)
            count = EggsCarriedByEnemies;

        EggsCarriedByEnemies -= count;
        CurrentEggs += count;
        OnEggsChanged?.Invoke(CurrentEggs);
        EventManager.instance.RaiseEggsChanged(CurrentEggs);
    }

    public void ConfirmEggEscaped(bool isBoss = false)
    {
        ConfirmEggsEscaped(1, isBoss);
    }

    public void ConfirmEggsEscaped(int count, bool isBoss = false)
    {
        if (count > 0)
        {
            if (EggsCarriedByEnemies >= count)
                EggsCarriedByEnemies -= count;
            else
                EggsCarriedByEnemies = 0;
        }

        OnEggsChanged?.Invoke(CurrentEggs);
        EventManager.instance.RaiseEggsChanged(CurrentEggs);
        GameAudio.instance.PlayEnemyEscaped();

        if (isBoss || (CurrentEggs <= 0 && EggsCarriedByEnemies <= 0))
        {
            TriggerGameOver();
        }
    }

    public void TriggerGameOver()
    {
        OnGameOver?.Invoke();
        EventManager.instance.RaiseGameOver();
    }
}
