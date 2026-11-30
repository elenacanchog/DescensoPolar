using UnityEngine;

public class SnowballPursuit : MonoBehaviour
{
    [Header("Frecuencia de Aparición")]
    public float firstSpawnDelay = 7f;      // Segundos tras empezar hasta la primera bola
    public float minSpawnInterval = 11f;    // Tiempo mínimo entre bolas
    public float maxSpawnInterval = 17f;    // Tiempo máximo entre bolas
    public bool snowballEnabled = true;

    [Header("Aviso y Velocidad")]
    public float warningDuration = 1.8f;    // Segundos de aviso antes de entrar en pantalla
    public float extraSpeedOverSeal = 4.8f; // Velocidad extra respecto a la foca
    public float entryBackDistance = 8.2f;  // Distancia detrás de la foca donde entra en pantalla
    public float maxAheadDistance = 32f;    // Distancia por delante a la que desaparece si la esquivas

    private enum State { Waiting, Warning, Rolling, PassingAfterHit, Shattering }
    private State currentState = State.Waiting;

    private SealController player;
    private MeshRenderer meshRenderer;
    private SphereCollider sphereCollider;
    private SnowballMesh snowballMesh;

    private float stateTimer;
    private float shatterDuration = 0.12f;
    private Vector3 shatterStartPos;
    private Vector3 shatterEndPos;

    private float lockedTargetX;
    private float warningParticleTimer;
    private float trailParticleTimer;

    private Texture2D warningBgTex;
    private GUIStyle warningStyle;
    private Mesh cachedSphereMesh;
    private Material cachedSnowParticleMat;

    void Start()
    {
        player = FindAnyObjectByType<SealController>();
        meshRenderer = GetComponent<MeshRenderer>();
        sphereCollider = GetComponent<SphereCollider>();
        snowballMesh = GetComponent<SnowballMesh>();

        ApplyGameSettings();
    }

    void OnDestroy()
    {
        if (warningBgTex != null)
        {
            Destroy(warningBgTex);
        }
        if (cachedSnowParticleMat != null)
        {
            Destroy(cachedSnowParticleMat);
        }
    }

