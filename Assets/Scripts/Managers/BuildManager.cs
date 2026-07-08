using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public enum PlacementState
{
    Idle,
    Dragging,
    Pinned
}

public class BuildManager : Singleton<BuildManager>
{
    protected override void OnSingletonAwake()
    {
        State = PlacementState.Idle;
        OverrideTowerCosts();
        FilterAvailableTowers();
    }

    private void OverrideTowerCosts()
    {
        foreach (TowerBlueprint bp in availableTowers)
        {
            if (bp == null) continue;
            if (string.Equals(bp.id, "Pollito", StringComparison.OrdinalIgnoreCase))
                bp.cost = 50;
            else if (string.Equals(bp.id, "Lanzapiedras", StringComparison.OrdinalIgnoreCase))
                bp.cost = 80;
            else if (string.Equals(bp.id, "Shooter", StringComparison.OrdinalIgnoreCase))
                bp.cost = 115;
            else if (string.Equals(bp.id, "Bombardero", StringComparison.OrdinalIgnoreCase))
                bp.cost = 125;
        }
    }

    private void FilterAvailableTowers()
    {
        int level = GameSettings.SelectedLevel;
        List<TowerBlueprint> filtered = new List<TowerBlueprint>();

        TowerBlueprint pollito = availableTowers.Find(bp => bp != null && string.Equals(bp.id, "Pollito", StringComparison.OrdinalIgnoreCase));
        TowerBlueprint lanzapiedras = availableTowers.Find(bp => bp != null && string.Equals(bp.id, "Lanzapiedras", StringComparison.OrdinalIgnoreCase));
        TowerBlueprint shooter = availableTowers.Find(bp => bp != null && string.Equals(bp.id, "Shooter", StringComparison.OrdinalIgnoreCase));
        TowerBlueprint bombardero = availableTowers.Find(bp => bp != null && string.Equals(bp.id, "Bombardero", StringComparison.OrdinalIgnoreCase));

        if (pollito != null) filtered.Add(pollito);
        if (lanzapiedras != null) filtered.Add(lanzapiedras);

        if (shooter != null && level >= 1)
            filtered.Add(shooter);

        if (bombardero != null && level >= 2)
            filtered.Add(bombardero);

        // Agrega cualquier otra torre adicional en caso de existir
        foreach (var bp in availableTowers)
        {
            if (bp == null) continue;
            if (bp != pollito && bp != lanzapiedras && bp != shooter && bp != bombardero)
            {
                filtered.Add(bp);
            }
        }

        availableTowers = filtered;
    }

    public List<TowerBlueprint> availableTowers = new List<TowerBlueprint>();

    [Header("Reglas de colocación")]
    [SerializeField] float minSeparationFromOtherTowers = 0.38f;

    [Header("Cuadrícula (Bloons-style)")]
    [SerializeField] float gridCellSize = 0.85f;
    [SerializeField] Vector2 gridOriginOffset;

    [Header("Ghost / Range Indicator (opcional)")]
    [SerializeField] Material ghostMaterial;

    public PlacementState State { get; private set; }

    public TowerBlueprint ActiveBlueprint { get; private set; }

    public Vector3 GhostPosition { get; private set; }

    public bool GhostPositionIsValid { get; private set; }

    public TowerPlacementGhost ActiveGhost { get; private set; }

    public float GridCellSize => gridCellSize;

    public Vector2 GridOriginOffset => gridOriginOffset;

    public Material GhostMaterial => ghostMaterial;

    public event Action<TowerBlueprint> OnDragStarted;
    public event Action<Vector3, bool> OnGhostMoved;
    public event Action<Vector3, bool> OnPinned;
    public event Action OnPlacementEnded;
    public event Action<TowerBlueprint, bool> OnAffordabilityChanged;

