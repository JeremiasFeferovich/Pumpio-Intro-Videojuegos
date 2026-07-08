using System;
using UnityEngine;

public class CurrencyManager : Singleton<CurrencyManager>
{
    protected override void OnSingletonAwake()
    {
        int initialCoins = startingCoins;
        switch (GameSettings.SelectedDifficulty)
        {
            case Difficulty.Easy:
                initialCoins = 300;
                break;
            case Difficulty.Normal:
                initialCoins = 250;
                break;
            case Difficulty.Hard:
                initialCoins = 180;
                break;
        }
        int levelBonus = GameSettings.SelectedLevel * 50;
        CurrentCoins = initialCoins + levelBonus;
        OnCoinsChanged?.Invoke(CurrentCoins);
    }

    public int startingCoins = 300;

    public int CurrentCoins { get; private set; }

    public event Action<int> OnCoinsChanged;

    public void AddCoins(int amount)
    {
        if (amount <= 0)
            return;

        CurrentCoins += amount;
        OnCoinsChanged?.Invoke(CurrentCoins);
        EventManager.instance.RaiseCoinsChanged(CurrentCoins);
    }

    public bool SpendCoins(int amount)
    {
        if (amount <= 0)
            return false;

        if (CurrentCoins < amount)
            return false;

        CurrentCoins -= amount;
        OnCoinsChanged?.Invoke(CurrentCoins);
        EventManager.instance.RaiseCoinsChanged(CurrentCoins);
        return true;
    }
}
