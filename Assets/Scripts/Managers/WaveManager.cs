using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WaveManager : MonoBehaviour
{
    public Transform spawnPoint;
    public float timeBetweenWaves = 3f;

    [Header("Pool de enemigos")]
    [Tooltip("Enemigos disponibles para generar oleadas. minLevel filtra por GameSettings.SelectedLevel (0 = nivel 1). weightStart/weightEnd interpolan el peso relativo de aparición a lo largo de la dificultad (oleada inicial -> final).")]
    public List<EnemyPoolEntry> enemyPool = new List<EnemyPoolEntry>();

    [Header("Boss final por nivel")]
    [Tooltip("Un boss por nivel (level 0 = Nivel 1, etc.). Aparece después de limpiar todas las oleadas.")]
    public List<BossConfig> bossConfigs = new List<BossConfig>();

    [Header("Perfiles por dificultad (ScriptableObjects)")]
    [Tooltip("Una entrada por dificultad. Si falta una dificultad, se loggea error.")]
    public List<DifficultyStats> profiles = new List<DifficultyStats>();

    [Header("Escalado por nivel")]
    [Tooltip("Más enemigos por oleada en niveles superiores (+12% por nivel).")]
    [Range(0f, 0.5f)] public float levelEnemyDensityBoost = 0.12f;
    [Tooltip("Spawn un poco más rápido en niveles superiores (-5% delay por nivel).")]
    [Range(0f, 0.2f)] public float levelSpawnDelayReduction = 0.05f;

    [Header("Debug / pruebas")]
    [Tooltip("Actívalo para saltear todas las oleadas y spawnear el boss al iniciar el nivel.")]
    public bool bossOnlyTestMode = false;

    [Header("Escala Multitudinaria")]
    [SerializeField] private float crowdQuantityMultiplier = 2.0f;
    [SerializeField] private float crowdDelayMultiplier = 0.5f;

    private readonly List<WaveData> waves = new List<WaveData>();

    public int CurrentWaveIndex { get; private set; } = -1;
    public int TotalWaves => waves.Count;
    public bool IsBossPhase { get; private set; }

    public event Action<int> OnWaveChanged;
    public event Action OnAllWavesCompleted;

    void Start()
    {
        OverrideBossConfigsRuntime();
        OverridePoolConfigsRuntime();

        DifficultyStats profile = ResolveProfile(GameSettings.SelectedDifficulty);
        if (profile == null)
        {
            Debug.LogError($"WaveManager: no hay DifficultyStats para {GameSettings.SelectedDifficulty}. Asignar el SO correspondiente en la lista 'profiles'.");
            return;
        }
        GenerateWaves(profile);
        StartCoroutine(RunWaves());
    }

    void OverrideBossConfigsRuntime()
    {
        foreach (BossConfig config in bossConfigs)
        {
            if (config == null) continue;
            if (config.level == 0) // Rey Lagarto (Level 1)
            {
                config.baseHealth = 200;
                config.healthPerDifficulty = 150;
                config.coinReward = 120;
                config.moveSpeed = 1.4f;
            }
            else if (config.level == 1) // Tejon Alfa (Level 2)
            {
                config.baseHealth = 350;
                config.healthPerDifficulty = 200;
                config.coinReward = 180;
                config.moveSpeed = 1.2f;
            }
            else if (config.level == 2) // Arana Reina (Level 3)
            {
                config.baseHealth = 500;
                config.healthPerDifficulty = 300;
                config.coinReward = 250;
                config.moveSpeed = 1.0f;
            }
        }
    }

    void OverridePoolConfigsRuntime()
    {
        foreach (EnemyPoolEntry entry in enemyPool)
        {
            if (entry == null || entry.prefab == null) continue;
            if (string.Equals(entry.prefab.name, "Enemy_Arana", StringComparison.OrdinalIgnoreCase))
            {
                entry.minWave = 3;
            }
            else if (string.Equals(entry.prefab.name, "Enemy_Tejon", StringComparison.OrdinalIgnoreCase))
            {
                entry.minWave = 2;
            }
        }
    }

    DifficultyStats ResolveProfile(Difficulty difficulty)
    {
        return profiles.Find(p => p != null && p.Difficulty == difficulty);
    }

    BossConfig ResolveBossConfig(int level)
    {
        return bossConfigs.Find(b => b != null && b.level == level);
    }

    void GenerateWaves(DifficultyStats profile)
    {
        waves.Clear();
        int totalWaves = Mathf.Max(1, profile.TotalWaves);
        int level = GameSettings.SelectedLevel;
        float densityMul = 1f + level * levelEnemyDensityBoost;
        float delayMul = 1f - level * levelSpawnDelayReduction;
        List<EnemyPoolEntry> eligible = enemyPool.FindAll(e => e != null && e.prefab != null && e.minLevel <= level);
        if (eligible.Count == 0)
        {
            Debug.LogError($"WaveManager: no hay enemigos elegibles en 'enemyPool' para el nivel {level}. Revisar 'enemyPool' y los 'minLevel' de cada entrada.");
            return;
        }
        for (int i = 0; i < totalWaves; i++)
        {
            int waveNumber = i + 1;
            float t = totalWaves <= 1 ? 1f : (float)i / (totalWaves - 1);
            int count = Mathf.Max(1, Mathf.RoundToInt((profile.BaseEnemiesPerWave + profile.EnemiesGrowthPerWave * i) * densityMul * crowdQuantityMultiplier));
            float spawnDelay = Mathf.Lerp(profile.SpawnDelayStart, profile.SpawnDelayEnd, t) * delayMul * crowdDelayMultiplier;
            int scaledReward = profile.WaveReward + GameSettings.SelectedLevel * 10;
            WaveData wave = new WaveData
            {
                spawnDelay = spawnDelay,
                waveReward = scaledReward
            };

            List<EnemyPoolEntry> eligibleForWave = eligible.FindAll(e => e.minWave <= waveNumber);
            if (eligibleForWave.Count == 0)
                eligibleForWave = eligible;

            for (int slot = 0; slot < count; slot++)
                wave.enemySequence.Add(PickWeightedEnemy(eligibleForWave, t));
            waves.Add(wave);
        }
    }

    GameObject PickWeightedEnemy(List<EnemyPoolEntry> eligible, float t)
    {
        float total = 0f;
        for (int i = 0; i < eligible.Count; i++)
            total += Mathf.Max(0f, Mathf.Lerp(eligible[i].weightStart, eligible[i].weightEnd, t));

        if (total <= 0f)
            return eligible[UnityEngine.Random.Range(0, eligible.Count)].prefab;

        float pick = UnityEngine.Random.value * total;
        float accum = 0f;
        for (int i = 0; i < eligible.Count; i++)
        {
            accum += Mathf.Max(0f, Mathf.Lerp(eligible[i].weightStart, eligible[i].weightEnd, t));
            if (pick <= accum)
                return eligible[i].prefab;
        }
        return eligible[eligible.Count - 1].prefab;
    }

    IEnumerator RunWaves()
    {
        if (spawnPoint == null)
        {
            Debug.LogError("WaveManager: falta asignar spawnPoint.");
            yield break;
        }

        if (bossOnlyTestMode)
        {
            OnAllWavesCompleted?.Invoke();
            yield return StartCoroutine(SpawnBossAndWait());
            EventManager.instance.RaiseVictory();
            yield break;
        }

        for (int waveIndex = 0; waveIndex < waves.Count; waveIndex++)
        {
            CurrentWaveIndex = waveIndex;
            OnWaveChanged?.Invoke(CurrentWaveIndex + 1);
            EventManager.instance.RaiseWaveChanged(CurrentWaveIndex + 1);
            WaveData wave = waves[waveIndex];
            yield return StartCoroutine(SpawnWave(wave));
            yield return StartCoroutine(WaitUntilNoEnemies());
            CurrencyManager currencyManager = CurrencyManager.instance;
            if (currencyManager != null)
                currencyManager.AddCoins(wave.waveReward);
            if (timeBetweenWaves > 0f)
                yield return new WaitForSeconds(timeBetweenWaves);
        }
        OnAllWavesCompleted?.Invoke();
        yield return StartCoroutine(SpawnBossAndWait());
        EventManager.instance.RaiseVictory();
    }

    IEnumerator SpawnBossAndWait()
    {
        BossConfig config = ResolveBossConfig(GameSettings.SelectedLevel);
        if (config == null || config.prefab == null)
            yield break;

        IsBossPhase = true;
        EventManager.instance.RaiseBossPhaseStarted(config.displayName);
        if (GameAudio.instance != null)
            GameAudio.instance.PlayBossSpawn();

        if (config.delayBeforeSpawn > 0f)
            yield return new WaitForSeconds(config.delayBeforeSpawn);

        GameObject boss = Instantiate(config.prefab, spawnPoint.position, Quaternion.identity);
        BossEnemy bossEnemy = boss.GetOrAdd<BossEnemy>();
        bossEnemy.Configure(config, GameSettings.SelectedDifficulty);

        EnemyInfo info = boss.GetOrAdd<EnemyInfo>();
        info.enemyType = $"Boss_{GameSettings.SelectedLevel + 1}";

        yield return StartCoroutine(WaitUntilNoEnemies());

        IsBossPhase = false;
        EventManager.instance.RaiseBossDefeated();
    }

    IEnumerator SpawnWave(WaveData wave)
    {
        if (wave == null || wave.enemySequence == null || wave.enemySequence.Count == 0)
            yield break;
        foreach (GameObject prefabToSpawn in wave.enemySequence)
        {
            if (prefabToSpawn == null) continue;
            GameObject enemy = Instantiate(prefabToSpawn, spawnPoint.position, Quaternion.identity);
            EnemyInfo info = enemy.GetOrAdd<EnemyInfo>();
            if (string.IsNullOrEmpty(info.enemyType))
                info.enemyType = prefabToSpawn.name;
            if (wave.spawnDelay > 0f)
                yield return new WaitForSeconds(wave.spawnDelay);
            else
                yield return null;
        }
    }

    IEnumerator WaitUntilNoEnemies()
    {
        while (GameObject.FindGameObjectsWithTag("Enemy").Length > 0)
            yield return new WaitForSeconds(0.2f);
    }
}