    void Start()
    {
        if (FindFirstObjectByType<PlacementGridVisualizer>() == null)
        {
            GameObject gridGo = new GameObject("PlacementGridOverlay");
            gridGo.transform.position = Vector3.zero;
            gridGo.AddComponent<PlacementGridVisualizer>();
        }
        CurrencyManager currency = CurrencyManager.instance;
        if (currency != null)
            currency.OnCoinsChanged += HandleCoinsChanged;
    }

    void OnDestroy()
    {
        CurrencyManager currency = CurrencyManager.instance;
        if (currency != null)
            currency.OnCoinsChanged -= HandleCoinsChanged;
    }

    void HandleCoinsChanged(int newAmount)
    {
        for (int i = 0; i < availableTowers.Count; i++)
        {
            TowerBlueprint blueprint = availableTowers[i];
            if (blueprint == null) continue;
            OnAffordabilityChanged?.Invoke(blueprint, newAmount >= blueprint.cost);
        }
    }

    public bool CanAfford(TowerBlueprint blueprint)
    {
        if (blueprint == null) return false;
        CurrencyManager currency = CurrencyManager.instance;
        if (currency == null) return false;
        return currency.CurrentCoins >= blueprint.cost;
    }

    public Vector3 SnapWorldToGrid(Vector3 world)
    {
        float c = gridCellSize;
        float ox = gridOriginOffset.x;
        float oz = gridOriginOffset.y;
        float ix = Mathf.Floor((world.x - ox) / c);
        float iz = Mathf.Floor((world.z - oz) / c);
        return new Vector3(ox + (ix + 0.5f) * c, world.y, oz + (iz + 0.5f) * c);
    }

    public bool IsValidPlacement(Vector3 worldPos)
    {
        if (!GrassBuildRules.IsPointOverBuildableGrass(worldPos))
            return false;
        if (IsTooCloseToAnotherTower(worldPos))
            return false;
        return true;
    }

    void Update()
    {
        if (TowerUpgrade.IsChoicePending)
            return;

        switch (State)
        {
            case PlacementState.Dragging:
                UpdateDraggingState();
                break;
            case PlacementState.Pinned:
                UpdatePinnedState();
                break;
            default:
                UpdateIdleState();
                break;
        }
    }

