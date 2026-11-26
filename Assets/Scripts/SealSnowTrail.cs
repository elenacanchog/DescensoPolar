using System.Collections.Generic;
using UnityEngine;

public class SealSnowTrail : MonoBehaviour
{
    [Header("Dimensiones del Surco 3D")]
    public float furrowHalfWidth = 0.62f;    // Semiancho total (surco + lomos laterales)
    public float ridgeHeight = 0.075f;       // Altura de los lomos de nieve empujada a los lados
    public float trailDuration = 1.8f;       // Segundos que tarda el relieve en fundirse atrás
    public float minSegmentDistance = 0.22f; // Distancia entre cortes de la malla (suavidad)

    [Header("Detección del Suelo")]
    public float maxGroundDistance = 0.85f;

    private struct TrailSlice
    {
        public Vector3 centerPos;
        public Vector3 rightDir;
        public float spawnTime;
        public bool connectedToPrevious;
    }

    // Perfil transversal de 7 puntos (de izquierda a derecha):
    // Borde bajo suelo -> Cresta izquierda -> Canal central -> Cresta derecha -> Borde bajo suelo
    private static readonly float[] ProfileX = { -1.00f, -0.68f, -0.38f, 0.00f, 0.38f, 0.68f, 1.00f };
    private static readonly float[] ProfileY = { -0.35f,  1.00f,  0.14f, 0.04f, 0.14f, 1.00f, -0.35f };
    private const int VertsPerSlice = 7;

    private SealController sealController;
    private GameObject meshHolder;
    private MeshFilter meshFilter;
    private MeshRenderer meshRenderer;
    private Mesh wakeMesh;

    private readonly List<TrailSlice> slices = new List<TrailSlice>();
    private readonly List<Vector3> vertices = new List<Vector3>();
    private readonly List<Vector2> uvs = new List<Vector2>();
    private readonly List<int> triangles = new List<int>();

    private bool materialInitialized = false;
    private Vector2 worldUvScale = new Vector2(0.2f, 0.2f);
    private bool wasGroundedLastFrame = false;

    void Awake()
    {
        sealController = GetComponentInParent<SealController>();

        // Desactivamos el TrailRenderer anterior para no dejar rastros duplicados
        TrailRenderer oldTrail = GetComponent<TrailRenderer>();
        if (oldTrail != null) oldTrail.enabled = false;

        // Creamos el objeto en el origen del mundo (0,0,0) para construir la malla sin desfases
        meshHolder = new GameObject("MallaSurcoNieve");
        meshHolder.transform.position = Vector3.zero;
        meshHolder.transform.rotation = Quaternion.identity;
        meshHolder.transform.localScale = Vector3.one;

        meshFilter = meshHolder.AddComponent<MeshFilter>();
        meshRenderer = meshHolder.AddComponent<MeshRenderer>();
        meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        meshRenderer.receiveShadows = true;

        wakeMesh = new Mesh();
        wakeMesh.name = "SnowFurrowMesh";
        wakeMesh.MarkDynamic();
        meshFilter.mesh = wakeMesh;
    }

    void OnDestroy()
    {
        if (meshHolder != null)
        {
            Destroy(meshHolder);
        }
    }

    void LateUpdate()
    {
        if (sealController == null) return;

        float now = Time.time;

        // Eliminamos los tramos antiguos que ya se han fundido en la nieve
        while (slices.Count > 0 && (now - slices[0].spawnTime) > trailDuration)
        {
            slices.RemoveAt(0);
        }

        Vector3 sealPos = sealController.transform.position;

        // Detectamos la altura exacta de la nieve justo debajo de la barriga de la foca
        bool hasGroundBelow = Physics.Raycast(
            sealPos + Vector3.up * 0.5f,
            Vector3.down,
            out RaycastHit hit,
            0.5f + maxGroundDistance
        );

        bool isPlaying = GameManager.instance == null ||
                         (GameManager.instance.hasStarted && !GameManager.instance.isGameOver);
        bool onSnow = isPlaying && hasGroundBelow && sealController.IsGrounded();

        if (onSnow)
        {
            if (!materialInitialized && hit.collider != null)
            {
                SyncWithFloorMaterial(hit.collider);
            }

            Vector3 samplePos = new Vector3(sealPos.x, hit.point.y, sealPos.z - 0.15f);

            if (!wasGroundedLastFrame || slices.Count == 0)
            {
                // Primer punto al empezar a deslizarse o justo al aterrizar de un salto
                slices.Add(new TrailSlice
                {
                    centerPos = samplePos,
                    rightDir = Vector3.right,
                    spawnTime = now,
                    connectedToPrevious = false
                });
            }
            else
            {
                TrailSlice last = slices[slices.Count - 1];
                Vector3 delta = samplePos - last.centerPos;
                delta.y = 0f;

                if (delta.sqrMagnitude >= minSegmentDistance * minSegmentDistance)
                {
                    Vector3 forwardDir = delta.normalized;
                    Vector3 rightDir = new Vector3(forwardDir.z, 0f, -forwardDir.x);

                    // Suavizamos la orientación del tramo anterior si era el inicio del surco
                    if (!last.connectedToPrevious)
                    {
                        last.rightDir = rightDir;
                        slices[slices.Count - 1] = last;
                    }

                    slices.Add(new TrailSlice
                    {
                        centerPos = samplePos,
                        rightDir = rightDir,
                        spawnTime = now,
                        connectedToPrevious = true
                    });
                }
            }
        }

        wasGroundedLastFrame = onSnow;
        RebuildMesh(now);
    }

