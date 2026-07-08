using UnityEngine;

public class ParticleManager : Singleton<ParticleManager>
{
    [SerializeField] private ParticleSystem impactPrefab;
    [SerializeField] private ParticleSystem burstPrefab;

    public void PlayImpact(Vector3 position)
    {
        SpawnAndAutoDestroy(impactPrefab, position);
    }

    public void PlayEnemyDeath(Vector3 position)
    {
        SpawnAndAutoDestroy(burstPrefab, position);
    }

    // Explosion escalada al radio de AoE: hace visible el area de daño.
    public void PlayExplosion(Vector3 position, float radius)
    {
        ParticleSystem ps = SpawnAndAutoDestroy(burstPrefab, position);
        if (ps == null) return;
        ps.transform.localScale = Vector3.one * Mathf.Max(0.5f, radius);
        // Tinte naranja para que lea como explosion (reusa el material existente).
        ParticleSystem.MainModule main = ps.main;
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.5f, 0.12f));
    }

    // Instancia el sistema de partículas y lo destruye solo cuando termina de reproducirse.
    ParticleSystem SpawnAndAutoDestroy(ParticleSystem prefab, Vector3 position)
    {
        if (prefab == null) return null;
        ParticleSystem ps = Instantiate(prefab, position, Quaternion.identity);
        Destroy(ps.gameObject, ps.main.duration + ps.main.startLifetime.constantMax);
        return ps;
    }
}
