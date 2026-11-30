using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager instance;

    private static bool isRestarting = false;

    [Header("Referencias de Juego")]
    public Transform playerTransform;

    [Header("Estado de Partida")]
    public bool hasStarted = false;
    public bool isGameOver = false;
    public bool isTransitioning = false;
    public bool isPaused = false;
    public int fishCount = 0;
    public float distance = 0f;

    private float startZ;
    private ArcticUIBuilder uiBuilder;

    // Control para detectar 3 peces recogidos seguidos
    private int fishComboCount = 0;
    private float lastFishTime = -10f;

    void Awake()
    {
        instance = this;
        Time.timeScale = 1f;
        GameSettings.EnsureLoaded();
    }

    void Start()
    {
        uiBuilder = FindAnyObjectByType<ArcticUIBuilder>();

        if (playerTransform == null)
        {
            SealController seal = FindAnyObjectByType<SealController>();
            if (seal != null) playerTransform = seal.transform;
        }

        if (playerTransform != null)
        {
            startZ = playerTransform.position.z;
        }

        ApplySettingsToScene();

        CameraFollow cam = FindAnyObjectByType<CameraFollow>();

        if (isRestarting)
        {
            isRestarting = false;
            if (cam != null) cam.SnapToGameplay();
            BeginRunImmediately();
        }
        else
        {
            hasStarted = false;
            isGameOver = false;
            isTransitioning = false;
            isPaused = false;
            if (cam != null) cam.EnterMenuShowcase();
            if (uiBuilder != null) uiBuilder.ShowStartScreen();
            if (AudioManager.instance != null) AudioManager.instance.PlayMenuMusic();
        }
    }

    void Update()
    {
        // Abrir o cerrar el menú de pausa únicamente con Escape durante la carrera activa
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (hasStarted && !isGameOver && !isTransitioning)
            {
                if (isPaused) ResumeGame();
                else PauseGame();
            }
        }

        if (hasStarted && !isGameOver && !isPaused && playerTransform != null)
        {
            distance = Mathf.Max(0f, playerTransform.position.z - startZ);
            if (uiBuilder != null)
            {
                uiBuilder.UpdateHUD(Mathf.FloorToInt(distance), fishCount);
            }
        }
    }

    public void PauseGame()
    {
        if (!hasStarted || isGameOver || isTransitioning || isPaused) return;

        isPaused = true;
        Time.timeScale = 0f;

        if (uiBuilder != null)
        {
            uiBuilder.ShowPauseScreen();
        }
    }

    public void ResumeGame()
    {
        if (!isPaused) return;

        isPaused = false;
        Time.timeScale = 1f;

        if (uiBuilder != null)
        {
            uiBuilder.ShowGameplayHUD();
        }
    }

    public void ApplySettingsToScene()
    {
        SealController seal = FindAnyObjectByType<SealController>();
        if (seal != null) seal.ApplyGameSettings();

        TrackGenerator trackGen = FindAnyObjectByType<TrackGenerator>();
        if (trackGen != null) trackGen.ApplyGameSettings();

        SnowballPursuit snowball = FindAnyObjectByType<SnowballPursuit>();
        if (snowball != null) snowball.ApplyGameSettings();
    }

    public void AddFish()
    {
        if (!hasStarted || isGameOver || isPaused) return;

        fishCount++;

        // Comprobamos si este pez es consecutivo al anterior (menos de 1.2 s de diferencia)
        if (Time.time - lastFishTime <= 1.2f)
        {
            fishComboCount++;
        }
        else
        {
            fishComboCount = 1;
        }
        lastFishTime = Time.time;

        if (fishComboCount >= 3)
        {
            fishComboCount = 0;
            if (AudioManager.instance != null) AudioManager.instance.PlayFishCombo();
        }
        else
        {
            if (AudioManager.instance != null) AudioManager.instance.PlayFishSingle();
        }

        if (uiBuilder != null)
        {
            uiBuilder.UpdateHUD(Mathf.FloorToInt(distance), fishCount);
        }
    }

    public void StartGame()
    {
        if (hasStarted || isTransitioning) return;

        ApplySettingsToScene();
        isTransitioning = true;

        if (uiBuilder != null)
        {
            uiBuilder.HideAllScreens();
        }

        if (AudioManager.instance != null)
        {
            AudioManager.instance.PlayGameplayMusic();
        }

        float transitionTime = 0.9f;

        SealController seal = FindAnyObjectByType<SealController>();
        if (seal != null)
        {
            seal.PlayIntroHop(transitionTime);
        }

        CameraFollow cam = FindAnyObjectByType<CameraFollow>();
        if (cam != null)
        {
            cam.StartTransitionToGameplay(transitionTime, BeginRunImmediately);
        }
        else
        {
            BeginRunImmediately();
        }
    }

    void BeginRunImmediately()
    {
        isTransitioning = false;
        hasStarted = true;
        isGameOver = false;
        isPaused = false;
        Time.timeScale = 1f;

        if (AudioManager.instance != null)
        {
            AudioManager.instance.PlayGameplayMusic();
        }

        if (uiBuilder != null)
        {
            uiBuilder.ShowGameplayHUD();
            uiBuilder.UpdateHUD(0, 0);
        }
    }

    public void TriggerGameOver()
    {
        if (isGameOver) return;

        isPaused = false;
        Time.timeScale = 1f;
        isGameOver = true;

        int finalDistance = Mathf.FloorToInt(distance);

        DifficultyMode mode = GameSettings.CurrentMode;
        bool isNewRecord = false;

        if (mode != DifficultyMode.Personalizado)
        {
            isNewRecord = GameSettings.TryRegisterBestDistance(mode, finalDistance);
        }

        int bestDistance = GameSettings.GetBestDistance(mode);

        if (uiBuilder != null)
        {
            uiBuilder.ShowGameOverScreen(finalDistance, fishCount, bestDistance, isNewRecord, mode);
        }
    }

    public void RestartGame()
    {
        isPaused = false;
        Time.timeScale = 1f;
        isRestarting = true;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void ReturnToMainMenu()
    {
        isPaused = false;
        Time.timeScale = 1f;
        isRestarting = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}