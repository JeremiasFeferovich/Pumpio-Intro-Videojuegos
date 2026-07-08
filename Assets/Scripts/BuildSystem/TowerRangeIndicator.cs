using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class TowerRangeIndicator : MonoBehaviour
{
    const int Segments = 64;
    const float GroundOffset = 0.04f;

    MeshFilter meshFilter;
    MeshRenderer meshRenderer;
    Material runtimeMaterial;
    Mesh mesh;
    float currentRadius;

    void Awake()
    {
        EnsureMesh();
    }

    void OnDestroy()
    {
        if (runtimeMaterial != null) Destroy(runtimeMaterial);
        if (mesh != null) Destroy(mesh);
    }

    public void SetRadius(float radius)
    {
        EnsureMesh();
        if (radius <= 0.01f) radius = 0.01f;
        currentRadius = radius;
        RebuildMesh();
        transform.localPosition = new Vector3(0f, GroundOffset, 0f);
    }

    public void SetTint(Color color)
    {
        EnsureMesh();
        if (runtimeMaterial == null) return;
        if (runtimeMaterial.HasProperty("_BaseColor"))
            runtimeMaterial.SetColor("_BaseColor", color);
        else
            runtimeMaterial.color = color;
    }

    void EnsureMesh()
    {
        if (meshFilter == null)
        {
            meshFilter = gameObject.AddComponent<MeshFilter>();
            mesh = new Mesh { name = "RangeDisc" };
            meshFilter.sharedMesh = mesh;
        }
        if (meshRenderer == null)
        {
            meshRenderer = gameObject.AddComponent<MeshRenderer>();
            runtimeMaterial = CreateRuntimeMaterial();
            meshRenderer.sharedMaterial = runtimeMaterial;
            meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
        }
    }

    Material CreateRuntimeMaterial()
    {
        Shader shader = Shader.Find("TowerDefense/BuildOverlayUnlit");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) shader = Shader.Find("Unlit/Color");
        Material mat = new Material(shader);
        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
        if (mat.HasProperty("_SrcBlend")) mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        if (mat.HasProperty("_DstBlend")) mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        if (mat.HasProperty("_ZWrite")) mat.SetInt("_ZWrite", 0);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = 2999;
        return mat;
    }

    void RebuildMesh()
    {
        if (mesh == null) return;
        List<Vector3> verts = new List<Vector3>();
        List<int> tris = new List<int>();
        verts.Add(Vector3.zero);
        for (int i = 0; i <= Segments; i++)
        {
            float a = (i / (float)Segments) * Mathf.PI * 2f;
            verts.Add(new Vector3(Mathf.Cos(a) * currentRadius, 0f, Mathf.Sin(a) * currentRadius));
        }
        for (int i = 1; i <= Segments; i++)
        {
            tris.Add(0);
            tris.Add(i);
            tris.Add(i + 1);
        }
        mesh.Clear();
        mesh.SetVertices(verts);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
    }
}
