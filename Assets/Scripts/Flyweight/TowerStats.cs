using UnityEngine;

[CreateAssetMenu(fileName = "TowerStats", menuName = "Stats/Tower", order = 0)]
public class TowerStats : ScriptableObject
{
    [SerializeField] private TowerStruct _struct;

    public GameObject BulletPrefab => _struct.BulletPrefab;
    public int Damage => _struct.Damage;
    public float FireRate => _struct.FireRate;
    public float ProjectileSpeed => _struct.ProjectileSpeed;
    public bool DoubleShotEnabled => _struct.DoubleShotEnabled;
    public float DoubleShotSeparation => _struct.DoubleShotSeparation;
    public bool DoubleShotSymmetric => _struct.DoubleShotSymmetric;
    public bool AoeOnHitEnabled => _struct.AoeOnHitEnabled;
    public float AoeRadius => _struct.AoeRadius;
}

[System.Serializable]
public struct TowerStruct
{
    public GameObject BulletPrefab;
    public int Damage;
    public float FireRate;
    public float ProjectileSpeed;
    public bool DoubleShotEnabled;
    public float DoubleShotSeparation;
    public bool DoubleShotSymmetric;
    public bool AoeOnHitEnabled;
    public float AoeRadius;
}
