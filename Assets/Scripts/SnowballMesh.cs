using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class SnowballMesh : MonoBehaviour
{
    [Header("Tamaño y Detalle")]
    public float radius = 2.4f;                 // Radio de la bola de nieve
    [Range(2, 4)]
    public int subdivisions = 3;                // Nivel de detalle (3 = 1.280 triángulos)

    [Header("Relieve de Nieve Compactada")]
    [Range(0f, 0.25f)]
    public float lumpiness = 0.11f;             // Altura de los bultos de nieve
    public float lumpFrequency = 2.6f;          // Cantidad de bultos por superficie
    public float textureTiling = 3f;            // Repetición de la textura de nieve
    public float seed = 2.3f;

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
            BuildSnowball();
        }
    }

    public void BuildSnowball()
    {
        MeshFilter mf = GetComponent<MeshFilter>();
        Mesh mesh = mf.sharedMesh;
        if (mesh == null)
        {
            mesh = new Mesh();
            mesh.name = "SculptedSnowballMesh";
            mf.sharedMesh = mesh;
        }
        else
        {
            mesh.Clear();
        }

        // 1. Creamos una icoesfera base (sin deformaciones en los polos al rodar)
        List<Vector3> vertices = new List<Vector3>();
        List<int> triangles = new List<int>();
        Dictionary<long, int> middlePointCache = new Dictionary<long, int>();

        float t = (1f + Mathf.Sqrt(5f)) * 0.5f;

        AddUnitVertex(vertices, new Vector3(-1f,  t,  0f));
        AddUnitVertex(vertices, new Vector3( 1f,  t,  0f));
        AddUnitVertex(vertices, new Vector3(-1f, -t,  0f));
        AddUnitVertex(vertices, new Vector3( 1f, -t,  0f));

        AddUnitVertex(vertices, new Vector3( 0f, -1f,  t));
        AddUnitVertex(vertices, new Vector3( 0f,  1f,  t));
        AddUnitVertex(vertices, new Vector3( 0f, -1f, -t));
        AddUnitVertex(vertices, new Vector3( 0f,  1f, -t));

        AddUnitVertex(vertices, new Vector3( t,  0f, -1f));
        AddUnitVertex(vertices, new Vector3( t,  0f,  1f));
        AddUnitVertex(vertices, new Vector3(-t,  0f, -1f));
        AddUnitVertex(vertices, new Vector3(-t,  0f,  1f));

        int[] baseFaces = new int[]
        {
            0, 11, 5,   0, 5, 1,    0, 1, 7,    0, 7, 10,   0, 10, 11,
            1, 5, 9,    5, 11, 4,   11, 10, 2,  10, 7, 6,   7, 1, 8,
            3, 9, 4,    3, 4, 2,    3, 2, 6,    3, 6, 8,    3, 8, 9,
            4, 9, 5,    2, 4, 11,   6, 2, 10,   8, 6, 7,    9, 8, 1
        };
        triangles.AddRange(baseFaces);

        // 2. Subdividimos los triángulos para redondear la forma
        for (int s = 0; s < subdivisions; s++)
        {
            List<int> nextTriangles = new List<int>(triangles.Count * 4);
            for (int i = 0; i < triangles.Count; i += 3)
            {
                int v1 = triangles[i];
                int v2 = triangles[i + 1];
                int v3 = triangles[i + 2];

                int a = GetMiddlePoint(v1, v2, vertices, middlePointCache);
                int b = GetMiddlePoint(v2, v3, vertices, middlePointCache);
                int c = GetMiddlePoint(v3, v1, vertices, middlePointCache);

                nextTriangles.Add(v1); nextTriangles.Add(a); nextTriangles.Add(c);
                nextTriangles.Add(v2); nextTriangles.Add(b); nextTriangles.Add(a);
                nextTriangles.Add(v3); nextTriangles.Add(c); nextTriangles.Add(b);
                nextTriangles.Add(a);  nextTriangles.Add(b); nextTriangles.Add(c);
            }
            triangles = nextTriangles;
        }

        // 3. Esculpimos los bultos de nieve compactada y calculamos coordenadas UV
        Vector2[] uvs = new Vector2[vertices.Count];
        for (int i = 0; i < vertices.Count; i++)
        {
            Vector3 dir = vertices[i].normalized;

            float wave1 = Mathf.Sin(dir.x * lumpFrequency + seed)
                        * Mathf.Cos(dir.y * lumpFrequency - seed)
                        * Mathf.Sin(dir.z * lumpFrequency + seed * 0.5f);

            float wave2 = Mathf.Cos((dir.x + dir.z) * lumpFrequency * 1.8f - seed)
                        * Mathf.Sin((dir.y - dir.x) * lumpFrequency * 1.6f + seed);

            float displacement = 1f + (wave1 * 0.65f + wave2 * 0.35f) * lumpiness;
            vertices[i] = dir * (radius * displacement);

            float u = (Mathf.Atan2(dir.z, dir.x) / (2f * Mathf.PI) + 0.5f) * textureTiling;
            float v = (Mathf.Asin(Mathf.Clamp(dir.y, -1f, 1f)) / Mathf.PI + 0.5f) * textureTiling;
            uvs[i] = new Vector2(u, v);
        }

        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
    }

    int AddUnitVertex(List<Vector3> vertices, Vector3 p)
    {
        vertices.Add(p.normalized);
        return vertices.Count - 1;
    }

    int GetMiddlePoint(int p1, int p2, List<Vector3> vertices, Dictionary<long, int> cache)
    {
        long smaller = Mathf.Min(p1, p2);
        long greater = Mathf.Max(p1, p2);
        long key = (smaller << 32) + greater;

        if (cache.TryGetValue(key, out int ret))
        {
            return ret;
        }

        Vector3 middle = (vertices[p1] + vertices[p2]) * 0.5f;
        int index = AddUnitVertex(vertices, middle);
        cache.Add(key, index);
        return index;
    }
}