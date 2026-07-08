using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class ClosestTargeting : ITargetingStrategy
{
    public Transform SelectTarget(Vector3 towerPosition, IList<Transform> enemiesInRange)
    {
        if (enemiesInRange == null || enemiesInRange.Count == 0)
            return null;
        return enemiesInRange
            .OrderBy(enemy => Vector3.Distance(towerPosition, enemy.position))
            .FirstOrDefault();
    }
}
