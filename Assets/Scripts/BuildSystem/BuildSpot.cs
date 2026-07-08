using UnityEngine;

[RequireComponent(typeof(Collider))]
public class BuildSpot : MonoBehaviour
{
    public Transform buildPoint;

    public GameObject BuiltTower { get; private set; }
    public bool HasTower => BuiltTower != null;
    public Vector3 BuildPosition => buildPoint != null ? buildPoint.position : transform.position;

    /// <summary>Solo upgrade si ya hay torre. La colocación nueva es E → 1/2 → Enter → clic (BuildManager).</summary>
    public void HandleBuildClick()
    {
        BuildManager buildManager = BuildManager.instance;
        if (buildManager == null)
        {
            Debug.LogWarning("BuildSpot: no existe BuildManager en escena.");
            return;
        }

        if (HasTower)
            buildManager.TryUpgradeAtSpot(this);
    }

    public void SetBuiltTower(GameObject tower)
    {
        BuiltTower = tower;
    }
}
