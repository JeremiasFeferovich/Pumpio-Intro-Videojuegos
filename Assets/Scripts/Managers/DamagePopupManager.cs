using UnityEngine;

// Singleton (patron ParticleManager) que spawnea numeros de daño flotantes.
public class DamagePopupManager : Singleton<DamagePopupManager>
{
    [SerializeField] private DamagePopup popupPrefab;

    public void ShowDamage(Vector3 position, int amount)
    {
        if (popupPrefab == null || amount <= 0)
            return;
        Vector3 jitter = new Vector3(Random.Range(-0.4f, 0.4f), 0f, 0f);
        DamagePopup popup = Instantiate(popupPrefab, position + jitter, Quaternion.identity);
        popup.Set(amount);
    }
}
