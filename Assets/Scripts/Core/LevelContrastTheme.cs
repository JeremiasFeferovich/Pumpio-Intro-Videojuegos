using UnityEngine;

/// <summary>
/// Si está presente en una escena, sobreescribe los colores de los elementos de UI/feedback
/// que de otro modo tienen poco contraste sobre fondos claros (ej: nivel nevado): grilla de
/// construcción, preview de torre y números de daño. Lo consultan PlacementGridVisualizer,
/// TowerPlacementGhost y DamagePopup. Defaults pensados para fondo claro (nieve).
/// </summary>
public class LevelContrastTheme : MonoBehaviour
{
    public static LevelContrastTheme Active { get; private set; }

    [Header("Grilla de construcción")]
    public bool overrideGrid = true;
    public Color gridLineColor = new Color(0.10f, 0.28f, 0.42f, 0.95f);
    public Color buildZoneTint = new Color(0.12f, 0.28f, 0.42f, 0.25f);

    [Header("Preview de torre (ghost)")]
    public bool overrideGhost = true;
    public Color ghostValidTint = new Color(0.13f, 0.50f, 0.28f, 0.95f);
    public Color ghostInvalidTint = new Color(0.80f, 0.13f, 0.13f, 0.95f);
    public Color rangeValidTint = new Color(0.12f, 0.45f, 0.25f, 0.32f);
    public Color rangeInvalidTint = new Color(0.72f, 0.18f, 0.18f, 0.32f);

    [Header("Números de daño")]
    public bool overrideDamage = true;
    public Color damageTextColor = new Color(0.55f, 0.06f, 0.06f, 1f);

    void Awake() { Active = this; }

    void OnDestroy() { if (Active == this) Active = null; }

    public static LevelContrastTheme Resolve()
    {
        if (Active != null)
            return Active;
        return FindFirstObjectByType<LevelContrastTheme>();
    }
}
