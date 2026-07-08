using System;
using UnityEngine;

// Adjuntá este script al root del prefab de enemigo.
// No necesita clips en el AnimatorController — todo se hace por código sobre localScale.
// Si hay Animator en el prefab, asegurate de que los estados NO tengan Motion asignado.
public class EnemyAnimator : MonoBehaviour
{
    [SerializeField] float walkBobSpeed   = 8f;
    [SerializeField] float walkBobAmount  = 0.08f;
    [SerializeField] float idlePulseSpeed  = 1.5f;
    [SerializeField] float idlePulseAmount = 0.03f;
    [SerializeField] float deathDuration   = 0.4f;
    [SerializeField] float punchAmount     = 0.15f;
    [SerializeField] float punchDuration   = 0.18f;

    EnemyMovement movement;
    Animator anim;
    static readonly int SpeedHash = Animator.StringToHash("Speed");
    static readonly int DieHash   = Animator.StringToHash("Die");

    Vector3 baseScale;
    float bobTimer;
    float deathTimer;
    float punchTimer = -1f;
    bool isDying;
    Action onDeathComplete;

    void Awake()
    {
        movement  = GetComponent<EnemyMovement>();
        anim      = GetComponentInChildren<Animator>();
        baseScale = transform.localScale;
    }

    void LateUpdate()
    {
        if (isDying)
        {
            deathTimer += Time.deltaTime;
            float t = Mathf.Clamp01(deathTimer / deathDuration);
            transform.localScale = Vector3.Lerp(baseScale, Vector3.zero, t);
            if (t >= 1f)
            {
                onDeathComplete?.Invoke();
                onDeathComplete = null;
            }
            return;
        }

        bool moving = movement != null && !movement.PathCompleted && movement.Speed > 0f;
        if (anim != null)
            anim.SetFloat(SpeedHash, moving ? movement.Speed : 0f);

        bobTimer += Time.deltaTime;

        float punch = 1f;
        if (punchTimer >= 0f)
        {
            punchTimer += Time.deltaTime;
            float p = punchTimer / punchDuration;
            if (p >= 1f)
                punchTimer = -1f;
            else
                punch = 1f + Mathf.Sin(p * Mathf.PI) * punchAmount;
        }

        if (moving)
        {
            float bob = Mathf.Sin(bobTimer * walkBobSpeed) * walkBobAmount;
            transform.localScale = new Vector3(baseScale.x, baseScale.y + bob, baseScale.z) * punch;
        }
        else
        {
            float pulse = 1f + Mathf.Sin(bobTimer * idlePulseSpeed) * idlePulseAmount;
            transform.localScale = baseScale * (pulse * punch);
        }
    }

    // Golpecito de escala al recibir daño (squash & stretch).
    public void Punch()
    {
        if (!isDying)
            punchTimer = 0f;
    }

    // Llamado por EnemyHealth al morir. onComplete destruye el GameObject.
    public void PlayDeath(Action onComplete)
    {
        if (isDying) return;
        isDying = true;
        deathTimer = 0f;
        onDeathComplete = onComplete;
        if (anim != null)
            anim.SetTrigger(DieHash);
    }
}
