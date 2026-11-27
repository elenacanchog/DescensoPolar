using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class IceHoleMesh : MonoBehaviour
{
    [Header("Dimensiones del Agujero")]
    public float holeRadius = 0.82f;        // Radio del agua oscura interior
    public float rimOuterRadius = 1.55f;    // Radio exterior donde se funde con la pista
    public float rimHeight = 0.14f;         // Altura del borde de nieve levantada
    [Range(0f, 0.35f)]
    public float irregularity = 0.16f;      // Forma orgánica irregular (no círculo perfecto)
    public float seed = 1.7f;

    private bool needsRebuild = true;

    void OnEnable()
    {
        needsRebuild = true;
    }

    void OnValidate()
    {
        needsRebuild = true;
    }

    void Update()
    {
        if (needsRebuild)
        {
            needsRebuild = false;
            BuildMesh();
        }
    }

    public void BuildMesh()
    {
        MeshFilter mf = GetComponent<MeshFilter>();
        Mesh mesh = mf.sharedMesh;
        if (mesh == null)
        {
            mesh = new Mesh();
            mesh.name = "SculptedIceHoleMesh";
            mf.sharedMesh = mesh;
        }
        else
        {
            mesh.Clear();
        }

        int radialSegments = 48;

        // Perfil radial del cráter: (factor de radio, altura Y)
        // Empieza en -0.01 para meterse suavemente bajo la pista sin cortes bruscos
        float[] ringFactors = new float[] { 1.00f, 0.80f, 0.64f, 0.55f, 0.51f };
        float[] ringHeights = new float[] { -0.01f, 0.05f, rimHeight, 0.04f, -0.03f };

        int ringCount = ringFactors.Length;
        int cols = radialSegments + 1;

        List<Vector3> vertices = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> rimTriangles = new List<int>();
        List<int> waterTriangles = new List<int>();

        // 1. Vértices del borde de nieve esculpida
        for (int r = 0; r < ringCount; r++)
        {
            float baseRadius = Mathf.Lerp(holeRadius, rimOuterRadius, (1f - (float)r / (ringCount - 1)));
            if (r == ringCount - 1) baseRadius = holeRadius * 0.96f;

            for (int i = 0; i < cols; i++)
            {
                float u = (float)i / radialSegments;
                float angle = u * Mathf.PI * 2f;

                float wobble = 1f
                    + Mathf.Sin(angle * 3f + seed) * (irregularity * 0.6f)
                    + Mathf.Cos(angle * 5f - seed * 1.4f) * (irregularity * 0.4f);

                float radius = baseRadius * wobble;
                float y = ringHeights[r];
                if (r == 2)
                {
                    y *= (0.85f + 0.3f * Mathf.Sin(angle * 4f + seed));
                }

                float x = Mathf.Cos(angle) * radius;
                float z = Mathf.Sin(angle) * radius;

                vertices.Add(new Vector3(x, y, z));
                uvs.Add(new Vector2(x * 0.35f + 0.5f, z * 0.35f + 0.5f));
            }
        }

        for (int r = 0; r < ringCount - 1; r++)
        {
            int rowOuter = r * cols;
            int rowInner = (r + 1) * cols;

            for (int i = 0; i < radialSegments; i++)
            {
                int o0 = rowOuter + i;
                int o1 = rowOuter + i + 1;
                int i0 = rowInner + i;
                int i1 = rowInner + i + 1;

                rimTriangles.Add(i0);
                rimTriangles.Add(o1);
                rimTriangles.Add(o0);

                rimTriangles.Add(i0);
                rimTriangles.Add(i1);
                rimTriangles.Add(o1);
            }
        }

        // 2. Superficie interior de agua helada oscura
        int waterCenterIndex = vertices.Count;
        vertices.Add(new Vector3(0f, 0.015f, 0f));
        uvs.Add(new Vector2(0.5f, 0.5f));

        int waterRingStart = vertices.Count;
        for (int i = 0; i < cols; i++)
        {
            float u = (float)i / radialSegments;
            float angle = u * Mathf.PI * 2f;
            float wobble = 1f
                + Mathf.Sin(angle * 3f + seed) * (irregularity * 0.6f)
                + Mathf.Cos(angle * 5f - seed * 1.4f) * (irregularity * 0.4f);

            float radius = holeRadius * 1.02f * wobble;
            vertices.Add(new Vector3(Mathf.Cos(angle) * radius, 0.015f, Mathf.Sin(angle) * radius));
            uvs.Add(new Vector2(Mathf.Cos(angle) * 0.5f + 0.5f, Mathf.Sin(angle) * 0.5f + 0.5f));
        }

        for (int i = 0; i < radialSegments; i++)
        {
            int w0 = waterRingStart + i;
            int w1 = waterRingStart + i + 1;

            waterTriangles.Add(waterCenterIndex);
            waterTriangles.Add(w1);
            waterTriangles.Add(w0);
        }

        mesh.subMeshCount = 2;
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(rimTriangles, 0);
        mesh.SetTriangles(waterTriangles, 1);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
    }
}
