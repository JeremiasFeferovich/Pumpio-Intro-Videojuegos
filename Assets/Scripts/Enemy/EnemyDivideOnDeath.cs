using UnityEngine;

// Adjuntá este script a la Araña Gigante. Al morir, instancia spawnCount crías
// (Alacranes) que continúan el camino desde el progreso del padre.
[RequireComponent(typeof(EnemyHealth))]
[RequireComponent(typeof(EnemyMovement))]
public class EnemyDivideOnDeath : MonoBehaviour
{
    [SerializeField] GameObject spawnPrefab;
    [SerializeField] int spawnCountMin = 2;
    [SerializeField] int spawnCountMax = 10;
    [SerializeField] float formationRadius = 1.2f;

    EnemyHealth health;
    EnemyMovement movement;

    void Awake()
    {
        health = GetComponent<EnemyHealth>();
        movement = GetComponent<EnemyMovement>();
    }

    void OnEnable()
    {
        if (health != null)
            health.OnDeath += HandleDeath;
    }

    void OnDisable()
    {
        if (health != null)
            health.OnDeath -= HandleDeath;
    }

    void HandleDeath(EnemyHealth deadEnemy)
    {
        if (spawnPrefab == null)
            return;

        Transform[] waypoints = movement.GetWaypoints();
        if (waypoints == null || waypoints.Length < 2)
            return;

        int waypointIndex = movement.GetWaypointIndex();
        int spawnCount = Random.Range(spawnCountMin, spawnCountMax + 1);

        for (int i = 0; i < spawnCount; i++)
        {
            float angle = 360f / spawnCount * i;
            Vector3 offset = Quaternion.Euler(0f, angle, 0f) * Vector3.forward * formationRadius;
            Vector3 spawnPos = transform.position + offset;
            GameObject child = Instantiate(spawnPrefab, spawnPos, transform.rotation);

            EnemyMovement childMovement = child.GetComponent<EnemyMovement>();
            if (childMovement != null)
                childMovement.InitializePath(waypoints, waypointIndex);

            EnemyInfo info = child.GetOrAdd<EnemyInfo>();
            if (string.IsNullOrEmpty(info.enemyType))
                info.enemyType = spawnPrefab.name;
        }
    }
}
