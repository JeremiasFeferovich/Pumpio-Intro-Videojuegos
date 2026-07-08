using UnityEngine;

[CreateAssetMenu(fileName = "DifficultyStats", menuName = "Stats/Difficulty", order = 0)]
public class DifficultyStats : ScriptableObject
{
    [SerializeField] private DifficultyStruct _struct;

    public Difficulty Difficulty => _struct.Difficulty;
    public int TotalWaves => _struct.TotalWaves;
    public int BaseEnemiesPerWave => _struct.BaseEnemiesPerWave;
    public int EnemiesGrowthPerWave => _struct.EnemiesGrowthPerWave;
    public float SpawnDelayStart => _struct.SpawnDelayStart;
    public float SpawnDelayEnd => _struct.SpawnDelayEnd;
    public int WaveReward => _struct.WaveReward;
}

[System.Serializable]
public struct DifficultyStruct
{
    public Difficulty Difficulty;
    public int TotalWaves;
    public int BaseEnemiesPerWave;
    public int EnemiesGrowthPerWave;
    public float SpawnDelayStart;
    public float SpawnDelayEnd;
    public int WaveReward;
}