    void UpdateIdleState()
    {
        if (!InputHelper.WasPrimaryPointerPressedThisFrame())
            return;
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(-1))
            return;
        TryHandleUpgradeClick();
    }

    void UpdateDraggingState()
    {
        if (InputHelper.WasEscapePressed() || InputHelper.WasSecondaryPointerPressedThisFrame())
        {
            CancelPlacement();
            return;
        }

        Vector3 cursorWorld;
        bool hasWorldPoint = TryGetCursorWorldPoint(out cursorWorld);

        if (hasWorldPoint)
        {
            Vector3 snapped = SnapWorldToGrid(cursorWorld);
            GhostPosition = snapped;
            GhostPositionIsValid = IsValidPlacement(snapped);
            OnGhostMoved?.Invoke(GhostPosition, GhostPositionIsValid);
        }

        if (!InputHelper.IsPrimaryPointerHeld())
            ReleaseDrag();
    }

    void UpdatePinnedState()
    {
        if (InputHelper.WasEscapePressed() || InputHelper.WasSecondaryPointerPressedThisFrame())
        {
            CancelPlacement();
            return;
        }
        if (InputHelper.WasEnterPressed())
        {
            ConfirmPlacement();
            return;
        }
        if (InputHelper.WasPrimaryPointerPressedThisFrame())
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(-1))
                return;
            if (IsCursorOverGhost())
                RepickFromPin();
        }
    }

    public bool BeginDrag(TowerBlueprint blueprint)
    {
        if (blueprint == null || blueprint.towerPrefab == null)
        {
            Debug.LogWarning("BuildManager: blueprint inválido al iniciar drag.");
            return false;
        }
        if (!CanAfford(blueprint))
        {
            Debug.LogWarning($"BuildManager: monedas insuficientes para iniciar drag de {blueprint.id}.");
            return false;
        }
        if (State == PlacementState.Pinned && ActiveBlueprint != blueprint)
        {
            DestroyActiveGhost();
        }
        ActiveBlueprint = blueprint;
        EnsureGhostInstance();
        State = PlacementState.Dragging;
        OnDragStarted?.Invoke(blueprint);
        Vector3 cursorWorld;
        if (TryGetCursorWorldPoint(out cursorWorld))
        {
            GhostPosition = SnapWorldToGrid(cursorWorld);
            GhostPositionIsValid = IsValidPlacement(GhostPosition);
            OnGhostMoved?.Invoke(GhostPosition, GhostPositionIsValid);
        }
        return true;
    }

    void ReleaseDrag()
    {
        State = PlacementState.Pinned;
        OnPinned?.Invoke(GhostPosition, GhostPositionIsValid);
    }

    public void ConfirmPlacement()
    {
        if (State != PlacementState.Pinned || ActiveBlueprint == null)
            return;
        if (!GhostPositionIsValid)
        {
            Debug.LogWarning("BuildManager: posición inválida al confirmar.");
            return;
        }
        CurrencyManager currency = CurrencyManager.instance;
        if (currency == null)
        {
            Debug.LogWarning("BuildManager: falta CurrencyManager.");
            return;
        }
        if (!currency.SpendCoins(ActiveBlueprint.cost))
        {
            Debug.LogWarning($"BuildManager: no alcanzan las monedas para {ActiveBlueprint.id}.");
            return;
        }
        SpawnTowerAt(GhostPosition, ActiveBlueprint);
        EndPlacement();
    }

    public void CancelPlacement()
    {
        if (State == PlacementState.Idle)
            return;
        EndPlacement();
    }

    void EndPlacement()
    {
        DestroyActiveGhost();
        ActiveBlueprint = null;
        State = PlacementState.Idle;
        OnPlacementEnded?.Invoke();
    }

    void RepickFromPin()
    {
        if (State != PlacementState.Pinned)
            return;
        State = PlacementState.Dragging;
        OnDragStarted?.Invoke(ActiveBlueprint);
    }

    void EnsureGhostInstance()
    {
        if (ActiveGhost != null && ActiveGhost.Blueprint == ActiveBlueprint)
            return;
        DestroyActiveGhost();
        GameObject ghostGo = new GameObject($"Ghost_{ActiveBlueprint.id}");
        ActiveGhost = ghostGo.AddComponent<TowerPlacementGhost>();
        ActiveGhost.Setup(ActiveBlueprint, ghostMaterial);
    }

    void DestroyActiveGhost()
    {
        if (ActiveGhost == null)
            return;
        Destroy(ActiveGhost.gameObject);
        ActiveGhost = null;
    }

    void SpawnTowerAt(Vector3 position, TowerBlueprint blueprint)
    {
        GameObject tower = Instantiate(blueprint.towerPrefab, position, Quaternion.identity);

        TowerInfo towerInfo = tower.GetOrAdd<TowerInfo>();
        towerInfo.towerId = blueprint.id;

        // Siembra la torre en las stats para que aparezca en el EndGame aunque haga 0 de daño.
        if (StatsManager.instance != null)
            StatsManager.instance.AddDamage(blueprint.id, 0);

        TowerTargeting targeting = tower.GetComponent<TowerTargeting>();
        if (targeting != null)
            targeting.SetTargetingMode(blueprint.defaultTargetingMode);

        // Registrar la torre en su BuildSpot para que el click de upgrade funcione.
        BuildSpot spot = tower.GetComponentInChildren<BuildSpot>();
        if (spot == null) spot = tower.AddComponent<BuildSpot>();
        spot.SetBuiltTower(tower);

        if (GameAudio.instance != null)
            GameAudio.instance.PlayTowerPlaced();
    }

    bool TryGetCursorWorldPoint(out Vector3 worldPoint)
    {
        worldPoint = Vector3.zero;
        Camera cam = Camera.main;
        if (cam == null)
            return false;
        Vector3 screenPoint = InputHelper.GetPrimaryPointerScreenPosition();
        Ray ray = cam.ScreenPointToRay(screenPoint);
        const float maxDistance = 800f;
        RaycastHit[] hits = Physics.RaycastAll(ray, maxDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
        if (hits == null || hits.Length == 0)
            return false;
        Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (RaycastHit hit in hits)
        {
            if (hit.collider != null && hit.collider.gameObject.name == "Plane")
            {
                worldPoint = hit.point;
                return true;
            }
        }
        Plane fallback = new Plane(Vector3.up, Vector3.zero);
        float enter;
        if (fallback.Raycast(ray, out enter))
        {
            worldPoint = ray.GetPoint(enter);
            return true;
        }
        return false;
    }

    bool IsCursorOverGhost()
    {
        if (ActiveGhost == null) return false;
        Vector3 cursorWorld;
        if (!TryGetCursorWorldPoint(out cursorWorld))
            return false;
        Vector3 snapped = SnapWorldToGrid(cursorWorld);
        return Vector3.Distance(snapped, GhostPosition) <= gridCellSize * 0.51f;
    }

    bool IsTooCloseToAnotherTower(Vector3 position)
    {
        TowerShoot[] towers = UnityEngine.Object.FindObjectsByType<TowerShoot>(FindObjectsSortMode.None);
        if (towers == null)
            return false;

        Vector2 pos2D = new Vector2(position.x, position.z);
        for (int i = 0; i < towers.Length; i++)
        {
            if (towers[i] == null || !towers[i].enabled) continue;
            Vector3 tPos = towers[i].transform.position;
            Vector2 tPos2D = new Vector2(tPos.x, tPos.z);
            if (Vector2.Distance(pos2D, tPos2D) < minSeparationFromOtherTowers)
            {
                return true;
            }
        }
        return false;
    }

    void TryHandleUpgradeClick()
    {
        Camera cam = Camera.main;
        if (cam == null)
            return;
        Vector3 screenPoint = InputHelper.GetPrimaryPointerScreenPosition();
        Ray ray = cam.ScreenPointToRay(screenPoint);
        const float maxDistance = 800f;
        RaycastHit[] hits = Physics.RaycastAll(ray, maxDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
        if (hits == null || hits.Length == 0)
            return;
        BuildSpot best = null;
        float bestDistToRay = float.MaxValue;
        foreach (RaycastHit hit in hits)
        {
            BuildSpot spot = hit.collider.GetComponent<BuildSpot>();
            if (spot == null || !spot.HasTower)
                continue;
            Vector3 toCenter = spot.BuiltTower.transform.position - ray.origin;
            float distToRay = Vector3.Cross(ray.direction, toCenter).magnitude;
            if (distToRay < bestDistToRay)
            {
                bestDistToRay = distToRay;
                best = spot;
            }
        }
        if (best != null)
            best.HandleBuildClick();
    }

    public bool TryUpgradeAtSpot(BuildSpot spot)
    {
        if (spot == null || !spot.HasTower)
        {
            Debug.LogWarning("BuildManager: no hay torre para upgradear en este spot.");
            return false;
        }
        CancelPlacement();
        TowerUpgrade towerUpgrade = spot.BuiltTower.GetComponent<TowerUpgrade>();
        if (towerUpgrade == null || !towerUpgrade.CanUpgrade)
        {
            if (towerUpgrade == null)
                Debug.LogWarning("BuildManager: esta torre no tiene componente TowerUpgrade.");
            else
                Debug.LogWarning("BuildManager: esta torre no puede upgradear.");
            return false;
        }
        return towerUpgrade.BeginUpgradeChoice();
    }
}

[Serializable]
public class TowerBlueprint
{
    public string id = "tower";
    public GameObject towerPrefab;
    public int cost = 200;
    public TowerTargetingMode defaultTargetingMode = TowerTargetingMode.FirstInRange;
    public Sprite icon;
    public float displayRangeOverride = 0f;
}
