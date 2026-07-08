using UnityEngine;

public static class ComponentExtensions
{
    // Devuelve el componente T del GameObject, agregándolo si no existe.
    public static T GetOrAdd<T>(this GameObject go) where T : Component
    {
        T existing = go.GetComponent<T>();
        return existing != null ? existing : go.AddComponent<T>();
    }
}
