using UnityEngine;
using UnityEngine.InputSystem;

public class SealController : MonoBehaviour
{
    [Header("Velocidad y Movimiento")]
    public float forwardSpeed = 12f;        // Velocidad inicial al empezar
    public float maxForwardSpeed = 24f;     // Límite máximo de velocidad
    public float acceleration = 0.25f;      // Velocidad que gana por cada segundo
    public float sideSpeed = 10f;
    public float maxX = 6f;

    [Header("Salto")]
    public float jumpForce = 7f;

    [Header("Estado en Partida (Solo lectura)")]
    [SerializeField] private float currentForwardSpeed;

    private Rigidbody rb;
    private float horizontalInput;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        // Al iniciar (o reiniciar) la escena, arrancamos con la velocidad base
        currentForwardSpeed = forwardSpeed;
    }

    void Update()
    {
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
        // Si la partida NO ha empezado todavía o ya terminó, mantenemos la foca quieta
        if (GameManager.instance != null && (!GameManager.instance.hasStarted || GameManager.instance.isGameOver))
        {
            rb.linearVelocity = Vector3.zero;
            return;
        }

        // Aumentamos ligeramente el giro lateral conforme sube la velocidad para mantener buen control
        float extraSpeed = currentForwardSpeed - forwardSpeed;
        float currentSideSpeed = sideSpeed + (extraSpeed * 0.4f);

        Vector3 velocity = rb.linearVelocity;
        velocity.z = currentForwardSpeed;
        velocity.x = horizontalInput * currentSideSpeed;
        rb.linearVelocity = velocity;

        Vector3 clampedPosition = transform.position;
        clampedPosition.x = Mathf.Clamp(clampedPosition.x, -maxX, maxX);
        transform.position = clampedPosition;
    }

    public bool IsGrounded()
    {
        return Physics.Raycast(transform.position, Vector3.down, 0.65f);
    }

    void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Obstacle"))
        {
            if (GameManager.instance != null)
            {
                GameManager.instance.TriggerGameOver();
            }
        }
    }
}