[Serializable]
public class BossConfig
{
    [Tooltip("0 = Nivel 1, 1 = Nivel 2, 2 = Nivel 3 (GameSettings.SelectedLevel).")]
    public int level;
    public GameObject prefab;
    public string displayName = "Boss";
    [Tooltip("Vida base (Easy). Se suma healthPerDifficulty por cada step de dificultad.")]
    public int baseHealth = 120;
    public int healthPerDifficulty = 60;
    public int coinReward = 150;
    public float moveSpeed = 1.4f;
    public float scale = 2.2f;
    [Tooltip("Tinte del boss (placeholder visual hasta poner el modelo de Tripo3D). Alpha 0 = sin tinte.")]
    public Color tint = new Color(0.9f, 0.25f, 0.2f, 1f);
    public float delayBeforeSpawn = 2.5f;

    [Header("Modelo 3D (opcional, ej. Tripo3D)")]
    [Tooltip("Ruta dentro de Resources (sin extensión). Ej: Bosses/BossReyLagarto. Vacío = usa el enemigo base teñido.")]
    public string modelResourcePath = "";
    [Tooltip("Altura deseada del modelo en unidades (antes de aplicar 'scale').")]
    public float modelTargetHeight = 1.2f;
    [Tooltip("Ajuste fino de altura del modelo (sube/baja los pies).")]
    public float modelYOffset = 0f;
    [Tooltip("Corrección de orientación del modelo si mira para el lado equivocado.")]
    public Vector3 modelRotationOffset = Vector3.zero;
    [Tooltip("Si el modelo mira hacia -Z (activar si aparece de espaldas).")]
    public bool modelFacesNegativeZ = true;
}

[Serializable]
public class WaveData
{
    public List<GameObject> enemySequence = new List<GameObject>();
    public float spawnDelay = 1.5f;
    public int waveReward = 100;
}

[Serializable]
public class EnemyPoolEntry
{
    public GameObject prefab;
    [Tooltip("0 = nivel 1, 1 = nivel 2, 2 = nivel 3, etc. (GameSettings.SelectedLevel).")]
    public int minLevel = 0;
    [Tooltip("Oleada minima (1-indexed) a partir de la cual puede aparecer este enemigo.")]
    public int minWave = 1;
    [Range(0f, 1f)] public float weightStart = 1f;
    [Range(0f, 1f)] public float weightEnd = 1f;
}
