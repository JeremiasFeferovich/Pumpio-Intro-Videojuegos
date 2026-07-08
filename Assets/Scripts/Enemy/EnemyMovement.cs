using System;
using UnityEngine;

public class EnemyMovement : MonoBehaviour, IMovable
{
    [SerializeField] private EnemyStats _stats;
    float _speedOverride = -1f;
    Transform[] waypoints;
    public float Speed => _speedOverride >= 0f ? _speedOverride : (_stats != null ? _stats.MoveSpeed : 0f);
    public bool PathCompleted => pathCompleted;
    public float PathProgress01 => pathProgress01;
    public bool lockYToGround = true;
    public float groundY = 0f;
    public float yOffset = 0.5f;
    public bool destroyOnPathEndIfNoSubscribers = true;
    int _livesCostOverride = -1;
    public int livesCostOnReachEnd
    {
        get => _livesCostOverride >= 0 ? _livesCostOverride : (_stats != null ? _stats.LivesCostOnReachEnd : 0);
        set => _livesCostOverride = Mathf.Max(0, value);
    }
    public Transform visual;
    public bool visualFacesNegativeZ = true;
    public Vector3 visualRotationOffsetEuler = new Vector3(-90f, 0f, 0f);
    public Vector3 rootRotationOffsetEuler = Vector3.zero;

    int waypointIndex = 1;

    public bool pathCompleted { get; private set; }
    public float pathProgress01 { get; private set; }
    public bool HasPathInitialized { get; private set; }

    public event Action<EnemyMovement> OnReachedPathEnd;

    void Awake()
    {
        if (visual == null)
        {
            Transform visualChild = transform.Find("Visual");
            if (visualChild != null)
                visual = visualChild;
            else if (transform.childCount > 0)
                visual = transform.GetChild(0);
        }

        ApplyVisualAlignment();
    }

    void Start()
    {
        if (!HasPathInitialized)
        {
            GameObject waypointsRoot = GameObject.Find("Waypoints");
            if (waypointsRoot != null)
                SetWaypointsFromRoot(waypointsRoot.transform);
        }
    }

    void Update()
    {
        if (pathCompleted || waypoints == null || waypoints.Length < 2)
            return;

        if (waypointIndex >= waypoints.Length)
        {
            CompletePath();
            return;
        }

        Transform target = waypoints[waypointIndex];

        Vector3 targetPos = target.position;
        if (lockYToGround)
            targetPos.y = groundY + yOffset;

        Vector3 toTarget = targetPos - transform.position;
        toTarget.y = 0f;
        if (toTarget.sqrMagnitude > 0.0001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(toTarget.normalized, Vector3.up) * Quaternion.Euler(rootRotationOffsetEuler);
            float rotationSpeed = _stats != null ? _stats.RotationSpeed : 0f;
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }

        ApplyVisualAlignment();

        transform.position = Vector3.MoveTowards(
            transform.position,
            targetPos,
            Speed * Time.deltaTime
        );

        int currentTargetIndex = Mathf.Clamp(waypointIndex, 1, waypoints.Length - 1);
        pathProgress01 = (float)(currentTargetIndex - 1) / (waypoints.Length - 1);

        if (Vector3.Distance(transform.position, targetPos) < 0.1f)
        {
            waypointIndex++;

            if (waypointIndex >= waypoints.Length)
                CompletePath();
        }
    }

    public void SetMoveSpeed(float speed) => _speedOverride = Mathf.Max(0f, speed);

    public void SetWaypoints(Transform[] newWaypoints)
    {
        if (newWaypoints == null || newWaypoints.Length < 2)
            return;

        waypoints = newWaypoints;
        waypointIndex = 1;
        pathCompleted = false;
        pathProgress01 = 0f;
        Vector3 startPos = waypoints[0].position;
        if (lockYToGround)
            startPos.y = groundY + yOffset;
        transform.position = startPos;
        ApplyVisualAlignment();
        HasPathInitialized = true;
    }

    // Estado de ruta del enemigo, para transferirlo a sus crías (ver EnemyDivideOnDeath).
    public Transform[] GetWaypoints() => waypoints;
    public int GetWaypointIndex() => waypointIndex;

    // Continúa la marcha desde el progreso de un enemigo padre, en vez de reiniciar desde el principio.
    public void InitializePath(Transform[] sharedWaypoints, int startWaypointIndex)
    {
        if (sharedWaypoints == null || sharedWaypoints.Length < 2)
            return;

        waypoints = sharedWaypoints;
        waypointIndex = Mathf.Clamp(startWaypointIndex, 1, waypoints.Length - 1);
        pathCompleted = false;
        int currentTargetIndex = Mathf.Clamp(waypointIndex, 1, waypoints.Length - 1);
        pathProgress01 = (float)(currentTargetIndex - 1) / (waypoints.Length - 1);
        ApplyVisualAlignment();
        HasPathInitialized = true;
    }

    public void SetWaypointsFromRoot(Transform root)
    {
        if (root == null)
            return;

        int childCount = root.childCount;
        if (childCount < 2)
            return;

        Transform[] childWaypoints = new Transform[childCount];
        for (int i = 0; i < childCount; i++)
            childWaypoints[i] = root.GetChild(i);

        SetWaypoints(childWaypoints);
    }

    void CompletePath()
    {
        if (pathCompleted)
            return;

        pathCompleted = true;

        OnReachedPathEnd?.Invoke(this);

        if (destroyOnPathEndIfNoSubscribers && OnReachedPathEnd == null)
            Destroy(gameObject);
    }

    void ApplyVisualAlignment()
    {
        if (visual == null)
            return;

        Quaternion flip = visualFacesNegativeZ ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;
        Quaternion offset = Quaternion.Euler(visualRotationOffsetEuler);
        visual.localRotation = flip * offset;
    }
}