    void Update()
    {
        if (player == null)
        {
            player = FindAnyObjectByType<SealController>();
            if (player == null) return;
        }

        if (GameManager.instance != null && (!GameManager.instance.hasStarted || GameManager.instance.isGameOver))
        {
            if (currentState != State.Waiting)
            {
                EnterWaitingState(firstSpawnDelay);
            }
            return;
        }

        float radius = (snowballMesh != null) ? snowballMesh.radius : 1.25f;

        if (currentState == State.Waiting)
        {
            if (!snowballEnabled) return;
            stateTimer -= Time.deltaTime;
            if (stateTimer <= 0f)
            {
                StartWarning();
            }
        }
        else if (currentState == State.Warning)
        {
            stateTimer -= Time.deltaTime;

            // Sigue la posición X exacta de la foca mientras está detrás de cámara
            lockedTargetX = Mathf.Clamp(player.transform.position.x, -5.5f, 5.5f);
            transform.position = new Vector3(
                lockedTargetX,
                radius * 0.92f,
                player.transform.position.z - (entryBackDistance + 2.5f)
            );

            // Lanza nieve visible detrás de la foca en el borde inferior de la vista
            warningParticleTimer -= Time.deltaTime;
            if (warningParticleTimer <= 0f)
            {
                warningParticleTimer = 0.12f;
                Vector3 edgePos = new Vector3(lockedTargetX, 0.2f, player.transform.position.z - 4.5f);
                SpawnSnowBurst(edgePos, 8, 0.45f, 2.8f, 0.14f, 0.30f);
            }

            if (stateTimer <= 0f)
            {
                StartRolling(radius);
            }
        }
        else if (currentState == State.Rolling || currentState == State.PassingAfterHit)
        {
            float extra = (currentState == State.PassingAfterHit) ? (extraSpeedOverSeal + 7f) : extraSpeedOverSeal;
            float rollSpeed = player.CurrentForwardSpeed + extra;

            Vector3 pos = transform.position;
            pos.x = lockedTargetX;
            pos.y = radius * 0.92f;
            pos.z += rollSpeed * Time.deltaTime;
            transform.position = pos;

            float angularDegrees = (rollSpeed / Mathf.Max(0.2f, radius)) * Mathf.Rad2Deg * Time.deltaTime;
            transform.Rotate(Vector3.right, angularDegrees, Space.World);

            trailParticleTimer -= Time.deltaTime;
            if (trailParticleTimer <= 0f)
            {
                trailParticleTimer = 0.08f;
                Vector3 basePos = new Vector3(pos.x, 0.15f, pos.z - radius * 0.5f);
                SpawnSnowBurst(basePos, 5, radius * 0.7f, 2.8f, 0.12f, 0.26f);
            }

            if (currentState == State.PassingAfterHit)
            {
                stateTimer -= Time.deltaTime;
                if (stateTimer <= 0f)
                {
                    SpawnSnowballShatter(pos, radius);
                    EnterWaitingState(Random.Range(minSpawnInterval, maxSpawnInterval));
                }
                return;
            }

            if (pos.z > player.transform.position.z + maxAheadDistance)
            {
                SpawnSnowballShatter(pos, radius);
                EnterWaitingState(Random.Range(minSpawnInterval, maxSpawnInterval));
            }
        }
        else if (currentState == State.Shattering)
        {
            // Se aplasta brevemente contra el obstáculo mientras suelta los trozos de nieve
            stateTimer += Time.deltaTime;
            float t = Mathf.Clamp01(stateTimer / shatterDuration);
            float ease = 1f - Mathf.Pow(1f - t, 2f);

            transform.position = Vector3.Lerp(shatterStartPos, shatterEndPos, ease);
            transform.localScale = new Vector3(
                Mathf.Lerp(1f, 1.35f, ease) * (1f - ease),
                Mathf.Lerp(1f, 1.25f, ease) * (1f - ease),
                Mathf.Lerp(1f, 0.25f, ease) * (1f - ease)
            );

            if (t >= 1f)
            {
                EnterWaitingState(Random.Range(minSpawnInterval, maxSpawnInterval));
            }
        }
    }

    void OnGUI()
    {
        if (currentState != State.Warning || player == null || Camera.main == null) return;
        if (GameManager.instance != null && (!GameManager.instance.hasStarted || GameManager.instance.isGameOver)) return;

        float boxHeight = Mathf.Max(46f, Screen.height * 0.075f);
        float boxWidth = Mathf.Max(290f, boxHeight * 6.3f);
        int fontSize = Mathf.Max(18, Mathf.RoundToInt(boxHeight * 0.44f));

        EnsureWarningStyle(fontSize);

        Vector3 worldWarningPoint = new Vector3(lockedTargetX, 0.2f, player.transform.position.z - 4.5f);
        Vector3 screenPos = Camera.main.WorldToScreenPoint(worldWarningPoint);

        float clampedX = Mathf.Clamp(screenPos.x - (boxWidth * 0.5f), 16f, Screen.width - boxWidth - 16f);
        float bottomY = Screen.height - boxHeight - Mathf.Max(26f, Screen.height * 0.045f);

        float pulse = 0.72f + 0.28f * Mathf.Sin(Time.time * 18f);
        Color prevColor = GUI.color;

        float border = 3f;
        GUI.color = new Color(1f, 1f, 1f, pulse);
        GUI.DrawTexture(new Rect(clampedX - border, bottomY - border, boxWidth + border * 2f, boxHeight + border * 2f), warningBgTex);

        GUI.color = new Color(0.92f, 0.16f, 0.12f, Mathf.Clamp01(pulse + 0.15f));
        GUI.DrawTexture(new Rect(clampedX, bottomY, boxWidth, boxHeight), warningBgTex);

        GUI.color = Color.white;
        GUI.Label(new Rect(clampedX, bottomY, boxWidth, boxHeight), "▲ ¡BOLA DE NIEVE! ▲", warningStyle);

        GUI.color = prevColor;
    }

