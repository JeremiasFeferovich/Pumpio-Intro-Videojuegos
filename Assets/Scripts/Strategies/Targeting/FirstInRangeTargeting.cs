using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class FirstInRangeTargeting : ITargetingStrategy
{
    public Transform SelectTarget(Vector3 towerPosition, IList<Transform> enemiesInRange)
    {
        if (enemiesInRange == null || enemiesInRange.Count == 0)
            return null;
        return enemiesInRange
            .OrderByDescending(enemy =>
            {
                EnemyMovement movement = enemy.GetComponent<EnemyMovement>();
                return movement != null ? movement.pathProgress01 : 0f;
            })
            .FirstOrDefault();
    }
}
