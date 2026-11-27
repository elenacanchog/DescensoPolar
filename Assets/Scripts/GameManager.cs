using UnityEngine;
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
    public int fishCount = 0;
    public float distance = 0f;

    private float startZ;
    private ArcticUIBuilder uiBuilder;

    void Awake()
    {
        instance = this;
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
            if (cam != null) cam.EnterMenuShowcase();
            if (uiBuilder != null) uiBuilder.ShowStartScreen();
        }
    }

    void Update()
    {
        if (hasStarted && !isGameOver && playerTransform != null)
        {
            distance = Mathf.Max(0f, playerTransform.position.z - startZ);
            if (uiBuilder != null)
            {
                uiBuilder.UpdateHUD(Mathf.FloorToInt(distance), fishCount);
            }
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
        if (!hasStarted || isGameOver) return;

        fishCount++;
        if (uiBuilder != null)
        {
            uiBuilder.UpdateHUD(Mathf.FloorToInt(distance), fishCount);
        }
    }

    // Llamado al pulsar "JUGAR" en la pantalla de inicio: lanza la transición de cámara
    public void StartGame()
    {
        if (hasStarted || isTransitioning) return;

        ApplySettingsToScene();
        isTransitioning = true;

        if (uiBuilder != null)
        {
            uiBuilder.HideAllScreens();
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

        if (uiBuilder != null)
        {
            uiBuilder.ShowGameplayHUD();
            uiBuilder.UpdateHUD(0, 0);
        }
    }

    public void TriggerGameOver()
    {
        if (isGameOver) return;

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
        isRestarting = true;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void ReturnToMainMenu()
    {
        isRestarting = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}