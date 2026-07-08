using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Bomba de mortero: se lanza una vez (sin homing) en un arco alto bajo la gravedad y al caer
/// detona en área dañando a todos los enemigos dentro del radio.
/// </summary>
public class BallisticStoneProjectile : MonoBehaviour, IProjectile
{
    public int damage = 1;
    public float aoeRadius = 2f;
    public float gravityScale = 1f;
    public float maxFlightTime = 6f;
    public float minFlightTime = 0.15f;
    public int timeSearchSteps = 25;
    public float hitDistance = 0.25f;
    // Cap de cuanto se predice la posicion futura del objetivo (evita extrapolar de mas en arcos largos).
    public float maxLeadSeconds = 0.6f;

    [Header("Arco de mortero")]
    public float mortarPitchDegrees = 52f;   // Inclinación de lanzamiento objetivo (arco alto pero preciso).
    public float maxLaunchPitchDegrees = 72f; // Tope de inclinación permitida.

    Transform target;
    Vector3 predictedTargetPosition;
    string towerId;

    Rigidbody rb;
    bool initialized;
    bool detonated;
    float timer;
    Vector3 prevPos;

    public void Launch(ProjectileLaunchContext ctx)
    {
        towerId = ctx.towerId;
        aoeRadius = ctx.aoeRadius;
        Init(ctx.target, ctx.damage, ctx.targetVelocity, ctx.launchPosition);
    }

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    void Init(Transform targetTransform, int projectileDamage, Vector3 targetVelocity, Vector3 launchPosition)
    {
        target = targetTransform;
        damage = projectileDamage;

        if (rb == null)
            rb = GetComponent<Rigidbody>();

        if (rb == null)
        {
            Debug.LogError("BallisticStoneProjectile: falta Rigidbody en el bullet.");
            Destroy(gameObject);
            return;
        }

        // Búsqueda por tiempos: para cada tiempo de vuelo t calculamos la v0 que llega al punto
        // predicho bajo gravedad, y elegimos la que da una inclinación cercana al arco de mortero.
        Vector3 g = Physics.gravity * gravityScale;

        float bestTime = minFlightTime;
        float bestErr = float.MaxValue;
        Vector3 bestV0 = Vector3.zero;
        Vector3 bestPredicted = target.position;

        float minT = Mathf.Max(minFlightTime, 0.05f);
        float maxT = Mathf.Max(minT + 0.01f, maxFlightTime);
        int steps = Mathf.Max(5, timeSearchSteps);

        for (int i = 0; i < steps; i++)
        {
            float t = Mathf.Lerp(minT, maxT, i / (float)(steps - 1));
            if (t <= 0.0001f)
                continue;

            Vector3 predicted = target.position + (targetVelocity * Mathf.Min(t, maxLeadSeconds));

            Vector3 candidateV0 = (predicted - launchPosition - 0.5f * g * t * t) / t;
            if (float.IsNaN(candidateV0.x) || float.IsNaN(candidateV0.y) || float.IsNaN(candidateV0.z))
                continue;

            float horizMag = new Vector3(candidateV0.x, 0f, candidateV0.z).magnitude;
            if (horizMag < 0.0001f)
                continue; // tiro casi vertical, no sirve

            float pitchDeg = Mathf.Abs(Mathf.Atan2(candidateV0.y, horizMag) * Mathf.Rad2Deg);
            if (pitchDeg > maxLaunchPitchDegrees)
                continue;

            float score = Mathf.Abs(pitchDeg - mortarPitchDegrees);
            if (score < bestErr)
            {
                bestErr = score;
                bestTime = t;
                bestV0 = candidateV0;
                bestPredicted = predicted;
            }
        }

        predictedTargetPosition = bestPredicted;
        Vector3 v0 = bestV0;

        rb.isKinematic = false;
        rb.useGravity = true;
        rb.linearVelocity = v0;

        if (v0.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.LookRotation(v0.normalized, Vector3.up);

        initialized = true;
        timer = 0f;
        prevPos = transform.position;
    }

    void Update()
    {
        if (!initialized || detonated)
            return;

        timer += Time.deltaTime;

        // Detección de impacto por RAYCAST: barre el segmento recorrido este frame.
        // Evita el "tunneling" del proyectil rápido y da el punto exacto de impacto (suelo o enemigo).
        Vector3 cur = transform.position;
        Vector3 seg = cur - prevPos;
        float segLen = seg.magnitude;
        if (segLen > 0.0001f)
        {
            RaycastHit[] hits = Physics.RaycastAll(prevPos, seg / segLen, segLen, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
            float bestDist = float.MaxValue;
            bool found = false;
            Vector3 impactPoint = cur;
            for (int i = 0; i < hits.Length; i++)
            {
                Collider c = hits[i].collider;
                if (c == null)
                    continue;
                if (c.GetComponentInParent<BallisticStoneProjectile>() == this)
                    continue; // ignorar el collider de la propia bomba
                bool isEnemy = c.GetComponentInParent<EnemyHealth>() != null;
                bool isSolid = !c.isTrigger; // suelo / obstaculos
                if (!isEnemy && !isSolid)
                    continue; // ignorar triggers de rango de torres, etc.
                if (hits[i].distance < bestDist)
                {
                    bestDist = hits[i].distance;
                    impactPoint = hits[i].point;
                    found = true;
                }
            }
            if (found)
            {
                transform.position = impactPoint;
                Detonate();
                return;
            }
        }
        prevPos = cur;

        // Backstops por si el raycast no encontró collider (llegó al punto predicho o se acabó el vuelo).
        if ((predictedTargetPosition - cur).sqrMagnitude <= hitDistance * hitDistance)
        {
            Detonate();
            return;
        }
        if (timer >= maxFlightTime)
            Detonate();
    }

    // Detona en la posición actual: daña a TODOS los enemigos dentro del radio de AoE.
    void Detonate()
    {
        if (detonated)
            return;
        detonated = true;

        Collider[] hits = Physics.OverlapSphere(transform.position, aoeRadius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
        HashSet<EnemyHealth> damaged = new HashSet<EnemyHealth>();
        foreach (Collider col in hits)
        {
            if (col == null)
                continue;
            EnemyHealth eh = col.GetComponentInParent<EnemyHealth>();
            if (eh == null || damaged.Contains(eh))
                continue;
            damaged.Add(eh);
            if (EventQueueManager.instance != null)
                EventQueueManager.instance.Enqueue(new CmdApplyDamage(eh, damage));
            if (StatsManager.instance != null)
                StatsManager.instance.AddDamage(towerId, damage);
        }
        if (damaged.Count > 0 && GameAudio.instance != null)
            GameAudio.instance.PlayBulletHitEnemy();
        if (ParticleManager.instance != null)
            ParticleManager.instance.PlayExplosion(transform.position, aoeRadius);

        Destroy(gameObject);
    }
}
