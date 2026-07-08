using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(TowerShoot))]
[RequireComponent(typeof(TowerTargeting))]
public class TowerUpgrade : MonoBehaviour
{
    public static event Action<TowerUpgrade> OnUpgradeChoiceStarted;
    public static event Action OnUpgradeChoiceEnded;

    [Header("Sistema por caracteristicas (teclas numericas)")]
    public List<TowerStatUpgradeTrack> tracks = new List<TowerStatUpgradeTrack>();
    [Header("Especial: lanzamiento doble")]
    public bool enableSpecialDoubleShot = true;
    public int specialUnlockKey = 5;
    public int specialUnlockRequiredLevel = 3; // Requiere que todas las caracteristicas normales lleguen a este nivel
    public int specialUnlockCost = 450;
    public float specialDoubleShotSeparation = 0.35f;
    public bool specialDoubleShotSymmetric = true;

    public int GetTotalUpgradesPurchased()
    {
        int total = 0;
        if (tracks != null)
        {
            for (int i = 0; i < tracks.Count; i++)
            {
                if (tracks[i] != null)
                    total += tracks[i].currentLevel;
            }
        }
        return total;
    }

    public bool CanUpgrade
    {
        get
        {
            if (tracks == null || tracks.Count == 0)
                return false;

            if (GetTotalUpgradesPurchased() >= 5)
                return false;

            if (CanPurchaseSpecialDoubleShot())
                return true;

            for (int i = 0; i < tracks.Count; i++)
            {
                TowerStatUpgradeTrack t = tracks[i];
                if (t != null && t.CanUpgrade)
                    return true;
            }

            return false;
        }
    }

    TowerShoot towerShoot;
    TowerTargeting towerTargeting;

    static TowerUpgrade activeChoiceTower;
    bool choicePending;
    bool specialDoubleShotPurchased;

    public static bool IsChoicePending => activeChoiceTower != null && activeChoiceTower.choicePending;

    void Awake()
    {
        towerShoot = GetComponent<TowerShoot>();
        towerTargeting = GetComponent<TowerTargeting>();
    }

    void Update()
    {
        if (!choicePending)
            return;

        if (activeChoiceTower != this)
            return;

        int pressedNumber = InputHelper.GetPressedDigit();
        if (pressedNumber < 1)
            return;

        TryApplyTrackByKey(pressedNumber);
    }

    public bool BeginUpgradeChoice()
    {
        if (!CanUpgrade)
            return false;

        if (activeChoiceTower != null && activeChoiceTower != this)
            return false;

        activeChoiceTower = this;
        choicePending = true;

        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.Append("Upgrade por caracteristica (presiona numero): ");

        bool hasAtLeastOne = false;
        for (int i = 0; i < tracks.Count; i++)
        {
            TowerStatUpgradeTrack t = tracks[i];
            if (t == null || !t.CanUpgrade)
                continue;

            hasAtLeastOne = true;
            sb.Append($"[{t.keyNumber}] {t.displayName} Lv {t.currentLevel}/{t.maxLevel} (costo {t.GetNextCost()})  ");
        }

        if (CanPurchaseSpecialDoubleShot())
        {
            hasAtLeastOne = true;
            sb.Append($"[{specialUnlockKey}] Especial DobleDisparo (costo {specialUnlockCost})  ");
        }

        if (!hasAtLeastOne)
        {
            choicePending = false;
            activeChoiceTower = null;
            return false;
        }

        OnUpgradeChoiceStarted?.Invoke(this);

        return true;
    }

    public List<TowerStatUpgradeTrack> GetAvailableTracks()
    {
        var available = new List<TowerStatUpgradeTrack>();
        if (tracks == null) return available;
        for (int i = 0; i < tracks.Count; i++)
            if (tracks[i] != null && tracks[i].CanUpgrade)
                available.Add(tracks[i]);
        return available;
    }

    public bool HasSpecialAvailable() => CanPurchaseSpecialDoubleShot();

    public void ApplyTrackFromUI(TowerStatUpgradeTrack track)
    {
        if (!choicePending || activeChoiceTower != this || track == null) return;
        CurrencyManager currencyManager = CurrencyManager.instance;
        if (currencyManager == null) return;
        if (!currencyManager.SpendCoins(track.GetNextCost())) return;
        ApplyTrack(track);
    }

    public void ApplySpecialFromUI()
    {
        if (!choicePending || activeChoiceTower != this) return;
        TryPurchaseSpecialDoubleShot();
    }

    public void CancelChoice()
    {
        if (!choicePending || activeChoiceTower != this) return;
        choicePending = false;
        activeChoiceTower = null;
        OnUpgradeChoiceEnded?.Invoke();
    }

