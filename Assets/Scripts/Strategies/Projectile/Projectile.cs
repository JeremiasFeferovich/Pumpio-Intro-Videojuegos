using UnityEngine;

public class Projectile : MonoBehaviour, IProjectile
{
    public Transform target;
    public float speed = 10f;
    public int damage = 1;
    public string towerId;

    [Header("AoE On Hit")]
    public bool aoeOnHitEnabled;
    public float aoeRadius = 2f;

    public void Launch(ProjectileLaunchContext ctx)
    {
        target = ctx.target;
        damage = ctx.damage;
        towerId = ctx.towerId;
        speed = ctx.projectileSpeed;
        aoeOnHitEnabled = ctx.aoeOnHitEnabled;
        aoeRadius = ctx.aoeRadius;
    }

    void Update()
    {
        if (target == null)
        {
            Destroy(gameObject);
            return;
        }

        transform.position = Vector3.MoveTowards(
            transform.position,
            target.position,
            speed * Time.deltaTime
        );
    }

    void OnTriggerEnter(Collider other)
    {
        if (target == null)
            return;

        EnemyHealth directEnemyHealth = other.GetComponentInParent<EnemyHealth>();
        EnemyHealth aimHealth = target.GetComponentInParent<EnemyHealth>();
        if (directEnemyHealth == null || aimHealth == null || directEnemyHealth != aimHealth)
            return;

        EventQueueManager queue = EventQueueManager.instance;
        if (queue != null)
            queue.Enqueue(new CmdApplyDamage(directEnemyHealth, damage));
        if (GameAudio.instance != null)
            GameAudio.instance.PlayBulletHitEnemy();
        if (StatsManager.instance != null)
            StatsManager.instance.AddDamage(towerId, damage);
        if (ParticleManager.instance != null)
            ParticleManager.instance.PlayImpact(transform.position);

        if (aoeOnHitEnabled && aoeRadius > 0f)
        {
            Collider[] hits = Physics.OverlapSphere(transform.position, aoeRadius);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider hitCol = hits[i];
                if (hitCol == null)
                    continue;

                EnemyHealth aoeEnemyHealth = hitCol.GetComponentInParent<EnemyHealth>();
                if (aoeEnemyHealth == null || aoeEnemyHealth == directEnemyHealth)
                    continue;

                if (queue != null)
                    queue.Enqueue(new CmdApplyDamage(aoeEnemyHealth, damage));
                if (StatsManager.instance != null)
                    StatsManager.instance.AddDamage(towerId, damage);
            }
        }

        Destroy(gameObject);
    }
}