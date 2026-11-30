using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class SealController : MonoBehaviour
{
    [Header("Velocidad y Movimiento")]
    public float forwardSpeed = 12f;        // Velocidad inicial al empezar
    public float maxForwardSpeed = 24f;     // Límite máximo de velocidad
    public float acceleration = 0.25f;      // Velocidad que gana por cada segundo
    public float sideSpeed = 10f;
    public float trackEdgeX = 6.8f;         // Borde del carril donde empieza la nieve profunda

    [Header("Salto")]
    public float jumpForce = 7f;

    [Header("Animaciones de la Foca")]
    public Transform sealVisual;            // Se rellena solo buscando al hijo "Seal"
    public float turnBankAngle = 22f;       // Inclinación lateral al girar
    public float turnYawAngle = 14f;        // Giro del hocico hacia izquierda/derecha
    public float jumpPitchAngle = 26f;      // Inclinación arriba/abajo al saltar y caer
    public float slideWobbleSpeed = 9f;     // Ritmo del balanceo al deslizarse
    public float slideWobbleAngle = 4.5f;   // Amplitud del balanceo lateral en el suelo

    [Header("Animación al Salirse del Carril")]
    public float sinkDuration = 0.7f;       // Duración del hundimiento antes del Game Over
    public float sinkDepth = 0.45f;         // Cuánto se entierra la foca en la nieve
    public float sideBankHeightOffset = 0.22f; // Altura extra de los montículos laterales

    [Header("Estela de Nieve al Deslizarse")]
    public bool enableSlideTrail = true;
    public float baseTrailEmissionRate = 24f;   // Partículas por segundo en línea recta
    public float turnExtraEmissionRate = 20f;   // Partículas extra al girar hacia los lados

    [Header("Estado en Partida (Solo lectura)")]
    [SerializeField] private float currentForwardSpeed;

    public float CurrentForwardSpeed => currentForwardSpeed;

    private Rigidbody rb;
    private float horizontalInput;
    private float lastTrackGroundY;
    private bool wasGrounded = true;
    private float groundAudioGraceTimer = 0f;
    private float previousHorizontalInput = 0f;

    // Sistema de partículas continuo para la estela de nieve
    private ParticleSystem slideTrailPS;
    private ParticleSystem.EmissionModule slideTrailEmission;
    private ParticleSystem.VelocityOverLifetimeModule slideTrailVelocity;

    // Postura original del modelo hijo "Seal" (para respetar su rotación X = 180 y escala 12)
    private Vector3 visualBaseLocalPos;
    private Quaternion visualBaseLocalRot;
    private Vector3 visualBaseLocalScale;

    // Variables suavizadas de animación
    private float currentBank;
    private float currentYaw;
    private float currentPitch;
    private float wobbleTimer;
    private float landingSquash;

    // Variables internas para la animación de quedarse atascada en la nieve
    private bool isSinking = false;
    private float sinkTimer = 0f;
    private float sinkSide = 1f;
    private Vector3 sinkStartPos;
    private Vector3 sinkTargetPos;
    private Quaternion sinkStartRot;
    private Quaternion sinkTargetRot;

    // Variables internas para el saltito al pulsar Jugar
    private bool isIntroHopping = false;
    private float introHopTimer = 0f;
    private float introHopDuration = 0.9f;
    private Vector3 introHopStartPos;

    // Variables internas para cuando la aplasta la bola de nieve
    private bool isSquashed = false;
    private float squashTimer = 0f;
    private float squashDuration = 1.25f;
    private Vector3 squashStartPos;
    private Vector3 squashStartScale;
    private float squashSideSign = 1f;
    private Transform snowPileTransform;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.isKinematic = false;
        isSinking = false;
        isSquashed = false;
        currentForwardSpeed = forwardSpeed;
        lastTrackGroundY = transform.position.y;

        ApplyGameSettings();
        CreateSlideSnowTrail();

        if (snowPileTransform != null)
        {
            Destroy(snowPileTransform.gameObject);
            snowPileTransform = null;
        }

        if (sealVisual == null)
        {
            Transform found = transform.Find("Seal");
            if (found != null) sealVisual = found;
        }

        if (sealVisual != null)
        {
            visualBaseLocalPos = sealVisual.localPosition;
            visualBaseLocalRot = sealVisual.localRotation;
            visualBaseLocalScale = sealVisual.localScale;
        }
    }

    void Update()
    {

        if (GameManager.instance != null && GameManager.instance.isPaused)
        {
            UpdateSlideSnowTrail(false);
            return;
        }

        if (isSquashed)
        {
            previousHorizontalInput = 0f;
            UpdateSlideSnowTrail(false);
            UpdateSquashAnimation();
            return;
        }

        if (isSinking)
        {
            previousHorizontalInput = 0f;
            UpdateSlideSnowTrail(false);
            UpdateSinkingAnimation();
            return;
        }

        if (GameManager.instance != null && (!GameManager.instance.hasStarted || GameManager.instance.isGameOver))
        {
            previousHorizontalInput = 0f;
            UpdateSlideSnowTrail(false);

            if (isIntroHopping)
            {
                introHopTimer += Time.deltaTime;
                float t = Mathf.Clamp01(introHopTimer / introHopDuration);
                float hopY = Mathf.Sin(t * Mathf.PI) * 0.42f;
                transform.position = introHopStartPos + new Vector3(0f, hopY, 0f);

                if (sealVisual != null)
                {
                    float wiggle = Mathf.Sin(t * Mathf.PI * 2f) * 14f;
                    sealVisual.localRotation = Quaternion.Euler(-hopY * 32f, 0f, wiggle) * visualBaseLocalRot;
                }

                if (t >= 1f)
                {
                    isIntroHopping = false;
                    transform.position = introHopStartPos;
                }
                return;
            }

            AnimateSealIdle();
            return;
        }

        if (currentForwardSpeed < maxForwardSpeed)
        {
            currentForwardSpeed += acceleration * Time.deltaTime;
            currentForwardSpeed = Mathf.Min(currentForwardSpeed, maxForwardSpeed);
        }

        bool grounded = IsGrounded();
        if (grounded)
        {
            groundAudioGraceTimer = 0.08f;
        }
        else
        {
            groundAudioGraceTimer -= Time.deltaTime;
        }

        if (grounded && Mathf.Abs(transform.position.x) <= trackEdgeX)
        {
            lastTrackGroundY = transform.position.y;
        }

        if (grounded && !wasGrounded)
        {
            landingSquash = 1f;
            if (slideTrailPS != null && enableSlideTrail)
            {
                slideTrailPS.Emit(7);
            }
        }
        wasGrounded = grounded;

        horizontalInput = 0f;

        if (Keyboard.current != null)
        {
            if (Mathf.Abs(transform.position.x) <= trackEdgeX)
            {
                if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed)
                {
                    horizontalInput = -1f;
                }
                else if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed)
                {
                    horizontalInput = 1f;
                }

                if (Keyboard.current.spaceKey.wasPressedThisFrame && grounded)
                {
                    rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
                    groundAudioGraceTimer = 0f;
                    if (AudioManager.instance != null) AudioManager.instance.PlaySealJump();
                }
            }
        }

        bool effectivelyGrounded = grounded || groundAudioGraceTimer > 0f;
        if (effectivelyGrounded && Mathf.Abs(transform.position.x) <= trackEdgeX)
        {
            if (horizontalInput != 0f && horizontalInput != previousHorizontalInput)
            {
                float speedRatio = currentForwardSpeed / Mathf.Max(1f, forwardSpeed);
                if (AudioManager.instance != null) AudioManager.instance.PlayLaneSwitch(speedRatio);
            }
            previousHorizontalInput = horizontalInput;
        }
        else
        {
            previousHorizontalInput = 0f;
        }

        AnimateSealMovement(grounded);
        UpdateSlideSnowTrail(grounded);
    }

    void FixedUpdate()
    {
        if (isSinking || isSquashed) return;

        if (GameManager.instance != null && (!GameManager.instance.hasStarted || GameManager.instance.isGameOver))
        {
            if (!rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
            }
            return;
        }

        float extraSpeed = currentForwardSpeed - forwardSpeed;
        float currentSideSpeed = sideSpeed + (extraSpeed * 0.4f);

        Vector3 velocity = rb.linearVelocity;
        velocity.z = currentForwardSpeed;
        velocity.x = horizontalInput * currentSideSpeed;
        rb.linearVelocity = velocity;

        if (Mathf.Abs(transform.position.x) > trackEdgeX)
        {
            float snowBankSurfaceY = lastTrackGroundY + sideBankHeightOffset;
            bool stillInMidAir = transform.position.y > snowBankSurfaceY;

            if (!stillInMidAir)
            {
                StartSinking();
            }
        }
    }

    void AnimateSealIdle()
    {
        if (sealVisual == null) return;

        float breath = Mathf.Sin(Time.time * 2.5f) * 0.02f;
        sealVisual.localPosition = visualBaseLocalPos + new Vector3(0f, breath * 0.5f, 0f);
        sealVisual.localRotation = visualBaseLocalRot;
        sealVisual.localScale = new Vector3(
            visualBaseLocalScale.x * (1f + breath),
            visualBaseLocalScale.y * (1f - breath * 0.5f),
            visualBaseLocalScale.z * (1f + breath)
        );
    }

    void AnimateSealMovement(bool grounded)
    {
        if (sealVisual == null) return;

        float targetBank = -horizontalInput * turnBankAngle;
        float targetYaw = horizontalInput * turnYawAngle;

        float verticalVel = rb.linearVelocity.y;
        float targetPitch = 0f;
        if (!grounded)
        {
            targetPitch = Mathf.Clamp(-verticalVel * 3.5f, -jumpPitchAngle, jumpPitchAngle);
        }

        currentBank = Mathf.Lerp(currentBank, targetBank, Time.deltaTime * 10f);
        currentYaw = Mathf.Lerp(currentYaw, targetYaw, Time.deltaTime * 10f);
        currentPitch = Mathf.Lerp(currentPitch, targetPitch, Time.deltaTime * 8f);

        float wobbleRoll = 0f;
        float wobbleYaw = 0f;
        float wobbleBounceY = 0f;

        if (grounded)
        {
            float speedRatio = currentForwardSpeed / Mathf.Max(1f, forwardSpeed);
            wobbleTimer += Time.deltaTime * slideWobbleSpeed * speedRatio;
            wobbleRoll = Mathf.Sin(wobbleTimer) * slideWobbleAngle;
            wobbleYaw = Mathf.Cos(wobbleTimer) * (slideWobbleAngle * 0.6f);
            wobbleBounceY = Mathf.Abs(Mathf.Sin(wobbleTimer)) * 0.025f;
        }

        Quaternion animDeltaRot = Quaternion.Euler(currentPitch, currentYaw + wobbleYaw, currentBank + wobbleRoll);
        sealVisual.localRotation = animDeltaRot * visualBaseLocalRot;
        sealVisual.localPosition = visualBaseLocalPos + new Vector3(0f, wobbleBounceY, 0f);

        landingSquash = Mathf.MoveTowards(landingSquash, 0f, Time.deltaTime * 4.5f);
        float airStretch = grounded ? 0f : Mathf.Clamp(Mathf.Abs(verticalVel) * 0.012f, 0f, 0.10f);

        float scaleX = 1f + (landingSquash * 0.14f) - (airStretch * 0.5f);
        float scaleY = 1f - (landingSquash * 0.16f) + airStretch;
        float scaleZ = 1f + (landingSquash * 0.10f) + (airStretch * 0.4f);

        sealVisual.localScale = new Vector3(
            visualBaseLocalScale.x * scaleX,
            visualBaseLocalScale.y * scaleY,
            visualBaseLocalScale.z * scaleZ
        );
    }

    // Llamado por la bola de nieve al alcanzar a la foca
    public void SquashBySnowball(Material snowMaterial = null)
    {
        if (isSinking || isSquashed) return;

        isSquashed = true;
        squashTimer = 0f;
        squashSideSign = (transform.position.x >= 0f) ? -1f : 1f;

        if (AudioManager.instance != null)
        {
            AudioManager.instance.PlaySnowballHit();
        }

        if (!rb.isKinematic)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
        rb.isKinematic = true;

        squashStartPos = transform.position;
        if (sealVisual != null)
        {
            sealVisual.localPosition = visualBaseLocalPos;
            sealVisual.localRotation = visualBaseLocalRot;
            squashStartScale = visualBaseLocalScale;
        }

        CreateSnowCoverMound(snowMaterial);
        SpawnSnowImpactSplash(36, 0.75f);
    }

    void UpdateSquashAnimation()
    {
        squashTimer += Time.deltaTime;
        float t = Mathf.Clamp01(squashTimer / squashDuration);

        // Fase 1 (0% a 30%): el golpe la empuja hacia delante y la deja tumbada en diagonal sobre la pista
        float impactPhase = Mathf.Clamp01(t / 0.30f);
        float impactEase = 1f - Mathf.Pow(1f - impactPhase, 3f);

        float forwardSlide = Mathf.Lerp(0f, 1.55f, impactEase);
        float sidePush = Mathf.Lerp(0f, squashSideSign * 0.25f, impactEase);
        float groundY = Mathf.Lerp(squashStartPos.y, lastTrackGroundY - 0.03f, impactEase);

        transform.position = new Vector3(
            squashStartPos.x + sidePush,
            groundY,
            squashStartPos.z + forwardSlide
        );

        if (sealVisual != null)
        {
            // Se gira 38 grados hacia un lado y se ladea 20 grados para que se vea su cabeza, ojos y aletas
            float pitchDown = Mathf.Lerp(0f, 12f, impactEase);
            float yawTurn = Mathf.Lerp(0f, squashSideSign * 38f, impactEase);
            float rollTilt = Mathf.Lerp(0f, -squashSideSign * 20f, impactEase);
            sealVisual.localRotation = Quaternion.Euler(pitchDown, yawTurn, rollTilt) * visualBaseLocalRot;

            // Aplastamiento moderado: conserva su silueta de foca pero claramente chafada contra el suelo
            float flatX = Mathf.Lerp(1f, 1.26f, impactEase);
            float flatY = Mathf.Lerp(1f, 0.48f, impactEase);
            float flatZ = Mathf.Lerp(1f, 1.14f, impactEase);

            sealVisual.localScale = new Vector3(
                squashStartScale.x * flatX,
                squashStartScale.y * flatY,
                squashStartScale.z * flatZ
            );
        }

        // El montículo de nieve queda depositado encima de su lomo al pasar la bola
        if (snowPileTransform != null)
        {
            float pileGrow = Mathf.Clamp01((t - 0.05f) / 0.22f);
            float pileEase = 1f - Mathf.Pow(1f - pileGrow, 2f);
            snowPileTransform.localScale = Vector3.one * pileEase;
        }

        if (t >= 1f)
        {
            isSquashed = false;
            if (GameManager.instance != null)
            {
                GameManager.instance.TriggerGameOver();
            }
        }
    }

    void CreateSnowCoverMound(Material snowMaterial)
    {
        if (snowMaterial == null)
        {
            Shader litShader = Shader.Find("Universal Render Pipeline/Lit");
            if (litShader == null) litShader = Shader.Find("Standard");
            snowMaterial = new Material(litShader);
            snowMaterial.color = new Color(0.95f, 0.98f, 1f, 1f);
            if (snowMaterial.HasProperty("_BaseColor"))
            {
                snowMaterial.SetColor("_BaseColor", new Color(0.95f, 0.98f, 1f, 1f));
            }
        }

        GameObject pileObj = new GameObject("MonticuloNieveEncima");
        pileObj.transform.SetParent(transform, false);
        pileObj.transform.localPosition = new Vector3(0f, 0.16f, -0.05f);
        pileObj.transform.localRotation = Quaternion.Euler(0f, squashSideSign * 38f, 0f);
        pileObj.transform.localScale = Vector3.zero;
        snowPileTransform = pileObj.transform;

        MeshFilter mf = pileObj.AddComponent<MeshFilter>();
        MeshRenderer mr = pileObj.AddComponent<MeshRenderer>();
        mr.sharedMaterial = snowMaterial;
        mf.sharedMesh = BuildSnowBlanketMesh(0.68f, 0.36f, 0.72f);

        // Terrones de nieve irregulares alrededor del cuerpo sobre la pista
        Vector3[] clumpOffsets = new Vector3[]
        {
            new Vector3(-0.72f, -0.06f,  0.18f),
            new Vector3( 0.74f, -0.06f, -0.12f),
            new Vector3(-0.42f, -0.05f, -0.64f),
            new Vector3( 0.48f, -0.06f,  0.58f),
            new Vector3( 0.08f, -0.04f, -0.74f)
        };
        float[] clumpRadii = new float[] { 0.24f, 0.26f, 0.21f, 0.22f, 0.20f };

        for (int i = 0; i < clumpOffsets.Length; i++)
        {
            GameObject clump = new GameObject("TerronNieve_" + i);
            clump.transform.SetParent(pileObj.transform, false);
            clump.transform.localPosition = clumpOffsets[i];
            MeshFilter cmf = clump.AddComponent<MeshFilter>();
            MeshRenderer cmr = clump.AddComponent<MeshRenderer>();
            cmr.sharedMaterial = snowMaterial;
            cmf.sharedMesh = BuildSnowBlanketMesh(clumpRadii[i], clumpRadii[i] * 0.7f, clumpRadii[i]);
        }
    }

    Mesh BuildSnowBlanketMesh(float radiusX, float heightY, float radiusZ)
    {
        Mesh mesh = new Mesh();
        int rings = 10;
        int sectors = 24;

        List<Vector3> vertices = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> triangles = new List<int>();

        for (int r = 0; r <= rings; r++)
        {
            float v = (float)r / rings;
            float phi = v * (Mathf.PI * 0.52f);
            float sinPhi = Mathf.Sin(phi);
            float cosPhi = Mathf.Cos(phi);

            for (int s = 0; s <= sectors; s++)
            {
                float u = (float)s / sectors;
                float theta = u * Mathf.PI * 2f;

                float lump = 1f
                    + Mathf.Sin(theta * 3f + v * 4f) * 0.14f
                    + Mathf.Cos(theta * 5f - v * 3f) * 0.08f;

                float x = Mathf.Cos(theta) * sinPhi * radiusX * lump;
                float z = Mathf.Sin(theta) * sinPhi * radiusZ * lump;
                float y = cosPhi * heightY * (0.9f + 0.2f * Mathf.Sin(theta * 4f));

                vertices.Add(new Vector3(x, y, z));
                uvs.Add(new Vector2(u * 2f, v * 2f));
            }
        }

        int cols = sectors + 1;
        for (int r = 0; r < rings; r++)
        {
            for (int s = 0; s < sectors; s++)
            {
                int a = r * cols + s;
                int b = a + 1;
                int c = (r + 1) * cols + s;
                int d = c + 1;

                triangles.Add(a);
                triangles.Add(b);
                triangles.Add(c);

                triangles.Add(b);
                triangles.Add(d);
                triangles.Add(c);
            }
        }

        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    void StartSinking()
    {
        isSinking = true;
        sinkTimer = 0f;
        sinkSide = Mathf.Sign(transform.position.x);

        if (AudioManager.instance != null)
        {
            AudioManager.instance.PlayOffTrackSink();
        }

        if (sealVisual != null)
        {
            sealVisual.localPosition = visualBaseLocalPos;
            sealVisual.localRotation = visualBaseLocalRot;
            sealVisual.localScale = visualBaseLocalScale;
        }

        if (!rb.isKinematic)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
        rb.isKinematic = true;

        sinkStartPos = transform.position;
        sinkTargetPos = new Vector3(
            sinkStartPos.x + (sinkSide * 0.65f),
            sinkStartPos.y - sinkDepth,
            sinkStartPos.z + 1.8f
        );

        sinkStartRot = transform.rotation;
        sinkTargetRot = Quaternion.Euler(38f, sinkSide * 22f, -sinkSide * 28f);

        SpawnSnowImpactSplash(18, 0.35f);
    }

    void UpdateSinkingAnimation()
    {
        sinkTimer += Time.deltaTime;
        float t = Mathf.Clamp01(sinkTimer / sinkDuration);
        float smoothT = Mathf.SmoothStep(0f, 1f, t);

        transform.position = Vector3.Lerp(sinkStartPos, sinkTargetPos, smoothT);
        transform.rotation = Quaternion.Slerp(sinkStartRot, sinkTargetRot, smoothT);

        if (t >= 1f)
        {
            isSinking = false;
            if (GameManager.instance != null)
            {
                GameManager.instance.TriggerGameOver();
            }
        }
    }

    void SpawnSnowImpactSplash(int particleCount, float radius)
    {
        GameObject splashObj = new GameObject("SalpicaduraNieve");
        splashObj.transform.position = transform.position + new Vector3(0f, 0.2f, 0.2f);

        ParticleSystem ps = splashObj.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 0.6f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.75f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 5.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.32f);
        main.startColor = new Color(0.95f, 0.98f, 1f, 1f);
        main.gravityModifier = 1.1f;

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, (short)particleCount) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Hemisphere;
        shape.radius = radius;

        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        AnimationCurve curve = new AnimationCurve();
        curve.AddKey(0f, 1f);
        curve.AddKey(1f, 0f);
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, curve);

        GameObject tempSphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Mesh sphereMesh = tempSphere.GetComponent<MeshFilter>().sharedMesh;
        Destroy(tempSphere);

        Shader litShader = Shader.Find("Universal Render Pipeline/Lit");
        if (litShader == null) litShader = Shader.Find("Sprites/Default");
        if (litShader == null) litShader = Shader.Find("Standard");

        var renderer = splashObj.GetComponent<ParticleSystemRenderer>(); // (en SpawnSnowImpactSplash conserva el nombre de su variable renderer)
        renderer.renderMode = ParticleSystemRenderMode.Mesh;
        renderer.mesh = sphereMesh;
        if (litShader != null)
        {
            Material snowMat = new Material(litShader);
            snowMat.color = new Color(0.95f, 0.98f, 1f, 1f);
            if (snowMat.HasProperty("_BaseColor"))
            {
                snowMat.SetColor("_BaseColor", new Color(0.95f, 0.98f, 1f, 1f));
            }
            renderer.material = snowMat;
        }

        ps.Play();
        Destroy(splashObj, 1.3f);
    }

    public bool IsGrounded()
    {
        return Physics.Raycast(transform.position, Vector3.down, 0.65f);
    }

    void OnCollisionEnter(Collision collision)
    {
        if (isSinking || isSquashed) return;

        if (collision.gameObject.CompareTag("Obstacle"))
        {
            if (AudioManager.instance != null)
            {
                AudioManager.instance.PlayCollision();
            }

            if (GameManager.instance != null)
            {
                GameManager.instance.TriggerGameOver();
            }
        }
    }

    public void ApplyGameSettings()
    {
        forwardSpeed = GameSettings.GetActiveInitialSpeed();
        maxForwardSpeed = GameSettings.GetActiveMaxSpeed();
        acceleration = GameSettings.GetActiveAcceleration();
        currentForwardSpeed = forwardSpeed;
    }

    public void PlayIntroHop(float duration)
    {
        isIntroHopping = true;
        introHopTimer = 0f;
        introHopDuration = duration;
        introHopStartPos = transform.position;
    }

    void CreateSlideSnowTrail()
    {
        GameObject trailObj = new GameObject("EstelaNieveFoca");
        trailObj.transform.SetParent(transform, false);
        trailObj.transform.position = transform.position + new Vector3(0f, -0.40f, -0.78f);

        slideTrailPS = trailObj.AddComponent<ParticleSystem>();
        slideTrailPS.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = slideTrailPS.main;
        main.playOnAwake = true;
        main.loop = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.48f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.4f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.12f);
        main.startColor = new Color(0.95f, 0.98f, 1f, 1f);
        main.gravityModifier = 0.65f;
        main.maxParticles = 180;

        slideTrailEmission = slideTrailPS.emission;
        slideTrailEmission.enabled = false;
        slideTrailEmission.rateOverTime = baseTrailEmissionRate;

        var shape = slideTrailPS.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(0.46f, 0.05f, 0.14f);

        slideTrailVelocity = slideTrailPS.velocityOverLifetime;
        slideTrailVelocity.enabled = true;
        slideTrailVelocity.space = ParticleSystemSimulationSpace.World;
        slideTrailVelocity.x = new ParticleSystem.MinMaxCurve(0f);
        slideTrailVelocity.y = new ParticleSystem.MinMaxCurve(0.35f);
        slideTrailVelocity.z = new ParticleSystem.MinMaxCurve(0f);

        var sizeOverLifetime = slideTrailPS.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        AnimationCurve curve = new AnimationCurve();
        curve.AddKey(0f, 1f);
        curve.AddKey(0.45f, 0.80f);
        curve.AddKey(1f, 0f);
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, curve);

        GameObject tempSphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Mesh sphereMesh = tempSphere.GetComponent<MeshFilter>().sharedMesh;
        Destroy(tempSphere);

        Shader litShader = Shader.Find("Universal Render Pipeline/Lit");
        if (litShader == null) litShader = Shader.Find("Sprites/Default");
        if (litShader == null) litShader = Shader.Find("Standard");

        var renderer = trailObj.GetComponent<ParticleSystemRenderer>(); // (en SpawnSnowImpactSplash conserva el nombre de su variable renderer)
        renderer.renderMode = ParticleSystemRenderMode.Mesh;
        renderer.mesh = sphereMesh;
        if (litShader != null)
        {
            Material snowMat = new Material(litShader);
            snowMat.color = new Color(0.95f, 0.98f, 1f, 1f);
            if (snowMat.HasProperty("_BaseColor"))
            {
                snowMat.SetColor("_BaseColor", new Color(0.95f, 0.98f, 1f, 1f));
            }
            renderer.material = snowMat;
        }

        slideTrailPS.Play();
    }

    void UpdateSlideSnowTrail(bool grounded)
    {
        if (slideTrailPS == null) return;

        // Mantenemos el emisor justo detrás de la cola de la foca y a ras de la nieve
        slideTrailPS.transform.position = transform.position + new Vector3(0f, -0.40f, -0.78f);

        bool canEmit = enableSlideTrail
            && grounded
            && !isSinking
            && !isSquashed
            && GameManager.instance != null
            && GameManager.instance.hasStarted
            && !GameManager.instance.isGameOver
            && !GameManager.instance.isPaused
            && Mathf.Abs(transform.position.x) <= trackEdgeX;

        slideTrailEmission.enabled = canEmit;

        if (canEmit)
        {
            float speedFactor = Mathf.Clamp01((currentForwardSpeed - forwardSpeed) / Mathf.Max(1f, maxForwardSpeed - forwardSpeed));
            float turnFactor = Mathf.Abs(horizontalInput);

            float rate = Mathf.Lerp(baseTrailEmissionRate, baseTrailEmissionRate * 1.5f, speedFactor)
                         + (turnFactor * turnExtraEmissionRate);
            slideTrailEmission.rateOverTime = rate;

            // Al girar hacia un lado, la nieve sale proyectada ligeramente hacia el lado opuesto
            slideTrailVelocity.x = new ParticleSystem.MinMaxCurve(-horizontalInput * 1.25f);
        }
    }
}