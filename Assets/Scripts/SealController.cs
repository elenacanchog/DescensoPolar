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

    [Header("Animación al Salirse del Carril")]
    public float sinkDuration = 0.7f;       // Duración del hundimiento antes del Game Over
    public float sinkDepth = 0.45f;         // Cuánto se entierra la foca en la nieve

    [Header("Estado en Partida (Solo lectura)")]
    [SerializeField] private float currentForwardSpeed;

    private Rigidbody rb;
    private float horizontalInput;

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
            return;

        // Aumentamos la velocidad poco a poco cada segundo hasta el tope máximo
        if (currentForwardSpeed < maxForwardSpeed)
        {
            currentForwardSpeed += acceleration * Time.deltaTime;
            currentForwardSpeed = Mathf.Min(currentForwardSpeed, maxForwardSpeed);
        }

        horizontalInput = 0f;
        if (Keyboard.current != null)
        {
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed)
            {
                horizontalInput = -1f;
            }
            else if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed)
            {
                horizontalInput = 1f;
            }

            if (Keyboard.current.spaceKey.wasPressedThisFrame && IsGrounded())
            {
                rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
            }
        }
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

        // Si la foca se sale del carril hacia la nieve profunda de los lados, empieza a hundirse
        if (Mathf.Abs(transform.position.x) > trackEdgeX)
        {
            StartSinking();
        }
    }

    void StartSinking()
    {
        isSinking = true;
        sinkTimer = 0f;
        sinkSide = Mathf.Sign(transform.position.x); // -1 izquierda, +1 derecha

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