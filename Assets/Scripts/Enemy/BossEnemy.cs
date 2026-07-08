using UnityEngine;

// Marca y configura un enemigo como boss final del nivel.
// Si el BossConfig tiene modelResourcePath, carga ese modelo 3D (ej. de Tripo3D)
// desde Resources y reemplaza el visual placeholder.
[RequireComponent(typeof(EnemyHealth))]
[RequireComponent(typeof(EnemyMovement))]
public class BossEnemy : MonoBehaviour
{
    public string DisplayName { get; private set; }

    // Multiplicador extra de tamaño para todos los bosses (además de scale y modelTargetHeight).
    // Se aplica desde código para poder ajustar el tamaño sin tener que recargar la escena.
    const float BossSizeBoost = 1.5f;

    public void Configure(BossConfig config, Difficulty difficulty)
    {
        if (config == null)
            return;

        DisplayName = config.displayName;

        int health = config.baseHealth + (int)difficulty * config.healthPerDifficulty;
        float speed = config.moveSpeed * (1f + (int)difficulty * 0.06f);

        EnemyHealth healthComp = GetComponent<EnemyHealth>();
        if (healthComp != null)
            healthComp.ConfigureRuntime(health, config.coinReward);

        EnemyMovement movement = GetComponent<EnemyMovement>();
        if (movement != null)
            movement.SetMoveSpeed(speed);

        // Mantenemos EnemyCarryEgg activo: es la única mecánica de derrota (robar huevos).
        // Desactivamos la división en muerte para que el boss sea una unidad única y predecible.
        EnemyDivideOnDeath divide = GetComponent<EnemyDivideOnDeath>();
        if (divide != null)
            divide.enabled = false;

        bool hasModel = ApplyModel(config);

        if (config.scale > 0f && config.scale != 1f)
            transform.localScale *= config.scale;

        // Solo teñimos el placeholder; si hay modelo real, respetamos su textura.
        if (!hasModel)
            ApplyBossTint(config.tint);

        gameObject.name = $"Boss_{config.displayName}";
    }

    // Carga el modelo 3D desde Resources y reemplaza el visual placeholder del enemigo base.
    bool ApplyModel(BossConfig config)
    {
        if (string.IsNullOrEmpty(config.modelResourcePath))
            return false;

        GameObject prefab = Resources.Load<GameObject>(config.modelResourcePath);
        if (prefab == null)
        {
            Debug.LogWarning($"BossEnemy: no se encontró el modelo en Resources/{config.modelResourcePath}. Se usa el placeholder.");
            return false;
        }

        EnemyMovement movement = GetComponent<EnemyMovement>();

        // Capturamos los renderers del placeholder (iguana/tejón/araña) ANTES de agregar el modelo.
        // El mesh del enemigo base vive en el objeto raíz (no en el hijo "visual"), por eso hay
        // que apagar todos estos renderers para que no se vea el placeholder dentro del boss.
        Renderer[] placeholderRenderers = GetComponentsInChildren<Renderer>(true);

        GameObject model = Instantiate(prefab, transform);
        model.name = "BossModel";
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        model.transform.localScale = Vector3.one;

        // Normalizar la altura a modelTargetHeight (medida real de los renderers).
        Bounds bounds = CalculateWorldBounds(model);
        if (bounds.size.y > 0.0001f && config.modelTargetHeight > 0f)
        {
            float targetHeight = config.modelTargetHeight * BossSizeBoost;
            float factor = targetHeight / bounds.size.y;
            model.transform.localScale = Vector3.one * factor;
            bounds = CalculateWorldBounds(model);
        }

        // Apoyar los pies del modelo en el suelo (base del enemigo).
        float yOffset = movement != null ? movement.yOffset : 0f;
        float targetFeetWorldY = transform.position.y - yOffset + config.modelYOffset;
        float deltaY = targetFeetWorldY - bounds.min.y;
        model.transform.position += Vector3.up * deltaY;

        // Orientación: dejamos que EnemyMovement alinee el modelo hacia el movimiento.
        if (movement != null)
        {
            movement.visualFacesNegativeZ = config.modelFacesNegativeZ;
            movement.visualRotationOffsetEuler = config.modelRotationOffset;
            movement.visual = model.transform;
        }

        // Aplicar material URP con la textura del modelo (evita el material rosa/magenta
        // que aparece al importar FBX en un proyecto URP).
        ApplyModelTexture(model, config.modelResourcePath);

        // Ocultar TODO el visual del placeholder (el mesh base está en la raíz, no en un hijo).
        Renderer[] modelRenderers = model.GetComponentsInChildren<Renderer>(true);
        foreach (Renderer r in placeholderRenderers)
        {
            if (r == null)
                continue;
            bool belongsToModel = false;
            foreach (Renderer mr in modelRenderers)
            {
                if (mr == r) { belongsToModel = true; break; }
            }
            if (!belongsToModel)
                r.enabled = false;
        }

        return true;
    }

    // Carga la textura color base (exportada del GLB como "<modelo>_tex") y arma un material URP.
    void ApplyModelTexture(GameObject model, string modelResourcePath)
    {
        Texture2D tex = Resources.Load<Texture2D>(modelResourcePath + "_tex");
        if (tex == null)
            return;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Standard");
        if (shader == null)
            return;

        Material mat = new Material(shader);
        mat.mainTexture = tex;
        if (mat.HasProperty("_BaseMap"))
            mat.SetTexture("_BaseMap", tex);
        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", Color.white);

        Renderer[] renderers = model.GetComponentsInChildren<Renderer>();
        foreach (Renderer r in renderers)
        {
            Material[] mats = new Material[r.sharedMaterials.Length == 0 ? 1 : r.sharedMaterials.Length];
            for (int i = 0; i < mats.Length; i++)
                mats[i] = mat;
            r.materials = mats;
        }
    }

    static Bounds CalculateWorldBounds(GameObject go)
    {
        Renderer[] renderers = go.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
            return new Bounds(go.transform.position, Vector3.zero);

        Bounds b = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            b.Encapsulate(renderers[i].bounds);
        return b;
    }

    // Tinte para distinguir al boss del enemigo normal (placeholder hasta tener el modelo de Tripo3D).
    void ApplyBossTint(Color tint)
    {
        if (tint.a <= 0f)
            return;

        Renderer[] renderers = GetComponentsInChildren<Renderer>();
        MaterialPropertyBlock block = new MaterialPropertyBlock();
        foreach (Renderer r in renderers)
        {
            r.GetPropertyBlock(block);
            block.SetColor("_BaseColor", tint);
            block.SetColor("_Color", tint);
            r.SetPropertyBlock(block);
        }
    }
}
