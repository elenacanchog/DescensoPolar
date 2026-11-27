using UnityEngine;

public enum DifficultyMode
{
    Facil = 0,          // Paseo Ártico
    Normal = 1,         // Travesía Glacial
    Dificil = 2,        // Avalancha Extrema
    Personalizado = 3   // Personalizado
}

public static class GameSettings
{
    private const string KEY_MODE = "Settings_Mode";
    private const string KEY_VOLUME = "Settings_Volume";
    private const string KEY_INIT_SPEED = "Settings_InitSpeed";
    private const string KEY_ACCEL = "Settings_Accel";
    private const string KEY_MAX_SPEED = "Settings_MaxSpeed";
    private const string KEY_INF_SPEED = "Settings_InfSpeed";
    private const string KEY_DENSITY = "Settings_Density";
    private const string KEY_OBS_PINE = "Settings_ObsPine";
    private const string KEY_OBS_ROCK = "Settings_ObsRock";
    private const string KEY_OBS_SNOWMAN = "Settings_ObsSnowman";
    private const string KEY_OBS_LOG = "Settings_ObsLog";
    private const string KEY_OBS_HOLE = "Settings_ObsHole";
    private const string KEY_BALL_ENABLED = "Settings_BallEnabled";
    private const string KEY_BALL_FREQ = "Settings_BallFreq";
    private const string KEY_FISH_ENABLED = "Settings_FishEnabled";

    private static bool isLoaded = false;

    public static DifficultyMode CurrentMode { get; private set; } = DifficultyMode.Normal;
    public static float MasterVolume { get; private set; } = 1f;

    // Parámetros del modo Personalizado
    public static float CustomInitialSpeed { get; private set; } = 12f;
    public static float CustomAcceleration { get; private set; } = 0.25f;
    public static float CustomMaxSpeed { get; private set; } = 24f;
    public static bool CustomInfiniteMaxSpeed { get; private set; } = false;
    public static int CustomDensityIndex { get; private set; } = 1; // 0 = Baja, 1 = Normal, 2 = Alta

    public static bool CustomEnablePines { get; private set; } = true;
    public static bool CustomEnableRocks { get; private set; } = true;
    public static bool CustomEnableSnowmen { get; private set; } = true;
    public static bool CustomEnableLogs { get; private set; } = true;
    public static bool CustomEnableIceHoles { get; private set; } = true;

    public static bool CustomSnowballEnabled { get; private set; } = true;
    public static float CustomSnowballFrequency { get; private set; } = 14f; // Segundos entre bolas
    public static bool CustomFishEnabled { get; private set; } = true;

    public static void EnsureLoaded()
    {
        if (isLoaded) return;
        isLoaded = true;

        CurrentMode = (DifficultyMode)PlayerPrefs.GetInt(KEY_MODE, (int)DifficultyMode.Normal);
        MasterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(KEY_VOLUME, 1f));
        AudioListener.volume = MasterVolume;

        CustomInitialSpeed = Mathf.Clamp(PlayerPrefs.GetFloat(KEY_INIT_SPEED, 12f), 8f, 22f);
        CustomAcceleration = Mathf.Clamp(PlayerPrefs.GetFloat(KEY_ACCEL, 0.25f), 0f, 0.60f);
        CustomMaxSpeed = Mathf.Clamp(PlayerPrefs.GetFloat(KEY_MAX_SPEED, 24f), 16f, 45f);
        CustomInfiniteMaxSpeed = PlayerPrefs.GetInt(KEY_INF_SPEED, 0) == 1;
        CustomDensityIndex = Mathf.Clamp(PlayerPrefs.GetInt(KEY_DENSITY, 1), 0, 2);

        CustomEnablePines = PlayerPrefs.GetInt(KEY_OBS_PINE, 1) == 1;
        CustomEnableRocks = PlayerPrefs.GetInt(KEY_OBS_ROCK, 1) == 1;
        CustomEnableSnowmen = PlayerPrefs.GetInt(KEY_OBS_SNOWMAN, 1) == 1;
        CustomEnableLogs = PlayerPrefs.GetInt(KEY_OBS_LOG, 1) == 1;
        CustomEnableIceHoles = PlayerPrefs.GetInt(KEY_OBS_HOLE, 1) == 1;

        if (!HasAnyObstacleEnabled())
        {
            CustomEnablePines = true;
        }

