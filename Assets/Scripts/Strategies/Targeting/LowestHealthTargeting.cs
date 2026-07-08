using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class LowestHealthTargeting : ITargetingStrategy
{
    public Transform SelectTarget(Vector3 towerPosition, IList<Transform> enemiesInRange)
    {
        if (enemiesInRange == null || enemiesInRange.Count == 0)
            return null;
        return enemiesInRange
            .OrderBy(enemy =>
            {
                EnemyHealth health = enemy.GetComponent<EnemyHealth>();
                return health != null ? health.CurrentHealth : int.MaxValue;
            })
            .FirstOrDefault();
    }
}
