using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(EnemyMovement))]
public class EnemyCarryEgg : MonoBehaviour
{
    public string nestTag = "Nest";
    public Transform normalPathRoot;
    public string normalPathRootName = "Waypoints";

    [Header("Visual del huevo")]
    public GameObject eggPrefab;
    public float eggTopClearance = 0.3f;  // Espacio extra sobre la cabeza del enemigo donde flota el huevo.
    public float eggSpinSpeed = 120f;     // Giro cosmético del huevo cargado (grados/seg).
    public float eggWorldSize = 0.8f;     // Tamaño (diámetro mundo) deseado del huevo, sin importar la escala del enemigo.
    public float eggPopDuration = 0.25f;

    [Header("Vuelo de retorno al nido")]
    public float returnFlightDuration = 0.9f;
    public float returnArcHeight = 2.5f;
    public float nestDropHeight = 0.5f;

    public bool HasEgg { get; private set; }

    EnemyMovement enemyMovement;
    bool isEscaping;
    Transform[] forwardWaypoints;
    GameObject carriedEgg;
    float eggFullScale = 1f;
    float runtimeHoverHeight = 1.5f;
    int stolenEggsCount = 1;

    void Awake()
    {
        enemyMovement = GetComponent<EnemyMovement>();
        if (enemyMovement != null)
            enemyMovement.livesCostOnReachEnd = 0;
    }

    void Start()
    {
        if (normalPathRoot == null)
        {
            GameObject normalPathObject = GameObject.Find(normalPathRootName);
            if (normalPathObject != null)
                normalPathRoot = normalPathObject.transform;
        }

        if (enemyMovement != null)
            enemyMovement.OnReachedPathEnd += HandleReachedPathEnd;

        if (normalPathRoot != null)
        {
            int childCount = normalPathRoot.childCount;
            forwardWaypoints = new Transform[childCount];
            for (int i = 0; i < childCount; i++)
                forwardWaypoints[i] = normalPathRoot.GetChild(i);
        }

        // Si ya tiene un camino asignado (ej. una cría de EnemyDivideOnDeath que continúa
        // desde el progreso del padre), no lo pisamos reiniciando desde el principio.
        if (enemyMovement != null && !enemyMovement.HasPathInitialized && forwardWaypoints != null)
            enemyMovement.SetWaypoints(forwardWaypoints);
    }

    void OnDestroy()
    {
        if (enemyMovement != null)
            enemyMovement.OnReachedPathEnd -= HandleReachedPathEnd;
    }

    public void SetWaypoints(Transform[] wps)
    {
        forwardWaypoints = wps;
    }

    void OnTriggerEnter(Collider other)
    {
        if (HasEgg || isEscaping)
            return;

        if (!other.CompareTag(nestTag))
            return;

        EggManager eggManager = EggManager.instance;
        if (eggManager == null)
            return;

        if (!eggManager.TryStealEgg())
        {
            stolenEggsCount = 0;
            StartEscaping(false);
            return;
        }

        stolenEggsCount = 1;
        StartEscaping(true);
    }

    public void OnEnemyDied()
    {
        if (!HasEgg)
            return;
        HasEgg = false;
        if (carriedEgg == null || !TryGetNestPosition(out Vector3 nestPos))
        {
            EggManager fallback = EggManager.instance;
            if (fallback != null)
                fallback.ReturnEggsFromEnemy(stolenEggsCount);
            return;
        }
        LaunchEggReturn(nestPos);
    }

    void HandleReachedPathEnd(EnemyMovement movement)
    {
        bool isBoss = GetComponent<BossEnemy>() != null;

        if (!HasEgg && !isEscaping)
        {
            EggManager eggManagerAtNest = EggManager.instance;
            if (eggManagerAtNest != null)
            {
                int stolen = isBoss ? eggManagerAtNest.TryStealAllEggs() : (eggManagerAtNest.TryStealEgg() ? 1 : 0);
                if (stolen > 0)
                {
                    stolenEggsCount = stolen;
                    StartEscaping(true);
                    return;
                }
                else
                {
                    stolenEggsCount = 0;
                    StartEscaping(false);
                    return;
                }
            }
        }

        if (HasEgg)
        {
            EggManager eggManager = EggManager.instance;
            if (eggManager != null)
                eggManager.ConfirmEggsEscaped(stolenEggsCount, isBoss);
        }

        Destroy(gameObject);
    }

