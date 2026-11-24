using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [Header("Objetivo a seguir")]
    public Transform target;          // Aquí conectaremos a la Foca

    [Header("Ajustes de Cámara")]
    public Vector3 offset = new Vector3(0f, 4f, -7f); // Distancia respecto a la foca
    public float sideSmoothness = 5f; // Suavidad al seguir el giro lateral

    void LateUpdate()
    {
        // Si todavía no hemos asignado la Foca en el Inspector, salimos para evitar errores
        if (target == null) return;

        // 1. Eje X (Izquierda/Derecha): sigue a la foca con un movimiento suave
        float targetX = Mathf.Lerp(transform.position.x, target.position.x + offset.x, sideSmoothness * Time.deltaTime);

        // 2. Eje Y (Altura): mantiene fija la altura actual de la cámara
        float targetY = transform.position.y;

        // 3. Eje Z (Profundidad): se mantiene siempre 7 metros por detrás de la foca
        float targetZ = target.position.z + offset.z;

        // Aplicamos la nueva posición calculada a la cámara
        transform.position = new Vector3(targetX, targetY, targetZ);
    }
}
