using UnityEngine;

// Base genérica para managers singleton. Guarda canónica: conserva la PRIMERA instancia
// y destruye los duplicados. Las subclases ponen su inicialización en OnSingletonAwake().
public abstract class Singleton<T> : MonoBehaviour where T : Singleton<T>
{
    public static T instance { get; private set; }

    // Override a true en managers que deben sobrevivir cambios de escena.
    protected virtual bool PersistAcrossScenes => false;

    protected virtual void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = (T)this;
        if (PersistAcrossScenes)
            DontDestroyOnLoad(gameObject);
        OnSingletonAwake();
    }

    // Inicialización propia del manager (corre una sola vez, en la instancia válida).
    protected virtual void OnSingletonAwake() { }
}