    void EnsureWarningStyle(int fontSize)
    {
        if (warningBgTex == null)
        {
            warningBgTex = new Texture2D(1, 1);
            warningBgTex.SetPixel(0, 0, Color.white);
            warningBgTex.Apply();
        }

        if (warningStyle == null)
        {
            warningStyle = new GUIStyle(GUI.skin.label);
            warningStyle.alignment = TextAnchor.MiddleCenter;
            warningStyle.fontStyle = FontStyle.Bold;
            warningStyle.normal.textColor = Color.white;
        }
        warningStyle.fontSize = fontSize;
    }

    void EnterWaitingState(float delay)
    {
        currentState = State.Waiting;
        stateTimer = delay;
        transform.localScale = Vector3.one;

        if (meshRenderer != null) meshRenderer.enabled = false;
        if (sphereCollider != null) sphereCollider.enabled = false;
    }

    void StartWarning()
    {
        currentState = State.Warning;
        stateTimer = warningDuration;
        warningParticleTimer = 0f;
        lockedTargetX = player.transform.position.x;
        transform.localScale = Vector3.one;

        if (meshRenderer != null) meshRenderer.enabled = false;
        if (sphereCollider != null) sphereCollider.enabled = false;
    }

    void StartRolling(float radius)
    {
        currentState = State.Rolling;
        trailParticleTimer = 0f;
        transform.localScale = Vector3.one;

        transform.position = new Vector3(
            lockedTargetX,
            radius * 0.92f,
            player.transform.position.z - entryBackDistance
        );

        if (meshRenderer != null) meshRenderer.enabled = true;
        if (sphereCollider != null) sphereCollider.enabled = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (currentState != State.Rolling) return;

        float radius = (snowballMesh != null) ? snowballMesh.radius : 1.25f;

        // 1. Si toca a la foca jugadora -> la aplasta y sigue rodando para dejarla a la vista
        if (other.GetComponentInParent<SealController>() != null)
        {
            SpawnSnowballShatter(transform.position, radius);
            Material snowMat = (meshRenderer != null) ? meshRenderer.sharedMaterial : null;
            player.SquashBySnowball(snowMat);
            currentState = State.PassingAfterHit;
            stateTimer = 0.45f;
            if (sphereCollider != null) sphereCollider.enabled = false;
            return;
        }

        // 2. Si pasa por encima de peces visibles -> los barre en nieve
        Transform trackChild = GetTrackChildRoot(other.transform);
        if (trackChild != null && IsFishObject(trackChild.gameObject, other.gameObject))
        {
            if (trackChild.position.z < player.transform.position.z - 3.5f) return;

            SpawnSnowBurst(trackChild.position, 10, 0.35f, 3.2f, 0.12f, 0.24f);
            Destroy(trackChild.gameObject);
            return;
        }

        // 3. Si choca contra un obstáculo -> el obstáculo queda intacto y la bola se deshace en nieve
        bool isObstacle = other.CompareTag("Obstacle") || (trackChild != null && trackChild.CompareTag("Obstacle"));
        if (isObstacle)
        {
            if (other.transform.position.y < -0.35f) return;

            float obstacleZ = (trackChild != null) ? trackChild.position.z : other.transform.position.z;
            if (obstacleZ < player.transform.position.z - 1.0f) return;

            Vector3 contactPoint = other.bounds.ClosestPoint(transform.position);
            Vector3 impactPos = Vector3.Lerp(transform.position, contactPoint, 0.65f);
            impactPos.y = Mathf.Max(0.45f, transform.position.y * 0.8f);

            SpawnSnowballShatter(impactPos, radius);

            if (AudioManager.instance != null)
            {
                AudioManager.instance.PlaySnowballHit();
            }

            // Iniciamos el colapso breve de 0.12s contra el obstáculo sin destruirlo
            currentState = State.Shattering;
            stateTimer = 0f;
            shatterStartPos = transform.position;
            shatterEndPos = Vector3.Lerp(transform.position, contactPoint, 0.5f);
            shatterEndPos.y = transform.position.y;

            if (sphereCollider != null) sphereCollider.enabled = false;
        }
    }

