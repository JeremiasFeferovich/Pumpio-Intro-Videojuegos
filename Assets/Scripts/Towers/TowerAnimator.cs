using UnityEngine;

// Adjuntá este script al root del prefab de torre.
// No necesita clips en el AnimatorController — todo se hace por código sobre localScale.
// Si hay Animator en el prefab, asegurate de que los estados NO tengan Motion asignado.
public class TowerAnimator : MonoBehaviour
{
    [SerializeField] float idlePulseSpeed    = 1.2f;
    [SerializeField] float idlePulseAmount   = 0.015f;
    [SerializeField] float shootPunchScale   = 1.15f;
    [SerializeField] float shootPunchDuration  = 0.1f;
    [SerializeField] float shootReturnDuration = 0.15f;

    Animator anim;
    static readonly int ShootHash = Animator.StringToHash("Shoot");

    Vector3 baseScale;
    float idleTimer;
    float shootTimer = -1f;

    void Awake()
    {
        anim      = GetComponentInChildren<Animator>();
        baseScale = transform.localScale;
    }

    void LateUpdate()
    {
        idleTimer += Time.deltaTime;

        if (shootTimer >= 0f)
        {
            shootTimer += Time.deltaTime;
            float total = shootPunchDuration + shootReturnDuration;

            float s;
            if (shootTimer < shootPunchDuration)
                s = Mathf.Lerp(1f, shootPunchScale, shootTimer / shootPunchDuration);
            else if (shootTimer < total)
                s = Mathf.Lerp(shootPunchScale, 1f, (shootTimer - shootPunchDuration) / shootReturnDuration);
            else
            {
                s = 1f;
                shootTimer = -1f;
            }

            transform.localScale = baseScale * s;
            return;
        }

        float pulse = 1f + Mathf.Sin(idleTimer * idlePulseSpeed) * idlePulseAmount;
        transform.localScale = baseScale * pulse;
    }

    public void TriggerShoot()
    {
        shootTimer = 0f;
        if (anim != null)
            anim.SetTrigger(ShootHash);
    }
}
