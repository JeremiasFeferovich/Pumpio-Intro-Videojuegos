using UnityEngine;

public class TowerShoot : MonoBehaviour
{
    [SerializeField] private TowerStats _stats;
    TowerTargeting targeting;
    TowerAnimator towerAnimator;

    public Transform firePoint;

    [HideInInspector] public GameObject bulletPrefab;
    [HideInInspector] public int damage = 1;
    [HideInInspector] public float projectileSpeed = 10f;
    [HideInInspector] public float fireRate = 1f;
    float fireCountdown = 0f;

    [Header("Aim Rotation")]
    public bool rotateTowardsTarget = true;
    public float rotationSpeed = 8f;
    public bool lockYRotation = true;

    [Header("Double Shot")]
    [HideInInspector] public bool doubleShotEnabled;
    [HideInInspector] public float doubleShotSeparation = 0.3f;
    [HideInInspector] public bool doubleShotSymmetric = true;

    [Header("AoE On Hit")]
    [HideInInspector] public bool aoeOnHitEnabled;
    [HideInInspector] public float aoeRadius = 2f;

    Vector3 lastTargetPos;
    Vector3 targetVelocity;
    Transform lastTargetTransform;

    void Awake()
    {
        if (_stats == null)
        {
            Debug.LogError($"TowerShoot: falta asignar _stats (TowerStats SO) en {name}.");
            return;
        }
        bulletPrefab = _stats.BulletPrefab;
        damage = _stats.Damage;
        fireRate = _stats.FireRate;
        projectileSpeed = _stats.ProjectileSpeed;
        doubleShotEnabled = _stats.DoubleShotEnabled;
        doubleShotSeparation = _stats.DoubleShotSeparation;
        doubleShotSymmetric = _stats.DoubleShotSymmetric;
        aoeOnHitEnabled = _stats.AoeOnHitEnabled;
        aoeRadius = _stats.AoeRadius;
    }

    void Start()
    {
        targeting = GetComponent<TowerTargeting>();
        towerAnimator = GetComponentInChildren<TowerAnimator>();
    }

    void Update()
    {
        if (fireRate <= 0f)
            return;

        if (targeting == null || targeting.target == null)
            return;

        EstimateTargetVelocity();

        RotateTowardsCurrentTarget();

        if (fireCountdown <= 0f)
        {
            Shoot();
            fireCountdown = 1f / fireRate;
        }

        fireCountdown -= Time.deltaTime;
    }

    void EstimateTargetVelocity()
    {
        if (targeting == null || targeting.target == null)
            return;

        if (lastTargetTransform != targeting.target)
        {
            lastTargetTransform = targeting.target;
            lastTargetPos = targeting.target.position;
            targetVelocity = Vector3.zero;
            return;
        }

        float dt = Time.deltaTime;
        if (dt <= 0.0001f)
            return;

        Vector3 currentPos = targeting.target.position;
        targetVelocity = (currentPos - lastTargetPos) / dt;
        lastTargetPos = currentPos;
    }

    void Shoot()
    {
        if (bulletPrefab == null || firePoint == null)
        {
            Debug.LogError("TowerShoot: bulletPrefab o firePoint no están asignados en el Inspector.");
            return;
        }

        GameAudio.instance.PlayTowerShoot();
        if (towerAnimator != null)
            towerAnimator.TriggerShoot();

        Vector3 center = firePoint.position;
        Vector3 right = transform.right;

        if (doubleShotEnabled)
        {
            if (doubleShotSymmetric)
            {
                SpawnProjectile(center - right * doubleShotSeparation);
                SpawnProjectile(center + right * doubleShotSeparation);
            }
            else
            {
                SpawnProjectile(center);
                SpawnProjectile(center + right * doubleShotSeparation);
            }
        }
        else
        {
            SpawnProjectile(center);
        }
    }

    void SpawnProjectile(Vector3 spawnPosition)
    {
        if (targeting == null || targeting.target == null)
        {
            Debug.LogError("TowerShoot: targeting o targeting.target es null al disparar.");
            return;
        }

        TowerInfo towerInfo = GetComponent<TowerInfo>();
        ProjectileLaunchContext ctx = new ProjectileLaunchContext
        {
            target = targeting.target,
            damage = damage,
            towerId = towerInfo != null ? towerInfo.towerId : "Unknown",
            projectileSpeed = projectileSpeed,
            aoeOnHitEnabled = aoeOnHitEnabled,
            aoeRadius = aoeRadius,
            targetVelocity = targetVelocity,
            launchPosition = firePoint.position,
        };
        ProjectileFactory.Spawn(bulletPrefab, spawnPosition, ctx);
    }

    void RotateTowardsCurrentTarget()
    {
        if (!rotateTowardsTarget || targeting == null || targeting.target == null)
            return;

        Vector3 toTarget = targeting.target.position - transform.position;
        if (lockYRotation)
            toTarget.y = 0f;

        if (toTarget.sqrMagnitude <= 0.0001f)
            return;

        Quaternion targetRotation = Quaternion.LookRotation(toTarget.normalized, Vector3.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
    }
}