    Transform GetTrackChildRoot(Transform hitTransform)
    {
        Transform current = hitTransform;
        while (current.parent != null && current.parent.parent != null)
        {
            current = current.parent;
        }
        return current;
    }

    bool IsFishObject(GameObject rootObj, GameObject hitObj)
    {
        if (rootObj.name.StartsWith("Pez", System.StringComparison.OrdinalIgnoreCase) ||
            rootObj.name.StartsWith("Fish", System.StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (hitObj.tag == "Fish" || hitObj.tag == "Pez" ||
            rootObj.tag == "Fish" || rootObj.tag == "Pez")
        {
            return true;
        }

        return false;
    }

    void SpawnSnowballShatter(Vector3 position, float radius)
    {
        // Capa 1: terrones grandes de nieve compactada que salen despedidos y caen al suelo
        SpawnSnowBurst(position, 26, radius * 0.9f, 7.2f, 0.22f, 0.46f);
        // Capa 2: nube suave de nieve en polvo que suaviza la desaparición
        SpawnSnowBurst(position, 42, radius * 1.15f, 4.2f, 0.09f, 0.20f);
    }

    Material GetSnowParticleMaterial()
    {
        if (cachedSnowParticleMat != null) return cachedSnowParticleMat;

        if (meshRenderer != null && meshRenderer.sharedMaterial != null)
        {
            cachedSnowParticleMat = new Material(meshRenderer.sharedMaterial);
        }
        else
        {
            Shader litShader = Shader.Find("Universal Render Pipeline/Lit");
            if (litShader == null) litShader = Shader.Find("Sprites/Default");
            if (litShader == null) litShader = Shader.Find("Standard");
            if (litShader != null)
            {
                cachedSnowParticleMat = new Material(litShader);
            }
        }

        if (cachedSnowParticleMat != null)
        {
            cachedSnowParticleMat.color = new Color(0.95f, 0.98f, 1f, 1f);
            if (cachedSnowParticleMat.HasProperty("_BaseColor"))
            {
                cachedSnowParticleMat.SetColor("_BaseColor", new Color(0.95f, 0.98f, 1f, 1f));
            }
        }

        return cachedSnowParticleMat;
    }

    void SpawnSnowBurst(Vector3 position, int count, float spreadRadius, float speed, float minSize, float maxSize)
    {
        GameObject burstObj = new GameObject("ExplosionNieveBola");
        burstObj.transform.position = position;

        ParticleSystem ps = burstObj.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 0.75f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.90f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.45f, speed);
        main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
        main.startColor = new Color(0.95f, 0.98f, 1f, 1f);
        main.gravityModifier = 1.25f;

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, (short)count) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = spreadRadius;

        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        AnimationCurve curve = new AnimationCurve();
        curve.AddKey(0f, 1f);
        curve.AddKey(0.65f, 0.75f);
        curve.AddKey(1f, 0f);
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, curve);

        if (cachedSphereMesh == null)
        {
            GameObject tempSphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            cachedSphereMesh = tempSphere.GetComponent<MeshFilter>().sharedMesh;
            Destroy(tempSphere);
        }

        var renderer = burstObj.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Mesh;
        renderer.mesh = cachedSphereMesh;

        Material snowMat = GetSnowParticleMaterial();
        if (snowMat != null)
        {
            renderer.sharedMaterial = snowMat;
        }

        ps.Play();
        Destroy(burstObj, 1.5f);
    }

    public void ApplyGameSettings()
    {
        snowballEnabled = GameSettings.GetActiveSnowballEnabled();
        float interval = GameSettings.GetActiveSnowballInterval();
        minSpawnInterval = Mathf.Max(3f, interval * 0.85f);
        maxSpawnInterval = interval * 1.15f;
        firstSpawnDelay = Mathf.Min(7f, interval * 0.5f);
        extraSpeedOverSeal = GameSettings.GetActiveSnowballExtraSpeed();

        if (!snowballEnabled)
        {
            EnterWaitingState(999f);
        }
        else if (currentState == State.Waiting)
        {
            EnterWaitingState(firstSpawnDelay);
        }
    }
}