using UnityEngine;

public class GameManager : MonoBehaviour
{
    // "instance" permite que cualquier otro script (como los peces o la foca)
    // pueda hablar con el GameManager fácilmente sin tener que conectarlo a mano
    public static GameManager instance;

    [Header("Referencias")]
    public Transform playerTransform; // Aquí conectaremos a la Foca

    [Header("Estado y Puntuación")]
    public bool isGameOver = false;
    public int fishCount = 0;         // Peces recogidos
    public float distance = 0f;       // Metros recorridos

    private float startZ;             // Posición Z donde empieza la foca

    void Awake()
    {
        // Guardamos este objeto como el único GameManager activo
        instance = this;
    }

    void Start()
    {
        // Anotamos en qué punto Z empieza la foca (-20) para calcular bien los metros
        if (playerTransform != null)
        {
            startZ = playerTransform.position.z;
        }
    }

    void Update()
    {
        // Mientras no hayamos chocado, calculamos los metros avanzados
        if (!isGameOver && playerTransform != null)
        {
            distance = playerTransform.position.z - startZ;
        }
    }

    // Este método lo llamará el pez cuando la foca lo toque
    public void AddFish()
    {
        if (isGameOver) return;

        fishCount++;
        Debug.Log("Peces: " + fishCount + " | Distancia: " + Mathf.FloorToInt(distance) + " m");
    }

    // Este método lo llamará la foca cuando choque contra un obstáculo
    public void TriggerGameOver()
    {
        if (isGameOver) return;

        isGameOver = true;
        Debug.Log("¡GAME OVER! Distancia final: " + Mathf.FloorToInt(distance) + " m | Peces totales: " + fishCount);
    }
}
