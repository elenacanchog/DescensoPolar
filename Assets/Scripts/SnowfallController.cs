using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(ParticleSystem))]
public class SnowfallController : MonoBehaviour
{
    [Header("Cantidad y Tamaño de los Copos")]
    [Range(50, 1200)]
    public int snowDensity = 420;           // Copos por segundo
    public float minFlakeSize = 0.05f;      // Copos lejanos y finos
    public float maxFlakeSize = 0.15f;      // Copos más cercanos

    [Header("Caída y Brisa Nocturna")]
    public float minFallSpeed = 1.6f;       // Velocidad mínima de caída
    public float maxFallSpeed = 3.4f;       // Velocidad máxima de caída
    [Range(0f, 2f)]
    public float windTurbulence = 0.65f;    // Vaivén suave en el aire
    public float sideWind = -0.35f;         // Ligera corriente lateral

    [Header("Área de Cobertura frente a la Cámara")]
    public Transform targetCamera;          // Si se deja vacío, sigue a Main Camera
    public float forwardOffset = 22f;       // Distancia por delante de la cámara
    public float heightOffset = 9f;         // Altura desde donde nacen los copos
    public Vector3 boxSize = new Vector3(42f, 12f, 52f);

    [Header("Colores de la Nieve")]
    public Color moonSnowColor = new Color(0.90f, 0.96f, 1.0f, 0.85f);
    public Color auroraTintSnowColor = new Color(0.76f, 0.98f, 0.94f, 0.65f);

    private ParticleSystem ps;
    private ParticleSystemRenderer psRenderer;
    private Texture2D snowflakeTexture;
    private Material snowMaterial;
    private bool needsConfigure = true;

    void OnEnable()
    {
        ps = GetComponent<ParticleSystem>();
        psRenderer = GetComponent<ParticleSystemRenderer>();
        needsConfigure = true;
    }

    void OnValidate()
    {
        needsConfigure = true;
    }

    void Update()
    {
        if (needsConfigure)
        {
            needsConfigure = false;
            ConfigureSnowSystem();
        }
    }

    void LateUpdate()
    {
        if (targetCamera == null && Camera.main != null)
        {
            targetCamera = Camera.main.transform;
        }

        if (targetCamera != null)
        {
            // Mantenemos el volumen de nieve centrado en X sobre la pista y avanzando con la cámara en Z
            Vector3 camPos = targetCamera.position;
            transform.position = new Vector3(0f, camPos.y + heightOffset, camPos.z + forwardOffset);
        }
    }

    public void ConfigureSnowSystem()
    {
        if (ps == null) ps = GetComponent<ParticleSystem>();
        if (psRenderer == null) psRenderer = GetComponent<ParticleSystemRenderer>();

        EnsureSmoothSnowMaterial();

        // 1. Configuración principal: espacio mundial para atravesar los copos al avanzar
        var main = ps.main;
        main.loop = true;
        main.prewarm = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 3500;
        main.startLifetime = new ParticleSystem.MinMaxCurve(4.5f, 7.5f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.4f);
        main.startSize = new ParticleSystem.MinMaxCurve(minFlakeSize, maxFlakeSize);
        main.startColor = new ParticleSystem.MinMaxGradient(moonSnowColor, auroraTintSnowColor);
        main.gravityModifier = 0f;

        // 2. Emisión continua
        var emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = snowDensity;

        // 3. Volumen amplio que cubre el carril y los bosques laterales
        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = boxSize;

        // 4. Velocidad constante de caída + ligera brisa lateral
        var velocity = ps.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = new ParticleSystem.MinMaxCurve(sideWind - 0.25f, sideWind + 0.25f);
        velocity.y = new ParticleSystem.MinMaxCurve(-maxFallSpeed, -minFallSpeed);
        velocity.z = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);

        // 5. Turbulencia orgánica para que los copos floten suavemente
        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = windTurbulence;
        noise.frequency = 0.35f;
        noise.scrollSpeed = 0.35f;
        noise.damping = true;
        noise.quality = ParticleSystemNoiseQuality.Medium;

        // 6. Aparición y desaparición suave para que ningún copo aparezca o corte de golpe
        var colorOverLifetime = ps.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient fadeGradient = new Gradient();
        fadeGradient.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(Color.white, 0.0f),
                new GradientColorKey(Color.white, 1.0f)
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(0.0f, 0.0f),
                new GradientAlphaKey(1.0f, 0.12f),
                new GradientAlphaKey(1.0f, 0.78f),
                new GradientAlphaKey(0.0f, 1.0f)
            }
        );
        colorOverLifetime.color = new ParticleSystem.MinMaxGradient(fadeGradient);

        // 7. Renderizado nítido con nuestro material circular suave
        psRenderer.renderMode = ParticleSystemRenderMode.Billboard;
        psRenderer.sharedMaterial = snowMaterial;
        psRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        psRenderer.receiveShadows = false;

        if (!ps.isPlaying)
        {
            ps.Play();
        }
    }

    void EnsureSmoothSnowMaterial()
    {
        if (snowflakeTexture == null)
        {
            int size = 128;
            snowflakeTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            snowflakeTexture.name = "ProceduralSnowflakeTex";
            snowflakeTexture.wrapMode = TextureWrapMode.Clamp;
            snowflakeTexture.filterMode = FilterMode.Bilinear;

            float half = (size - 1) * 0.5f;
            Color[] pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);

                    // Centro nítido con caída suave hacia los bordes (sin píxeles cuadrados)
                    float alpha = 0f;
                    if (dist < 1f)
                    {
                        float softEdge = Mathf.Pow(1f - dist, 2.3f);
                        float crispCore = Mathf.SmoothStep(0.35f, 0.0f, dist) * 0.35f;
                        alpha = Mathf.Clamp01(softEdge + crispCore);
                    }

                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            snowflakeTexture.SetPixels(pixels);
            snowflakeTexture.Apply();
        }

        if (snowMaterial == null)
        {
            Shader urpParticleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (urpParticleShader == null)
            {
                urpParticleShader = Shader.Find("Particles/Standard Unlit");
            }

            snowMaterial = new Material(urpParticleShader);
            snowMaterial.name = "ProceduralSnowflakeMat";

            // Configuramos transparencia limpia en URP
            if (snowMaterial.HasProperty("_Surface"))
            {
                snowMaterial.SetFloat("_Surface", 1f);
                snowMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            }
            if (snowMaterial.HasProperty("_Blend"))
            {
                snowMaterial.SetFloat("_Blend", 0f);
            }
            snowMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            snowMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            snowMaterial.SetInt("_ZWrite", 0);
            snowMaterial.renderQueue = 3000;
        }

        if (snowMaterial.HasProperty("_BaseMap"))
        {
            snowMaterial.SetTexture("_BaseMap", snowflakeTexture);
        }
        if (snowMaterial.HasProperty("_MainTex"))
        {
            snowMaterial.SetTexture("_MainTex", snowflakeTexture);
        }
        if (snowMaterial.HasProperty("_BaseColor"))
        {
            snowMaterial.SetColor("_BaseColor", Color.white);
        }
    }
}