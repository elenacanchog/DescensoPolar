using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
public class SnowBanksGenerator : MonoBehaviour
{
    [Header("Dimensiones del Carril y Tramo")]
    public float trackHalfWidth = 6.7f;      // Dónde empieza el borde de nieve
    public float trackLength = 50f;          // Largo exacto de Suelo (Scale Z = 50)
    public float groundSurfaceY = 0.5f;      // Altura superior de Suelo

    [Header("Forma de los Montículos Laterales")]
    public float bankHeight = 0.42f;         // Altura del montículo de nieve empujada
    public float bankCrestWidth = 1.7f;      // Ancho de la subida redondeada
    public float innerEdgeWobble = 0.65f;    // Ondulación orgánica del borde junto al carril
    public float outerFieldWidth = 120f;     // Anchura hacia el horizonte para no ver cortes laterales
    public float forestHillsHeight = 0.45f;  // Ondulación suave del suelo en el bosque

    [Header("Detalle y Material")]
    public Material snowBankMaterial;
    public float uvScale = 0.16f;
    [Range(10, 80)]
    public int lengthSegments = 48;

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
            BuildSnowBanks();
        }
    }

    public void BuildSnowBanks()
    {
        BuildSideMesh("BancoNieve_Izquierdo", -1f);
        BuildSideMesh("BancoNieve_Derecho", 1f);
    }

    void BuildSideMesh(string childName, float sideSign)
    {
        Transform child = transform.Find(childName);
        if (child == null)
        {
            GameObject go = new GameObject(childName);
            go.transform.SetParent(transform, false);
            child = go.transform;
        }

        child.localPosition = Vector3.zero;
        child.localRotation = Quaternion.identity;
        child.localScale = Vector3.one;

        MeshFilter mf = child.GetComponent<MeshFilter>();
        if (mf == null) mf = child.gameObject.AddComponent<MeshFilter>();

        MeshRenderer mr = child.GetComponent<MeshRenderer>();
        if (mr == null) mr = child.gameObject.AddComponent<MeshRenderer>();

        if (snowBankMaterial != null)
        {
            mr.sharedMaterial = snowBankMaterial;
        }
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        mr.receiveShadows = true;

        float[] distances = new float[]
        {
            0.0f,
            bankCrestWidth * 0.25f,
            bankCrestWidth * 0.55f,
            bankCrestWidth * 0.85f,
            bankCrestWidth * 1.15f,
            bankCrestWidth * 1.65f,
            bankCrestWidth * 2.40f,
            6.0f,
            12.0f,
            24.0f,
            45.0f,
            80.0f,
            outerFieldWidth
        };

        int xCount = distances.Length;
        int zCount = lengthSegments + 1;

        List<Vector3> vertices = new List<Vector3>(xCount * zCount);
        List<Vector2> uvs = new List<Vector2>(xCount * zCount);
        List<int> triangles = new List<int>((xCount - 1) * lengthSegments * 6);

        float halfLen = trackLength * 0.5f;

        for (int iz = 0; iz < zCount; iz++)
        {
            float tZ = (float)iz / lengthSegments;
            float z = Mathf.Lerp(-halfLen, halfLen, tZ);

            // Ruido continuo en bucle para que cada tramo encaje sin costuras con el siguiente
            float angle = tZ * Mathf.PI * 2f;
            float seedOffset = (sideSign > 0f) ? 13.7f : 41.2f;
            float nz1 = Mathf.Cos(angle) * 2.1f + seedOffset;
            float nz2 = Mathf.Sin(angle) * 2.1f + seedOffset;
            float edgeNoise = Mathf.PerlinNoise(nz1, nz2);

            for (int ix = 0; ix < xCount; ix++)
            {
                float d = distances[ix];

                // Ondulamos el borde interior para evitar una línea recta de regla junto al carril
                float wobble = Mathf.Exp(-d * 0.45f) * (edgeNoise - 0.5f) * innerEdgeWobble;
                float x = sideSign * (trackHalfWidth + d + wobble);

                float fieldNoise = Mathf.PerlinNoise(d * 0.14f + nz1, nz2 * 1.3f);
                float yOffset = EvaluateBankHeight(d, edgeNoise, fieldNoise);
                float y = groundSurfaceY + yOffset;

                vertices.Add(new Vector3(x, y, z));
                uvs.Add(new Vector2(x * uvScale, z * uvScale));
            }
        }

        for (int iz = 0; iz < lengthSegments; iz++)
        {
            int row0 = iz * xCount;
            int row1 = (iz + 1) * xCount;

            for (int ix = 0; ix < xCount - 1; ix++)
            {
                int bl = row0 + ix;
                int br = row0 + ix + 1;
                int fl = row1 + ix;
                int fr = row1 + ix + 1;

                if (sideSign > 0f)
                {
                    triangles.Add(bl);
                    triangles.Add(fl);
                    triangles.Add(fr);

                    triangles.Add(bl);
                    triangles.Add(fr);
                    triangles.Add(br);
                }
                else
                {
                    triangles.Add(bl);
                    triangles.Add(fr);
                    triangles.Add(fl);

                    triangles.Add(bl);
                    triangles.Add(br);
                    triangles.Add(fr);
                }
            }
        }

        Mesh mesh = mf.sharedMesh;
        if (mesh == null)
        {
            mesh = new Mesh();
            mesh.name = childName + "_Mesh";
            mf.sharedMesh = mesh;
        }
        else
        {
            mesh.Clear();
        }

        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
    }

    float EvaluateBankHeight(float d, float edgeNoise, float fieldNoise)
    {
        float crestPeak = bankHeight * (0.78f + 0.44f * edgeNoise);

        if (d <= bankCrestWidth)
        {
            float t = Mathf.Clamp01(d / bankCrestWidth);
            float smoothRise = t * t * (3f - 2f * t);
            return Mathf.Lerp(-0.04f, crestPeak, smoothRise);
        }
        else if (d <= bankCrestWidth * 2.4f)
        {
            float t = Mathf.Clamp01((d - bankCrestWidth) / (bankCrestWidth * 1.4f));
            float smoothFall = t * t * (3f - 2f * t);
            float baseField = (bankHeight * 0.55f) + (fieldNoise - 0.5f) * forestHillsHeight;
            return Mathf.Lerp(crestPeak, baseField, smoothFall);
        }
        else
        {
            return (bankHeight * 0.55f) + (fieldNoise - 0.5f) * forestHillsHeight;
        }
    }
}