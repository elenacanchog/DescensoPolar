using UnityEngine;
using UnityEngine.InputSystem;

public class SealController : MonoBehaviour
{
    [Header("Velocidad y Movimiento")]
    public float forwardSpeed = 12f;   // Velocidad hacia adelante
    public float sideSpeed = 10f;      // Velocidad de giro izquierda/derecha
    public float maxX = 6f;            // Límite lateral para no salirse del suelo

    [Header("Salto")]
    public float jumpForce = 7f;       // Fuerza del salto

    private Rigidbody rb;
    private float horizontalInput;

    void Start()
    {
        // Guardamos una referencia al Rigidbody de la Foca al iniciar
        rb = GetComponent<Rigidbody>();
    }

    void Update()
    {
        // 1. Comprobamos si pulsas A/D o Flechas izquierda/derecha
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

            // 2. Si pulsas Espacio y la foca está tocando el suelo, saltamos
            if (Keyboard.current.spaceKey.wasPressedThisFrame && IsGrounded())
            {
                rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
            }
        }
    }

    void FixedUpdate()
    {
        // Movemos la foca hacia adelante (Z) y hacia los lados (X), respetando la caída (Y)
        Vector3 velocity = rb.linearVelocity;
        velocity.z = forwardSpeed;
        velocity.x = horizontalInput * sideSpeed;
        rb.linearVelocity = velocity;

        // Evitamos que la foca se salga de los bordes laterales del suelo
        Vector3 clampedPosition = transform.position;
        clampedPosition.x = Mathf.Clamp(clampedPosition.x, -maxX, maxX);
        transform.position = clampedPosition;
    }

    // Lanza un rayo invisible de 0.65 metros hacia abajo para saber si toca el suelo
    bool IsGrounded()
    {
        return Physics.Raycast(transform.position, Vector3.down, 0.65f);
    }
}
