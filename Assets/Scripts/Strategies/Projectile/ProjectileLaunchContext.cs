using UnityEngine;

// Datos necesarios para lanzar un proyectil, independientes de su tipo concreto.
// Cada implementación de IProjectile usa los campos que le aplican.
public struct ProjectileLaunchContext
{
    public Transform target;
    public int damage;
    public string towerId;
    public float projectileSpeed;
    public bool aoeOnHitEnabled;
    public float aoeRadius;
    public Vector3 targetVelocity;
    public Vector3 launchPosition;
}