        CustomSnowballEnabled = PlayerPrefs.GetInt(KEY_BALL_ENABLED, 1) == 1;
        CustomSnowballFrequency = Mathf.Clamp(PlayerPrefs.GetFloat(KEY_BALL_FREQ, 14f), 5f, 30f);
        CustomFishEnabled = PlayerPrefs.GetInt(KEY_FISH_ENABLED, 1) == 1;
    }

    public static void SaveAll()
    {
        PlayerPrefs.SetInt(KEY_MODE, (int)CurrentMode);
        PlayerPrefs.SetFloat(KEY_VOLUME, MasterVolume);

        PlayerPrefs.SetFloat(KEY_INIT_SPEED, CustomInitialSpeed);
        PlayerPrefs.SetFloat(KEY_ACCEL, CustomAcceleration);
        PlayerPrefs.SetFloat(KEY_MAX_SPEED, CustomMaxSpeed);
        PlayerPrefs.SetInt(KEY_INF_SPEED, CustomInfiniteMaxSpeed ? 1 : 0);
        PlayerPrefs.SetInt(KEY_DENSITY, CustomDensityIndex);

        PlayerPrefs.SetInt(KEY_OBS_PINE, CustomEnablePines ? 1 : 0);
        PlayerPrefs.SetInt(KEY_OBS_ROCK, CustomEnableRocks ? 1 : 0);
        PlayerPrefs.SetInt(KEY_OBS_SNOWMAN, CustomEnableSnowmen ? 1 : 0);
        PlayerPrefs.SetInt(KEY_OBS_LOG, CustomEnableLogs ? 1 : 0);
        PlayerPrefs.SetInt(KEY_OBS_HOLE, CustomEnableIceHoles ? 1 : 0);

        PlayerPrefs.SetInt(KEY_BALL_ENABLED, CustomSnowballEnabled ? 1 : 0);
        PlayerPrefs.SetFloat(KEY_BALL_FREQ, CustomSnowballFrequency);
        PlayerPrefs.SetInt(KEY_FISH_ENABLED, CustomFishEnabled ? 1 : 0);
        PlayerPrefs.Save();
    }

    public static void SetMode(DifficultyMode mode)
    {
        EnsureLoaded();
        CurrentMode = mode;
        SaveAll();
    }

    public static void SetVolume(float vol)
    {
        EnsureLoaded();
        MasterVolume = Mathf.Clamp01(vol);
        AudioListener.volume = MasterVolume;
        SaveAll();
    }

    public static void SetCustomSpeeds(float initSpeed, float accel, float maxSpeed, bool infiniteMax)
    {
        EnsureLoaded();
        CustomInitialSpeed = initSpeed;
        CustomAcceleration = accel;
        CustomMaxSpeed = Mathf.Max(initSpeed + 2f, maxSpeed);
        CustomInfiniteMaxSpeed = infiniteMax;
        SaveAll();
    }

    public static void SetCustomDensity(int densityIndex)
    {
        EnsureLoaded();
        CustomDensityIndex = Mathf.Clamp(densityIndex, 0, 2);
        SaveAll();
    }

    public static void SetCustomSnowball(bool enabled, float frequencySeconds)
    {
        EnsureLoaded();
        CustomSnowballEnabled = enabled;
        CustomSnowballFrequency = Mathf.Clamp(frequencySeconds, 5f, 30f);
        SaveAll();
    }

    public static void SetCustomFish(bool enabled)
    {
        EnsureLoaded();
        CustomFishEnabled = enabled;
        SaveAll();
    }

    public static bool SetObstacleToggle(int index, bool value)
    {
        EnsureLoaded();
        bool prevPines = CustomEnablePines;
        bool prevRocks = CustomEnableRocks;
        bool prevSnowmen = CustomEnableSnowmen;
        bool prevLogs = CustomEnableLogs;
        bool prevHoles = CustomEnableIceHoles;

        switch (index)
        {
            case 0: CustomEnablePines = value; break;
            case 1: CustomEnableRocks = value; break;
            case 2: CustomEnableSnowmen = value; break;
            case 3: CustomEnableLogs = value; break;
            case 4: CustomEnableIceHoles = value; break;
        }

        // Seguridad: siempre debe quedar al menos 1 tipo de obstáculo marcado
        if (!HasAnyObstacleEnabled())
        {
            CustomEnablePines = prevPines;
            CustomEnableRocks = prevRocks;
            CustomEnableSnowmen = prevSnowmen;
            CustomEnableLogs = prevLogs;
            CustomEnableIceHoles = prevHoles;
            return false;
        }

        SaveAll();
        return true;
    }

    public static bool HasAnyObstacleEnabled()
    {
        return CustomEnablePines || CustomEnableRocks || CustomEnableSnowmen || CustomEnableLogs || CustomEnableIceHoles;
    }

    public static string GetModeDisplayName(DifficultyMode mode)
    {
        switch (mode)
        {
            case DifficultyMode.Facil: return "Paseo Ártico (Fácil)";
            case DifficultyMode.Normal: return "Travesía Glacial (Normal)";
            case DifficultyMode.Dificil: return "Avalancha Extrema (Difícil)";
            case DifficultyMode.Personalizado: return "Personalizado";
            default: return "Travesía Glacial";
        }
    }

    public static string GetModeShortName(DifficultyMode mode)
    {
        switch (mode)
        {
            case DifficultyMode.Facil: return "Paseo Ártico";
            case DifficultyMode.Normal: return "Travesía Glacial";
            case DifficultyMode.Dificil: return "Avalancha Extrema";
            case DifficultyMode.Personalizado: return "Personalizado";
            default: return "Travesía Glacial";
        }
    }

    public static string GetModeDescription(DifficultyMode mode)
    {
        switch (mode)
        {
            case DifficultyMode.Facil:
                return "Ritmo relajado (10 -> 16 m/s), pocos obstáculos en pista y sin bolas de nieve persecutoras.";
            case DifficultyMode.Normal:
                return "La experiencia clásica equilibrada (12 -> 24 m/s), densidad media de obstáculos y bolas de nieve ocasionales.";
            case DifficultyMode.Dificil:
                return "Arranque veloz (16 -> 32 m/s), aceleración intensa, pista cargada de obstáculos y bolas de nieve frecuentes.";
            case DifficultyMode.Personalizado:
                return "Ajusta a tu gusto la velocidad inicial, límite infinito, obstáculos activos, peces y frecuencia de bolas de nieve.";
            default:
                return "";
        }
    }

    public static float GetActiveInitialSpeed()
    {
        EnsureLoaded();
        switch (CurrentMode)
        {
            case DifficultyMode.Facil: return 10f;
            case DifficultyMode.Normal: return 12f;
            case DifficultyMode.Dificil: return 16f;
            default: return CustomInitialSpeed;
        }
    }

    public static float GetActiveMaxSpeed()
    {
        EnsureLoaded();
        switch (CurrentMode)
        {
            case DifficultyMode.Facil: return 16f;
            case DifficultyMode.Normal: return 24f;
            case DifficultyMode.Dificil: return 32f;
            default: return CustomInfiniteMaxSpeed ? 99999f : CustomMaxSpeed;
        }
    }

    public static float GetActiveAcceleration()
    {
        EnsureLoaded();
        switch (CurrentMode)
        {
            case DifficultyMode.Facil: return 0.12f;
            case DifficultyMode.Normal: return 0.25f;
            case DifficultyMode.Dificil: return 0.42f;
            default: return CustomAcceleration;
        }
    }

    public static float GetActiveObstacleProbability()
    {
        EnsureLoaded();
        switch (CurrentMode)
        {
            case DifficultyMode.Facil: return 0.45f;
            case DifficultyMode.Normal: return 0.70f;
            case DifficultyMode.Dificil: return 0.88f;
            default:
                if (CustomDensityIndex == 0) return 0.45f;
                if (CustomDensityIndex == 2) return 0.90f;
                return 0.70f;
        }
    }

    public static bool GetActiveSnowballEnabled()
    {
        EnsureLoaded();
        switch (CurrentMode)
        {
            case DifficultyMode.Facil: return false;
            case DifficultyMode.Normal: return true;
            case DifficultyMode.Dificil: return true;
            default: return CustomSnowballEnabled;
        }
    }

    public static float GetActiveSnowballInterval()
    {
        EnsureLoaded();
        switch (CurrentMode)
        {
            case DifficultyMode.Facil: return 20f;
            case DifficultyMode.Normal: return 14f;
            case DifficultyMode.Dificil: return 8f;
            default: return CustomSnowballFrequency;
        }
    }

    public static float GetActiveSnowballExtraSpeed()
    {
        EnsureLoaded();
        switch (CurrentMode)
        {
            case DifficultyMode.Dificil: return 6.0f;
            default: return 4.8f;
        }
    }

    public static bool GetActiveFishEnabled()
    {
        EnsureLoaded();
        if (CurrentMode == DifficultyMode.Personalizado) return CustomFishEnabled;
        return true;
    }

    public static bool IsObstaclePrefabAllowed(GameObject prefab)
    {
        EnsureLoaded();
        if (prefab == null) return false;
        if (CurrentMode != DifficultyMode.Personalizado) return true;

        string n = prefab.name.ToLowerInvariant();

        if (n.Contains("pino") || n.Contains("pine") || n.Contains("tree"))
            return CustomEnablePines;

        if (n.Contains("roca") || n.Contains("rock") || n.Contains("stone"))
            return CustomEnableRocks;

        if (n.Contains("muñeco") || n.Contains("muneco") || n.Contains("snowman"))
            return CustomEnableSnowmen;

        if (n.Contains("tronco") || n.Contains("log"))
            return CustomEnableLogs;

        if (n.Contains("agujero") || n.Contains("hole") || n.Contains("foca") || n.Contains("seal"))
            return CustomEnableIceHoles;

        return true;
    }

    // Récords separados por cada modo
    public static int GetBestDistance(DifficultyMode mode)
    {
        int legacyGlobal = PlayerPrefs.GetInt("BestDistance", 0);
        string key = "BestDistance_" + mode.ToString();
        if (mode == DifficultyMode.Normal && !PlayerPrefs.HasKey(key) && legacyGlobal > 0)
        {
            return legacyGlobal;
        }
        return PlayerPrefs.GetInt(key, 0);
    }

    public static bool TryRegisterBestDistance(DifficultyMode mode, int distance)
    {
        int currentBest = GetBestDistance(mode);
        if (distance > currentBest)
        {
            PlayerPrefs.SetInt("BestDistance_" + mode.ToString(), distance);
            if (mode == DifficultyMode.Normal)
            {
                PlayerPrefs.SetInt("BestDistance", distance);
            }
            PlayerPrefs.Save();
            return true;
        }
        return false;
    }
}