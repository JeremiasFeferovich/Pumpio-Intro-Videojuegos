using System.Collections.Generic;
using UnityEngine;

// Feedback de daño del enemigo: flash rojo (MaterialPropertyBlock), punch de escala y numero flotante.
// Se cuelga del evento EnemyHealth.OnDamaged.
public class EnemyHitFlash : MonoBehaviour
{
    [SerializeField] Color flashColor = Color.red;
    [SerializeField] float flashDuration = 0.15f;
    [SerializeField] Vector3 popupOffset = new Vector3(0f, 1.2f, 0f);

    EnemyHealth health;
    EnemyAnimator animator;
    Renderer[] renderers;
    MaterialPropertyBlock mpb;
    readonly List<int> propIds = new List<int>();
    readonly List<Color> originalColors = new List<Color>();
    int baseColorId;
    int colorId;
    float flashTimer = -1f;

    void Awake()
    {
        health = GetComponent<EnemyHealth>();
        animator = GetComponentInChildren<EnemyAnimator>();
        renderers = GetComponentsInChildren<Renderer>(true);
        mpb = new MaterialPropertyBlock();
        baseColorId = Shader.PropertyToID("_BaseColor");
        colorId = Shader.PropertyToID("_Color");
        foreach (Renderer r in renderers)
        {
            Material m = r != null ? r.sharedMaterial : null;
            if (m != null && m.HasProperty(baseColorId))
            {
                propIds.Add(baseColorId);
                originalColors.Add(m.GetColor(baseColorId));
            }
            else if (m != null && m.HasProperty(colorId))
            {
                propIds.Add(colorId);
                originalColors.Add(m.GetColor(colorId));
            }
            else
            {
                propIds.Add(baseColorId);
                originalColors.Add(Color.white);
            }
        }
    }

    void OnEnable()
    {
        if (health != null)
            health.OnDamaged += HandleDamaged;
    }

    void OnDisable()
    {
        if (health != null)
            health.OnDamaged -= HandleDamaged;
    }

    void HandleDamaged(int amount)
    {
        flashTimer = 0f;
        ApplyColor(1f);
        if (animator != null)
            animator.Punch();
        if (DamagePopupManager.instance != null)
            DamagePopupManager.instance.ShowDamage(transform.position + popupOffset, amount);
    }

    void Update()
    {
        if (flashTimer < 0f)
            return;
        flashTimer += Time.deltaTime;
        float t = flashTimer / flashDuration;
        if (t >= 1f)
        {
            ApplyColor(0f);
            flashTimer = -1f;
            return;
        }
        ApplyColor(1f - t);
    }

    // blend 1 = flashColor pleno, blend 0 = color original.
    void ApplyColor(float blend)
    {
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null)
                continue;
            renderers[i].GetPropertyBlock(mpb);
            mpb.SetColor(propIds[i], Color.Lerp(originalColors[i], flashColor, blend));
            renderers[i].SetPropertyBlock(mpb);
        }
    }
}
