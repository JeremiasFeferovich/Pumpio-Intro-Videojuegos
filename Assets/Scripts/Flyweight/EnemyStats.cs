using UnityEngine;

[CreateAssetMenu(fileName = "EnemyStats", menuName = "Stats/Enemy", order = 0)]
public class EnemyStats : ScriptableObject
{
    [SerializeField] private EnemyStruct _struct;

    public int MaxHealth => _struct.MaxHealth;
    public int RewardOnDeath => _struct.RewardOnDeath;
    public float MoveSpeed => _struct.MoveSpeed;
    public float RotationSpeed => _struct.RotationSpeed;
    public int LivesCostOnReachEnd => _struct.LivesCostOnReachEnd;
}

[System.Serializable]
public struct EnemyStruct
{
    public int MaxHealth;
    public int RewardOnDeath;
    public float MoveSpeed;
    public float RotationSpeed;
    public int LivesCostOnReachEnd;
}
