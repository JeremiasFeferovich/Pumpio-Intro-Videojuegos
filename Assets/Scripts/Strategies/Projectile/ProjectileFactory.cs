using UnityEngine;

// Factory Pattern: centraliza la creación de proyectiles (familia IProjectile: Projectile, BallisticStoneProjectile).
// Instancia el prefab, obtiene el IProjectile y lo inicializa de forma polimórfica vía Launch.
public static class ProjectileFactory
{
    public static IProjectile Spawn(GameObject prefab, Vector3 spawnPosition, ProjectileLaunchContext ctx)
    {
        if (prefab == null)
        {
            Debug.LogError("ProjectileFactory: prefab nulo.");
            return null;
        }
        GameObject projectileGo = Object.Instantiate(prefab, spawnPosition, Quaternion.identity);
        IProjectile projectile = projectileGo.GetComponent<IProjectile>();
        if (projectile == null)
        {
            Debug.LogError("ProjectileFactory: el prefab no tiene componente IProjectile.");
            Object.Destroy(projectileGo);
            return null;
        }
        projectile.Launch(ctx);
        return projectile;
    }
}
