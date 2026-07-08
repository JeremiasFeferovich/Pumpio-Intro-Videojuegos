using System.Collections.Generic;
using UnityEngine;

public class TowerTargeting : MonoBehaviour
{
    public TowerTargetingMode targetingMode = TowerTargetingMode.FirstInRange;
    public Transform target;

    public SphereCollider rangeCollider;
    readonly List<Transform> enemiesInRange = new List<Transform>();

    [Header("Priorización")]
    public string prioritizeEnemyPrefabPrefix;

    ITargetingStrategy strategy;
    TowerTargetingMode lastBuiltMode;

    void Awake()
    {
        if (rangeCollider == null)
            rangeCollider = GetComponent<SphereCollider>();
        RebuildStrategy();
    }

    void Start()
    {
        if (string.IsNullOrEmpty(prioritizeEnemyPrefabPrefix))
        {
            if (name.Contains("Shooter"))
            {
                prioritizeEnemyPrefabPrefix = "Enemy_Tejon";
            }
            else if (name.Contains("Bombardero"))
            {
                prioritizeEnemyPrefabPrefix = "Enemy_Arana";
            }
            else if (name.Contains("lanzapiedras") || name.Contains("Lanzapiedras"))
            {
                prioritizeEnemyPrefabPrefix = "Gatito";
            }
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Enemy"))
            return;

        var enemyTransform = other.transform;

        if (!enemiesInRange.Contains(enemyTransform))
            enemiesInRange.Add(enemyTransform);

        if (target == null)
            target = enemyTransform;
    }

    void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Enemy"))
            return;

        var enemyTransform = other.transform;

        if (enemiesInRange.Contains(enemyTransform))
            enemiesInRange.Remove(enemyTransform);

        if (target == enemyTransform)
            target = null;
    }

    void Update()
    {
        enemiesInRange.RemoveAll(t => t == null);
        if (strategy == null || targetingMode != lastBuiltMode)
            RebuildStrategy();

        List<Transform> candidates = GetFilteredEnemies();

        // 2. Control de fijación de objetivo (Target Locking)
        bool keepCurrentTarget = false;
        if (target != null && enemiesInRange.Contains(target))
        {
            // Seguimos la regla de priorización por tipo
            if (string.IsNullOrEmpty(prioritizeEnemyPrefabPrefix))
            {
                keepCurrentTarget = true;
            }
            else
            {
                bool currentMatches = target.name.StartsWith(prioritizeEnemyPrefabPrefix, System.StringComparison.OrdinalIgnoreCase);
                bool hasPriorityCandidates = false;
                for (int i = 0; i < enemiesInRange.Count; i++)
                {
                    if (enemiesInRange[i] != null && enemiesInRange[i].name.StartsWith(prioritizeEnemyPrefabPrefix, System.StringComparison.OrdinalIgnoreCase))
                    {
                        hasPriorityCandidates = true;
                        break;
                    }
                }

                if (currentMatches || !hasPriorityCandidates)
                {
                    keepCurrentTarget = true;
                }
            }
        }

        bool isBombardero = name.Contains("Bombardero");
        bool hasPriorityTargets = false;

        if (isBombardero && !string.IsNullOrEmpty(prioritizeEnemyPrefabPrefix))
        {
            for (int i = 0; i < candidates.Count; i++)
            {
                if (candidates[i] != null && candidates[i].name.StartsWith(prioritizeEnemyPrefabPrefix, System.StringComparison.OrdinalIgnoreCase))
                {
                    hasPriorityTargets = true;
                    break;
                }
            }
        }

        if (isBombardero && !hasPriorityTargets)
        {
            keepCurrentTarget = false;
        }

        if (!keepCurrentTarget)
        {
            if (isBombardero && !hasPriorityTargets)
            {
                target = SelectTargetForBombardero(candidates);
            }
            else
            {
                target = strategy.SelectTarget(transform.position, candidates);
            }
        }
    }

    Transform SelectTargetForBombardero(List<Transform> candidates)
    {
        if (candidates == null || candidates.Count == 0) return null;

        TowerShoot ts = GetComponent<TowerShoot>();
        float radius = ts != null ? ts.aoeRadius : 3.5f;

        Transform bestTarget = null;
        int maxDensity = -1;

        for (int i = 0; i < candidates.Count; i++)
        {
            Transform cand = candidates[i];
            if (cand == null) continue;

            int countInSplash = 0;
            for (int j = 0; j < enemiesInRange.Count; j++)
            {
                Transform other = enemiesInRange[j];
                if (other == null) continue;
                if (Vector3.Distance(cand.position, other.position) <= radius)
                {
                    countInSplash++;
                }
            }

            if (countInSplash > maxDensity)
            {
                maxDensity = countInSplash;
                bestTarget = cand;
            }
        }

        return bestTarget;
    }

    List<Transform> GetFilteredEnemies()
    {
        if (string.IsNullOrEmpty(prioritizeEnemyPrefabPrefix))
            return enemiesInRange;

        List<Transform> prioritized = new List<Transform>();
        for (int i = 0; i < enemiesInRange.Count; i++)
        {
            Transform t = enemiesInRange[i];
            if (t == null) continue;
            if (t.name.StartsWith(prioritizeEnemyPrefabPrefix, System.StringComparison.OrdinalIgnoreCase))
            {
                prioritized.Add(t);
            }
        }

        if (prioritized.Count > 0)
            return prioritized;

        return enemiesInRange;
    }

    public void SetRange(float newRange)
    {
        if (rangeCollider != null)
            rangeCollider.radius = newRange;
    }

    void OnDrawGizmosSelected()
    {
        SphereCollider colliderToDraw = rangeCollider != null ? rangeCollider : GetComponent<SphereCollider>();
        if (colliderToDraw == null)
            return;
 
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, colliderToDraw.radius);
    }

    public void SetStrategy(ITargetingStrategy newStrategy)
    {
        strategy = newStrategy;
    }

    public void SetTargetingMode(TowerTargetingMode mode)
    {
        targetingMode = mode;
        RebuildStrategy();
    }

    void RebuildStrategy()
    {
        strategy = TargetingStrategyFactory.Create(targetingMode);
        lastBuiltMode = targetingMode;
    }
}

public enum TowerTargetingMode
{
    FirstInRange,
    Closest,
    LowestHealth
}