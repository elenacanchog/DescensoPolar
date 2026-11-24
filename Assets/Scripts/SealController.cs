using UnityEngine;
using UnityEngine.InputSystem;

public class SealController : MonoBehaviour
{
    [Header("Velocidad y Movimiento")]
    public float forwardSpeed = 12f;
    public float sideSpeed = 10f;
    public float maxX = 6f;

    [Header("Salto")]
    public float jumpForce = 7f;

    private Rigidbody rb;
    private float horizontalInput;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
    }

    void Update()
    {
        // Si la partida ha terminado, ignoramos el teclado
        if (GameManager.instance != null && GameManager.instance.isGameOver) return;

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
        // Si la partida ha terminado, frenamos la foca en seco y salimos
        if (GameManager.instance != null && GameManager.instance.isGameOver)
        {
            rb.linearVelocity = Vector3.zero;
            return;
        }

        Vector3 velocity = rb.linearVelocity;
        velocity.z = forwardSpeed;
        velocity.x = horizontalInput * sideSpeed;
        rb.linearVelocity = velocity;

        Vector3 clampedPosition = transform.position;
        clampedPosition.x = Mathf.Clamp(clampedPosition.x, -maxX, maxX);
        transform.position = clampedPosition;
    }

    bool IsGrounded()
    {
        return Physics.Raycast(transform.position, Vector3.down, 0.65f);
    }

    // Se ejecuta automáticamente cuando la foca choca físicamente contra algo sólido
    void OnCollisionEnter(Collision collision)
    {
        // Si chocamos contra un objeto con la etiqueta "Obstacle", fin de la partida
        if (collision.gameObject.CompareTag("Obstacle"))
        {
            if (GameManager.instance != null)
            {
                GameManager.instance.TriggerGameOver();
            }
        }
    }
}