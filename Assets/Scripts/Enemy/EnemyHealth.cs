using System;
using UnityEngine;

public class EnemyHealth : MonoBehaviour, IDamageable
{
    [SerializeField] private EnemyStats _stats;

    int _runtimeMaxHealth = -1;
    int _runtimeReward = -1;

    public int CurrentHealth { get; private set; }
    public int MaxHealth => _runtimeMaxHealth >= 0 ? _runtimeMaxHealth : (_stats != null ? _stats.MaxHealth : 0);
    int RewardOnDeath => _runtimeReward >= 0 ? _runtimeReward : (_stats != null ? _stats.RewardOnDeath : 0);

    public event Action<EnemyHealth> OnDeath;
    public event Action<int> OnDamaged;

    bool isDead;

    void Awake()
    {
        if (_stats == null)
        {
            Debug.LogError($"EnemyHealth: falta asignar _stats (EnemyStats SO) en {name}.");
            return;
        }
        CurrentHealth = MaxHealth;
    }

    public void ConfigureRuntime(int maxHealth, int rewardOnDeath)
    {
        _runtimeMaxHealth = Mathf.Max(1, maxHealth);
        _runtimeReward = Mathf.Max(0, rewardOnDeath);
        CurrentHealth = _runtimeMaxHealth;
    }

    public void TakeDamage(int amount)
    {
        if (isDead || amount <= 0)
            return;

        CurrentHealth -= amount;

        OnDamaged?.Invoke(amount);

        if (CurrentHealth <= 0)
            Die();
    }

    void Die()
    {
        if (isDead)
            return;

        isDead = true;

        EnemyCarryEgg eggCarrier = GetComponent<EnemyCarryEgg>();
        if (eggCarrier != null)
            eggCarrier.OnEnemyDied();

        CurrencyManager currencyManager = CurrencyManager.instance;
        if (currencyManager != null)
            currencyManager.AddCoins(RewardOnDeath);

        if (ParticleManager.instance != null)
            ParticleManager.instance.PlayEnemyDeath(transform.position);

        OnDeath?.Invoke(this);

        EnemyAnimator enemyAnimator = GetComponentInChildren<EnemyAnimator>();
        if (enemyAnimator != null)
            enemyAnimator.PlayDeath(() => Destroy(gameObject));
        else
            Destroy(gameObject);
    }
}
