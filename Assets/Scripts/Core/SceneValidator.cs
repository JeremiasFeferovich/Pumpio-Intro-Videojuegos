using UnityEngine;

public class SceneValidator : MonoBehaviour
{
    void Start()
    {
        ValidateCoreManagers();
        ValidateEnemies();
        ValidateTowers();
    }

    void ValidateCoreManagers()
    {
        if (CurrencyManager.instance == null)
            Debug.LogWarning("SceneValidator: falta CurrencyManager en escena.");

        if (EggManager.instance == null)
            Debug.LogWarning("SceneValidator: falta EggManager en escena.");

        if (Object.FindFirstObjectByType<WaveManager>() == null)
            Debug.LogWarning("SceneValidator: falta WaveManager en escena.");
    }

    void ValidateEnemies()
    {
        EnemyMovement[] enemies = Object.FindObjectsByType<EnemyMovement>(FindObjectsSortMode.None);
        foreach (EnemyMovement enemy in enemies)
        {
            if (enemy.GetComponent<EnemyHealth>() == null)
                Debug.LogWarning("SceneValidator: enemigo sin EnemyHealth -> " + enemy.name);
        }
    }

    void ValidateTowers()
    {
        TowerShoot[] towers = Object.FindObjectsByType<TowerShoot>(FindObjectsSortMode.None);
        foreach (TowerShoot tower in towers)
        {
            if (tower.bulletPrefab == null)
                Debug.LogWarning("SceneValidator: TowerShoot sin bulletPrefab -> " + tower.name);

            if (tower.firePoint == null)
                Debug.LogWarning("SceneValidator: TowerShoot sin firePoint -> " + tower.name);
        }
    }
}
