using System.Collections.Generic;
using UnityEngine;

public interface ITargetingStrategy
{
    Transform SelectTarget(Vector3 towerPosition, IList<Transform> enemiesInRange);
}