    // Revierte los waypoints normales para que el enemigo vuelva por el mismo camino.
    void StartEscaping(bool withEgg)
    {
        HasEgg = withEgg;
        isEscaping = true;

        if (withEgg)
            SpawnCarriedEgg();

        if (forwardWaypoints == null || forwardWaypoints.Length < 2 || enemyMovement == null)
            return;

        Transform[] reversed = new Transform[forwardWaypoints.Length];
        for (int i = 0; i < forwardWaypoints.Length; i++)
            reversed[i] = forwardWaypoints[forwardWaypoints.Length - 1 - i];

        enemyMovement.SetWaypoints(reversed);
    }

    void SpawnCarriedEgg()
    {
        if (eggPrefab == null)
            return;
        // Altura: justo por encima de la cabeza del enemigo (medida real), para que no la atraviese.
        float enemyTopAbovePivot = GetEnemyTopWorldY() - transform.position.y;
        runtimeHoverHeight = enemyTopAbovePivot + eggTopClearance + eggWorldSize * 0.5f;
        carriedEgg = Instantiate(eggPrefab, transform);
        // Escala a un tamaño MUNDO fijo (mide el bounding real), independiente de la escala del enemigo.
        eggFullScale = ComputeFullScale(carriedEgg);
        carriedEgg.transform.position = transform.position + Vector3.up * runtimeHoverHeight;
        carriedEgg.transform.rotation = Quaternion.identity;
        carriedEgg.transform.localScale = Vector3.zero;
        StartCoroutine(PopInEgg(carriedEgg.transform));
    }

    // Tope (Y mundo) de los renderers del enemigo, para posar el huevo encima de la cabeza.
    float GetEnemyTopWorldY()
    {
        Renderer[] rends = GetComponentsInChildren<Renderer>();
        if (rends.Length == 0)
            return transform.position.y + 1.5f;
        float top = float.MinValue;
        for (int i = 0; i < rends.Length; i++)
            top = Mathf.Max(top, rends[i].bounds.max.y);
        return top;
    }

    // Devuelve el localScale uniforme que hace que el huevo mida eggWorldSize en el mundo.
    float ComputeFullScale(GameObject egg)
    {
        egg.transform.localScale = Vector3.one;
        Renderer[] rends = egg.GetComponentsInChildren<Renderer>();
        if (rends.Length == 0)
            return eggWorldSize;
        Bounds b = rends[0].bounds;
        for (int i = 1; i < rends.Length; i++)
            b.Encapsulate(rends[i].bounds);
        float maxDim = Mathf.Max(b.size.x, b.size.y, b.size.z);
        return maxDim > 0.001f ? eggWorldSize / maxDim : eggWorldSize;
    }

    // Mantiene el huevo flotando sobre el enemigo en espacio MUNDO (independiente de la rotación del root,
    // que difiere entre enemigos), con un giro cosmético. Así siempre es visible desde la cámara cenital.
    void LateUpdate()
    {
        if (!HasEgg || carriedEgg == null)
            return;
        carriedEgg.transform.position = transform.position + Vector3.up * runtimeHoverHeight;
        carriedEgg.transform.Rotate(Vector3.up, eggSpinSpeed * Time.deltaTime, Space.World);
    }

    IEnumerator PopInEgg(Transform eggTransform)
    {
        float t = 0f;
        float popDuration = Mathf.Max(0.01f, eggPopDuration);
        while (t < popDuration)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / popDuration);
            eggTransform.localScale = Vector3.one * (eggFullScale * EaseOutBack(p));
            yield return null;
        }
        eggTransform.localScale = Vector3.one * eggFullScale;
    }

    void LaunchEggReturn(Vector3 nestPos)
    {
        StopAllCoroutines();
        GameObject egg = carriedEgg;
        carriedEgg = null;
        // SetParent(true) preserva la escala mundo, así el huevo mantiene su tamaño al volar.
        egg.transform.SetParent(null, true);
        EggReturnFlight flight = egg.AddComponent<EggReturnFlight>();
        flight.Launch(nestPos, returnFlightDuration, returnArcHeight, OnEggReturnedToNest);
    }

    void OnEggReturnedToNest()
    {
        EggManager eggManager = EggManager.instance;
        if (eggManager != null)
            eggManager.ReturnEggsFromEnemy(stolenEggsCount);
        if (GameAudio.instance != null)
            GameAudio.instance.PlayEggReturned();
    }

    bool TryGetNestPosition(out Vector3 nestPos)
    {
        nestPos = Vector3.zero;
        if (forwardWaypoints == null || forwardWaypoints.Length < 2)
            return false;
        Transform last = forwardWaypoints[forwardWaypoints.Length - 1];
        if (last == null)
            return false;
        nestPos = last.position;
        nestPos.y += nestDropHeight;
        return true;
    }

    static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        float xm1 = x - 1f;
        return 1f + c3 * xm1 * xm1 * xm1 + c1 * xm1 * xm1;
    }
}
