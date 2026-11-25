using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager instance;

    // Esta variable "static" sobrevive cuando se recarga la escena al pulsar Reintentar
    private static bool isRestarting = false;

    [Header("Referencias de Juego")]
    public Transform playerTransform;

    [Header("Interfaz (UI)")]
    public TextMeshProUGUI distanceText;
    public TextMeshProUGUI fishText;
    public GameObject startPanel;
    public GameObject gameOverPanel;
    public TextMeshProUGUI summaryText;

    [Header("Estado de Partida")]
    public bool hasStarted = false;
    public bool isGameOver = false;
    public int fishCount = 0;
    public float distance = 0f;

    private float startZ;

    void Awake()
    {
        instance = this;
    }

    void Start()
    {
        if (playerTransform != null)
        {
            startZ = playerTransform.position.z;
        }

        if (gameOverPanel != null) gameOverPanel.SetActive(false);

        // Si venimos de pulsar "Reintentar", arrancamos la partida directamente
        if (isRestarting)
        {
            isRestarting = false;
            StartGame();
        }
        else
        {
            // Si es la primera vez que abrimos el juego, mostramos el menú inicial
            if (startPanel != null) startPanel.SetActive(true);
        }

        UpdateHUD();
    }

    void Update()
    {
        if (hasStarted && !isGameOver && playerTransform != null)
        {
            distance = playerTransform.position.z - startZ;
            UpdateHUD();
        }
    }

    void UpdateHUD()
    {
        if (distanceText != null)
            distanceText.text = Mathf.FloorToInt(distance) + " m";

        if (fishText != null)
            fishText.text = "Peces: " + fishCount;
    }

    public void AddFish()
    {
        if (!hasStarted || isGameOver) return;

        fishCount++;
        UpdateHUD();
    }

    public void StartGame()
    {
        hasStarted = true;
        if (startPanel != null)
        {
            startPanel.SetActive(false);
        }
    }

    public void TriggerGameOver()
    {
        if (isGameOver) return;

        isGameOver = true;
        int finalDistance = Mathf.FloorToInt(distance);

        int bestDistance = PlayerPrefs.GetInt("BestDistance", 0);
        if (finalDistance > bestDistance)
        {
            bestDistance = finalDistance;
            PlayerPrefs.SetInt("BestDistance", bestDistance);
            PlayerPrefs.Save();
        }

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
        }

        if (summaryText != null)
        {
            summaryText.text = "Distancia: " + finalDistance + " m\n" +
                               "Peces recogidos: " + fishCount + "\n" +
                               "Récord: " + bestDistance + " m";
        }
    }

    public void RestartGame()
    {
        // Dejamos marcado que estamos reiniciando antes de recargar la escena
        isRestarting = true;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}