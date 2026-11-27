using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
public class AuroraGenerator : MonoBehaviour
{
    [Header("Material de la Aurora")]
    public Material auroraMaterial;

    [Header("Ajustes Globales en el Cielo")]
    public float distanceOffset = 0f;     // Aleja (+) o acerca (-) todas las cortinas
    public float heightOffset = 0f;       // Sube (+) o baja (-) todas las cortinas en el cielo
    [Range(0.5f, 1.8f)]
    public float widthMultiplier = 1f;    // Ancho horizontal de las bandas

    [Header("Seguimiento de Cámara")]
    public Transform targetToFollow;      // Si se deja vacío, sigue automáticamente a Main Camera

    private bool needsRebuild = true;

    private struct RibbonConfig
    {
        public string name;
        public float distanceZ;
        public float baseY;
        public float width;
        public float height;
        public float waveCycles;
        public float waveDepth;
        public float tiltAngle;
        public Color vertexTint;
    }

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
            BuildAuroraCurtains();
        }
    }

    void LateUpdate()
    {
        if (targetToFollow == null && Camera.main != null)
        {
            targetToFollow = Camera.main.transform;
        }

        if (targetToFollow != null)
        {
            // Mantenemos las auroras siempre a la misma distancia en el horizonte frente a la cámara
            transform.position = new Vector3(0f, 0f, targetToFollow.position.z);
        }
    }

    public void BuildAuroraCurtains()
    {
        RibbonConfig[] ribbons = new RibbonConfig[]
        {
            // Cortina principal cercana: arco amplio y brillante
            new RibbonConfig
            {
                name = "CortinaAurora_Principal",
                distanceZ = 155f,
                baseY = 18f,
                width = 250f,
                height = 38f,
                waveCycles = 1.6f,
                waveDepth = 22f,
                tiltAngle = -14f,
                vertexTint = new Color(0.95f, 1.0f, 0.98f, 0.95f)
            },
            // Segunda cortina intermedia: desplazada hacia un lado con más tono turquesa/violeta
            new RibbonConfig
            {
                name = "CortinaAurora_Media",
                distanceZ = 195f,
                baseY = 24f,
                width = 300f,
                height = 46f,
                waveCycles = 2.2f,
                waveDepth = 28f,
                tiltAngle = -18f,
                vertexTint = new Color(0.82f, 0.92f, 1.0f, 0.78f)
            },
            // Cortina alta lejana: halo suave en la parte superior del cielo
            new RibbonConfig
            {
                name = "CortinaAurora_Alta",
                distanceZ = 240f,
                baseY = 30f,
                width = 350f,
                height = 54f,
                waveCycles = 1.2f,
                waveDepth = 34f,
                tiltAngle = -22f,
                vertexTint = new Color(0.90f, 0.78f, 1.0f, 0.62f)
            }
        };

        for (int i = 0; i < ribbons.Length; i++)
        {
            CreateOrUpdateRibbon(ribbons[i], i * 1.9f);
        }
    }

    void CreateOrUpdateRibbon(RibbonConfig cfg, float phaseOffset)
    {
        Transform child = transform.Find(cfg.name);
        if (child == null)
        {
            GameObject go = new GameObject(cfg.name);
            go.transform.SetParent(transform, false);
            child = go.transform;
        }

        child.localPosition = new Vector3(0f, cfg.baseY + heightOffset, cfg.distanceZ + distanceOffset);
        child.localRotation = Quaternion.Euler(cfg.tiltAngle, 0f, 0f);
        child.localScale = Vector3.one;

        MeshFilter mf = child.GetComponent<MeshFilter>();
        if (mf == null) mf = child.gameObject.AddComponent<MeshFilter>();

        MeshRenderer mr = child.GetComponent<MeshRenderer>();
        if (mr == null) mr = child.gameObject.AddComponent<MeshRenderer>();

        if (auroraMaterial != null)
        {
            mr.sharedMaterial = auroraMaterial;
        }
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;

        int segmentsX = 64;
        int segmentsY = 8;

        int cols = segmentsX + 1;
        int rows = segmentsY + 1;

        List<Vector3> vertices = new List<Vector3>(cols * rows);
        List<Vector2> uvs = new List<Vector2>(cols * rows);
        List<Color> colors = new List<Color>(cols * rows);
        List<int> triangles = new List<int>(segmentsX * segmentsY * 6);

        float totalWidth = cfg.width * widthMultiplier;

        for (int iy = 0; iy < rows; iy++)
        {
            float v = (float)iy / segmentsY;
            float y = v * cfg.height;

            for (int ix = 0; ix < cols; ix++)
            {
                float u = (float)ix / segmentsX;
                float x = (u - 0.5f) * totalWidth;

                // Curvatura en arco suave + ondulación en S para dar volumen 3D
                float archZ = Mathf.Pow((u - 0.5f) * 2f, 2f) * -28f;
                float waveZ = Mathf.Sin(u * Mathf.PI * 2f * cfg.waveCycles + phaseOffset) * cfg.waveDepth;
                float z = archZ + waveZ;

                vertices.Add(new Vector3(x, y, z));
                uvs.Add(new Vector2(u, v));
                colors.Add(cfg.vertexTint);
            }
        }

        for (int iy = 0; iy < segmentsY; iy++)
        {
            int row0 = iy * cols;
            int row1 = (iy + 1) * cols;

            for (int ix = 0; ix < segmentsX; ix++)
            {
                int bl = row0 + ix;
                int br = row0 + ix + 1;
                int tl = row1 + ix;
                int tr = row1 + ix + 1;

                triangles.Add(bl);
                triangles.Add(tl);
                triangles.Add(tr);

                triangles.Add(bl);
                triangles.Add(tr);
                triangles.Add(br);
            }
        }

        Mesh mesh = mf.sharedMesh;
        if (mesh == null)
        {
            mesh = new Mesh();
            mesh.name = cfg.name + "_Mesh";
            mf.sharedMesh = mesh;
        }
        else
        {
            mesh.Clear();
        }

        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.SetColors(colors);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
    }
}