    void SyncWithFloorMaterial(Collider groundCollider)
    {
        Renderer floorRenderer = groundCollider.GetComponent<Renderer>();
        if (floorRenderer != null && floorRenderer.sharedMaterial != null)
        {
            Material floorMat = floorRenderer.sharedMaterial;
            Material wakeMat = new Material(floorMat);

            // Tinte muy sutil para que el canal aplastado contraste con la nieve intacta
            Color baseTint = floorMat.HasProperty("_BaseColor")
                ? floorMat.GetColor("_BaseColor")
                : Color.white;
            Color furrowTint = new Color(baseTint.r * 0.89f, baseTint.g * 0.93f, baseTint.b * 0.98f, 1f);

            if (wakeMat.HasProperty("_BaseColor")) wakeMat.SetColor("_BaseColor", furrowTint);
            wakeMat.color = furrowTint;

            // Calculamos la escala exacta de repetición de la textura sobre el suelo
            Vector3 floorSize = groundCollider.bounds.size;
            Vector2 tiling = floorMat.HasProperty("_BaseMap")
                ? floorMat.GetTextureScale("_BaseMap")
                : floorMat.mainTextureScale;

            if (floorSize.x > 0.01f && floorSize.z > 0.01f)
            {
                worldUvScale = new Vector2(tiling.x / floorSize.x, tiling.y / floorSize.z);
            }

            meshRenderer.material = wakeMat;
            materialInitialized = true;
        }
    }

    void RebuildMesh(float now)
    {
        vertices.Clear();
        uvs.Clear();
        triangles.Clear();

        if (slices.Count < 2)
        {
            wakeMesh.Clear();
            return;
        }

        for (int i = 0; i < slices.Count; i++)
        {
            TrailSlice slice = slices[i];
            float ageRatio = Mathf.Clamp01((now - slice.spawnTime) / trailDuration);

            // Suavizado en los extremos para que ni el inicio ni el final tengan cortes bruscos
            float startTaper = (!slice.connectedToPrevious) ? 0.15f : 1f;
            if (i > 0 && !slices[i - 1].connectedToPrevious) startTaper = 0.65f;

            float endFade = 1f - Mathf.Pow(ageRatio, 1.6f);
            float heightScale = ridgeHeight * startTaper * endFade;

            // Al envejecer, el surco entero se hunde suavemente bajo la superficie de la nieve
            float sinkOffset = (ageRatio > 0.55f)
                ? -Mathf.InverseLerp(0.55f, 1f, ageRatio) * 0.035f
                : 0f;

            for (int c = 0; c < VertsPerSlice; c++)
            {
                float lateralOffset = ProfileX[c] * furrowHalfWidth;
                float verticalOffset = (ProfileY[c] * heightScale) + sinkOffset;

                Vector3 worldVert = slice.centerPos
                                  + (slice.rightDir * lateralOffset)
                                  + (Vector3.up * verticalOffset);

                vertices.Add(worldVert);
                uvs.Add(new Vector2(worldVert.x * worldUvScale.x, worldVert.z * worldUvScale.y));
            }
        }

        // Conectamos cada pareja de cortes consecutivos con triángulos orientados hacia arriba
        for (int i = 0; i < slices.Count - 1; i++)
        {
            if (!slices[i + 1].connectedToPrevious) continue;

            int rowBack = i * VertsPerSlice;
            int rowFront = (i + 1) * VertsPerSlice;

            for (int c = 0; c < VertsPerSlice - 1; c++)
            {
                int bl = rowBack + c;
                int br = rowBack + c + 1;
                int fl = rowFront + c;
                int fr = rowFront + c + 1;

                triangles.Add(bl);
                triangles.Add(fl);
                triangles.Add(fr);

                triangles.Add(bl);
                triangles.Add(fr);
                triangles.Add(br);
            }
        }

        wakeMesh.Clear();
        if (triangles.Count > 0)
        {
            wakeMesh.SetVertices(vertices);
            wakeMesh.SetUVs(0, uvs);
            wakeMesh.SetTriangles(triangles, 0);
            wakeMesh.RecalculateNormals();
            wakeMesh.RecalculateBounds();
        }
    }
}