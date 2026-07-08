using System.Collections.Generic;
using UnityEngine;

public class StatsManager : Singleton<StatsManager>
{
    protected override bool PersistAcrossScenes => true;

    public bool IsVictory { get; set; }

    private Dictionary<string, int> towerDamage = new Dictionary<string, int>();

    public void ResetStats()
    {
        towerDamage.Clear();
        IsVictory = false;
    }

    public void AddDamage(string towerId, int damage)
    {
        if (string.IsNullOrEmpty(towerId)) towerId = "Unknown";
        if (towerDamage.ContainsKey(towerId))
            towerDamage[towerId] += damage;
        else
            towerDamage[towerId] = damage;
    }

    public Dictionary<string, int> GetTowerDamage() => new Dictionary<string, int>(towerDamage);
}