    bool TryApplyTrackByKey(int keyNumber)
    {
        if (!choicePending)
            return false;

        if (activeChoiceTower != this)
            return false;

        if (keyNumber == specialUnlockKey && CanPurchaseSpecialDoubleShot())
            return TryPurchaseSpecialDoubleShot();

        TowerStatUpgradeTrack selectedTrack = null;
        for (int i = 0; i < tracks.Count; i++)
        {
            TowerStatUpgradeTrack t = tracks[i];
            if (t == null)
                continue;

            if (t.keyNumber == keyNumber)
            {
                selectedTrack = t;
                break;
            }
        }

        if (selectedTrack == null)
            return false;

        if (!selectedTrack.CanUpgrade)
            return false;

        CurrencyManager currencyManager = CurrencyManager.instance;
        if (currencyManager == null)
        {
            Debug.LogWarning("TowerUpgrade: falta CurrencyManager en escena.");
            return false;
        }

        int cost = selectedTrack.GetNextCost();
        if (!currencyManager.SpendCoins(cost))
        {
            Debug.LogWarning($"TowerUpgrade: monedas insuficientes para '{selectedTrack.displayName}' (costo {cost}).");
            return false;
        }

        ApplyTrack(selectedTrack);

        return true;
    }

    void ApplyTrack(TowerStatUpgradeTrack track)
    {
        if (track == null)
            return;

        if (towerShoot != null)
        {
            towerShoot.damage += track.damageDeltaPerLevel;
            towerShoot.fireRate += track.fireRateDeltaPerLevel;
            towerShoot.projectileSpeed += track.projectileSpeedDeltaPerLevel;

            if (track.enableAoE)
                towerShoot.aoeOnHitEnabled = true;

            if (track.aoeRadiusDeltaPerLevel != 0f)
                towerShoot.aoeRadius += track.aoeRadiusDeltaPerLevel;

            if (track.enableDoubleShot)
            {
                towerShoot.doubleShotEnabled = true;
                towerShoot.doubleShotSymmetric = track.doubleShotSymmetric;
            }

            if (track.doubleShotSeparationDeltaPerLevel != 0f)
                towerShoot.doubleShotSeparation += track.doubleShotSeparationDeltaPerLevel;
        }

        if (towerTargeting != null && track.rangeRadiusDeltaPerLevel != 0f)
        {
            if (towerTargeting.rangeCollider != null)
            {
                towerTargeting.SetRange(towerTargeting.rangeCollider.radius + track.rangeRadiusDeltaPerLevel);
            }
        }

        track.currentLevel++;

        choicePending = false;
        activeChoiceTower = null;

        OnUpgradeChoiceEnded?.Invoke();
    }

    bool TryPurchaseSpecialDoubleShot()
    {
        CurrencyManager currencyManager = CurrencyManager.instance;
        if (currencyManager == null)
        {
            Debug.LogWarning("TowerUpgrade: falta CurrencyManager en escena.");
            return false;
        }

        if (!currencyManager.SpendCoins(specialUnlockCost))
        {
            Debug.LogWarning($"TowerUpgrade: monedas insuficientes para especial DobleDisparo (costo {specialUnlockCost}).");
            return false;
        }

        if (towerShoot != null)
        {
            towerShoot.doubleShotEnabled = true;
            towerShoot.doubleShotSymmetric = specialDoubleShotSymmetric;
            towerShoot.doubleShotSeparation = specialDoubleShotSeparation;
        }

        specialDoubleShotPurchased = true;
        choicePending = false;
        activeChoiceTower = null;

        OnUpgradeChoiceEnded?.Invoke();
        return true;
    }

    bool CanPurchaseSpecialDoubleShot()
    {
        if (!enableSpecialDoubleShot || specialDoubleShotPurchased)
            return false;

        if (tracks == null || tracks.Count == 0)
            return false;

        for (int i = 0; i < tracks.Count; i++)
        {
            TowerStatUpgradeTrack t = tracks[i];
            if (t == null)
                continue;

            if (t.currentLevel < specialUnlockRequiredLevel)
                return false;
        }

        return true;
    }

}

[System.Serializable]
public class TowerStatUpgradeTrack
{
    public string displayName = "Mejora";
    [Range(1, 9)]
    public int keyNumber = 1;

    public int maxLevel = 10;
    [HideInInspector] public int currentLevel;

    [Header("Costo")]
    public int baseCost = 50;
    public int costIncreasePerLevel = 25;
    public float costMultiplierPerLevel = 1f; // 1 = lineal. >1 escala exponencial suave.

    [Header("Stats por nivel")]
    public int damageDeltaPerLevel = 0;
    public float fireRateDeltaPerLevel = 0f;
    public float projectileSpeedDeltaPerLevel = 0f;
    public float rangeRadiusDeltaPerLevel = 0f;

    [Header("Especiales por nivel")]
    public bool enableAoE;
    public float aoeRadiusDeltaPerLevel = 0f;
    public bool enableDoubleShot;
    public float doubleShotSeparationDeltaPerLevel = 0f;
    public bool doubleShotSymmetric = true;

    public bool CanUpgrade => currentLevel < maxLevel;

    public int GetNextCost()
    {
        float linear = baseCost + (costIncreasePerLevel * currentLevel);
        if (Mathf.Approximately(costMultiplierPerLevel, 1f))
            return Mathf.RoundToInt(linear);

        float multiplier = Mathf.Pow(costMultiplierPerLevel, currentLevel);
        return Mathf.RoundToInt(linear * multiplier);
    }
}
