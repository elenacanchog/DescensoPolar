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

    [Header("Estado en Partida (Solo lectura)")]
    [SerializeField] private float currentForwardSpeed;

    private Rigidbody rb;
    private float horizontalInput;
    private float lastTrackGroundY;
    private bool wasGrounded = true;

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

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.isKinematic = false;
        isSinking = false;
        currentForwardSpeed = forwardSpeed;
        lastTrackGroundY = transform.position.y;

        // Buscamos automáticamente el modelo hijo "Seal" si no se asignó a mano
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
        // Si ya está hundiéndose en la nieve, ejecutamos la animación hasta el Game Over
        if (isSinking)
        {
            UpdateSinkingAnimation();
            return;
        }

        // Si la partida NO ha empezado todavía o ya terminó, ignoramos teclado y no aceleramos
        if (GameManager.instance != null && (!GameManager.instance.hasStarted || GameManager.instance.isGameOver))
        {
            AnimateSealIdle();
            return;
        }

        // Aumentamos la velocidad poco a poco cada segundo hasta el tope máximo
        if (currentForwardSpeed < maxForwardSpeed)
        {
            currentForwardSpeed += acceleration * Time.deltaTime;
            currentForwardSpeed = Mathf.Min(currentForwardSpeed, maxForwardSpeed);
        }

        bool grounded = IsGrounded();

        // Guardamos la altura de referencia del carril mientras estemos dentro de pista y en el suelo
        if (grounded && Mathf.Abs(transform.position.x) <= trackEdgeX)
        {
            lastTrackGroundY = transform.position.y;
        }

        // Detectar el instante en que aterriza tras un salto para hacer un rebote suave
        if (grounded && !wasGrounded)
        {
            landingSquash = 1f;
        }
        wasGrounded = grounded;

        horizontalInput = 0f;
        if (Keyboard.current != null)
        {
            // Solo permitimos dirigir mientras no hayamos salido ya por fuera del carril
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
                }
            }
        }

        AnimateSealMovement(grounded);
    }

    void FixedUpdate()
    {
        if (isSinking) return;

        // Si la partida NO ha empezado todavía o ya terminó, mantenemos la foca quieta
        if (GameManager.instance != null && (!GameManager.instance.hasStarted || GameManager.instance.isGameOver))
        {
            if (!rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
            }
            return;
        }

        // Aumentamos ligeramente el giro lateral conforme sube la velocidad para mantener buen control
        float extraSpeed = currentForwardSpeed - forwardSpeed;
        float currentSideSpeed = sideSpeed + (extraSpeed * 0.4f);

        Vector3 velocity = rb.linearVelocity;
        velocity.z = currentForwardSpeed;
        velocity.x = horizontalInput * currentSideSpeed;
        rb.linearVelocity = velocity;

        // Comprobamos si la foca se ha salido del carril hacia los montículos laterales
        if (Mathf.Abs(transform.position.x) > trackEdgeX)
        {
            // Si salió saltando, esperamos a que descienda hasta tocar la altura de la nieve lateral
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

        // Respiración suave mientras espera en el menú inicial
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

        // 1. Inclinación lateral (banking) y giro de hocico al moverse a los lados
        float targetBank = -horizontalInput * turnBankAngle;
        float targetYaw = horizontalInput * turnYawAngle;

        // 2. Cabeceo (pitch) según si sube o baja en un salto
        float verticalVel = rb.linearVelocity.y;
        float targetPitch = 0f;
        if (!grounded)
        {
            targetPitch = Mathf.Clamp(-verticalVel * 3.5f, -jumpPitchAngle, jumpPitchAngle);
        }

        currentBank = Mathf.Lerp(currentBank, targetBank, Time.deltaTime * 10f);
        currentYaw = Mathf.Lerp(currentYaw, targetYaw, Time.deltaTime * 10f);
        currentPitch = Mathf.Lerp(currentPitch, targetPitch, Time.deltaTime * 8f);

        // 3. Balanceo rítmico de deslizamiento cuando toca la nieve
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

        // Multiplicamos por la izquierda sobre visualBaseLocalRot para no invertir los ejes por el X=180
        Quaternion animDeltaRot = Quaternion.Euler(currentPitch, currentYaw + wobbleYaw, currentBank + wobbleRoll);
        sealVisual.localRotation = animDeltaRot * visualBaseLocalRot;
        sealVisual.localPosition = visualBaseLocalPos + new Vector3(0f, wobbleBounceY, 0f);

        // 4. Estiramiento en salto y amortiguamiento suave al aterrizar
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

    void StartSinking()
    {
        isSinking = true;
        sinkTimer = 0f;
        sinkSide = Mathf.Sign(transform.position.x); // -1 izquierda, +1 derecha

        // Devolvemos el modelo hijo a su postura neutra para que no sume rotaciones raras al clavarse
        if (sealVisual != null)
        {
            sealVisual.localPosition = visualBaseLocalPos;
            sealVisual.localRotation = visualBaseLocalRot;
            sealVisual.localScale = visualBaseLocalScale;
        }

        // Frenamos el cuerpo antes de desactivar el empuje físico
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
        // Inclina el hocico hacia abajo (+38°) y ladea el cuerpo hacia el montículo
        sinkTargetRot = Quaternion.Euler(38f, sinkSide * 22f, -sinkSide * 28f);

        SpawnSnowImpactSplash();
    }

    void UpdateSinkingAnimation()
    {
        sinkTimer += Time.deltaTime;
        float t = Mathf.Clamp01(sinkTimer / sinkDuration);

        // Movimiento suave sin tirón inicial para que se aprecie cómo se clava de hocico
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

    // Genera una pequeña salpicadura de nieve al clavarse en el montículo lateral
    void SpawnSnowImpactSplash()
    {
        GameObject splashObj = new GameObject("SalpicaduraNieve");
        splashObj.transform.position = transform.position + new Vector3(sinkSide * 0.2f, 0.15f, 0.3f);

        ParticleSystem ps = splashObj.AddComponent<ParticleSystem>();
        // Lo detenemos antes de configurarlo porque Unity lo arranca automáticamente al crearlo
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 0.5f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.65f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 4.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.22f);
        main.startColor = new Color(0.95f, 0.98f, 1f, 1f);
        main.gravityModifier = 1.1f;

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 18) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Hemisphere;
        shape.radius = 0.35f;

        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        AnimationCurve curve = new AnimationCurve();
        curve.AddKey(0f, 1f);
        curve.AddKey(1f, 0f);
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, curve);

        // Usamos malla esférica 3D iluminada para que se integre con la luz de la escena
        GameObject tempSphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Mesh sphereMesh = tempSphere.GetComponent<MeshFilter>().sharedMesh;
        Destroy(tempSphere);

        Shader litShader = Shader.Find("Universal Render Pipeline/Simple Lit");
        if (litShader == null) litShader = Shader.Find("Standard");
        Material snowMat = new Material(litShader);
        snowMat.color = new Color(0.95f, 0.98f, 1f, 1f);
        if (snowMat.HasProperty("_BaseColor")) snowMat.SetColor("_BaseColor", new Color(0.95f, 0.98f, 1f, 1f));

        var renderer = splashObj.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Mesh;
        renderer.mesh = sphereMesh;
        renderer.material = snowMat;

        ps.Play();
        Destroy(splashObj, 1.2f);
    }

    public bool IsGrounded()
    {
        return Physics.Raycast(transform.position, Vector3.down, 0.65f);
    }

    void OnCollisionEnter(Collision collision)
    {
        if (isSinking) return;

        if (collision.gameObject.CompareTag("Obstacle"))
        {
            if (GameManager.instance != null)
            {
                GameManager.instance.TriggerGameOver();
            }
        }
    }
}