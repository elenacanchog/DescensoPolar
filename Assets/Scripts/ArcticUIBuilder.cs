using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class ArcticUIBuilder : MonoBehaviour
{
    [Header("Tus 3 Fuentes Heladas (Arrástralas aquí)")]
    public TMP_FontAsset titleFont;       // SnowtopCaps SDF
    public TMP_FontAsset gameOverFont;    // IceCaps SDF
    public TMP_FontAsset uiFont;          // Fredoka-Bold SDF

    [Header("Título DESCENSO POLAR (puedes tocar estos valores)")]
    public float titleFontSize = 96f;
    public float titleLetterSpacing = 4f;            // Separación extra entre letras
    public Color titleGlowColor = new Color(0.30f, 0.95f, 1f, 0.85f); // Halo de aurora
    [Range(0f, 0.6f)] public float titleGlowSize = 0.35f;
    [Range(0f, 1f)] public float titleBackdropDarkness = 0.55f;      // Sombra detrás del título
    public float letterWaveHeight = 4f;              // Cuánto suben y bajan las letras
    public float letterWaveSpeed = 2.4f;
    public string taglineText = "Deslízate  •  Esquiva  •  Sobrevive";

    // Sprites procedurales con bordes redondeados
    private Sprite roundedPanelSprite;
    private Sprite roundedOutlineSprite;
    private Sprite pillSprite;
    private Sprite circleSprite;
    private Sprite softGlowSprite;

    // Efectos del título
    private CanvasGroup titleGroup;
    private CanvasGroup taglineGroup;
    private RectTransform taglineRect;
    private Material titleGlowMaterial;
    private Image playButtonGlow;
    private float titleIntroTimer = 0f;

    // Pantallas principales
    private GameObject startScreenRoot;
    private GameObject settingsModalRoot;
    private GameObject hudRoot;
    private GameObject gameOverRoot;

    // Textos dinámicos de Inicio y HUD
    private RectTransform titleRect;
    private float titleBaseY = -18f;
    private float taglineBaseY = -150f;
    private TextMeshProUGUI startModeBadgeText;
    private TextMeshProUGUI startRecordText;
    private TextMeshProUGUI hudDistanceText;
    private TextMeshProUGUI hudFishText;

    // Controles del Pop-up de Configuración
    private Slider volumeSlider;
    private TextMeshProUGUI volumeValueText;
    private Image[] modeButtonImages = new Image[4];
    private TextMeshProUGUI[] modeButtonLabels = new TextMeshProUGUI[4];
    private TextMeshProUGUI modeDescriptionText;

    private CanvasGroup customSectionGroup;
    private Slider initSpeedSlider;
    private TextMeshProUGUI initSpeedValueText;
    private Slider accelSlider;
    private TextMeshProUGUI accelValueText;
    private Slider maxSpeedSlider;
    private TextMeshProUGUI maxSpeedValueText;
    private Toggle infiniteSpeedToggle;

    private Image[] densityButtonImages = new Image[3];
    private Toggle[] obstacleToggles = new Toggle[5];
    private Toggle snowballToggle;
    private Slider snowballFreqSlider;
    private TextMeshProUGUI snowballFreqValueText;
    private Toggle fishToggle;

    // Controles de Game Over
    private RectTransform gameOverCardRect;
    private GameObject newRecordBadge;
    private RectTransform gameOverStatsBoxRect;
    private TextMeshProUGUI gameOverStatsText;
    private RectTransform gameOverRetryBtnRect;
    private RectTransform gameOverMenuBtnRect;

    // Controles de Pausa
    private GameObject pauseRoot;
    private RectTransform pauseCardRect;
    private Slider pauseVolumeSlider;
    private TextMeshProUGUI pauseVolumeValueText;

    private bool isRefreshingUI = false;
    private float cardAnimTimer = 0f;
    private RectTransform activeAnimatedCard;

    // Paleta de colores Ártico Nocturno + Aurora Boreal
    private readonly Color colCardBg = new Color(0.04f, 0.10f, 0.19f, 0.90f);
    private readonly Color colSubCardBg = new Color(0.07f, 0.16f, 0.28f, 0.85f);
    private readonly Color colAuroraCyan = new Color(0.22f, 0.88f, 0.82f, 1f);
    private readonly Color colAuroraEmerald = new Color(0.16f, 0.78f, 0.56f, 1f);
    private readonly Color colIceBorder = new Color(0.45f, 0.88f, 0.98f, 0.65f);
    private readonly Color colButtonNeutral = new Color(0.11f, 0.23f, 0.38f, 0.95f);
    private readonly Color colTextIce = new Color(0.84f, 0.96f, 1f, 1f);
    private readonly Color colTextMuted = new Color(0.62f, 0.80f, 0.92f, 1f);
    private readonly Color colGold = new Color(1f, 0.84f, 0.28f, 1f);

    void Awake()
    {
        GameSettings.EnsureLoaded();
        ConfigureCanvasScaler();
        HideLegacyPlaceholders();
        CreateProceduralSprites();

        BuildHUD();
        BuildStartScreen();
        BuildSettingsModal();
        BuildGameOverScreen();
        BuildPauseScreen();

        RefreshSettingsUI();
        RefreshStartBadges();
        titleIntroTimer = 0f;
    }

    void Update()
    {
        if (startScreenRoot != null && startScreenRoot.activeSelf && titleRect != null)
        {
            float time = Time.unscaledTime;

            // Flotación suave del título (las letras además hacen una ola, ver TitleLetterFX)
            float bob = Mathf.Sin(time * 1.6f) * 3f;
            titleRect.anchoredPosition = new Vector2(0f, titleBaseY + bob);

            // Entrada del título: aparece y "rebota" un poco al llegar a su tamaño
            if (titleIntroTimer < 2f)
            {
                titleIntroTimer += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(titleIntroTimer / 0.85f);
                float s = Mathf.LerpUnclamped(0.65f, 1f, EaseOutBack(t));
                titleRect.localScale = new Vector3(s, s, 1f);
                if (titleGroup != null) titleGroup.alpha = Mathf.Clamp01(t * 2.5f);

                // El subtítulo aparece un poco después, deslizándose hacia arriba
                float tt = Mathf.Clamp01((titleIntroTimer - 0.55f) / 0.6f);
                if (taglineGroup != null) taglineGroup.alpha = tt;
                if (taglineRect != null)
                {
                    Vector2 p = taglineRect.anchoredPosition;
                    taglineRect.anchoredPosition = new Vector2(p.x, taglineBaseY - (1f - EaseOutCubic(tt)) * 14f);
                }
            }

            // El halo de aurora del título "respira"
            if (titleGlowMaterial != null)
            {
                Color c = titleGlowColor;
                c.a *= 0.75f + 0.25f * Mathf.Sin(time * 1.3f);
                titleGlowMaterial.SetColor("_UnderlayColor", c);
            }

            // Brillo que late detrás del botón JUGAR para invitar a pulsarlo
            if (playButtonGlow != null)
            {
                Color g = colAuroraEmerald;
                g.a = 0.22f + 0.18f * (0.5f + 0.5f * Mathf.Sin(time * 2.6f));
                playButtonGlow.color = g;
            }
        }

        // Animación suave de entrada para tarjetas emergentes
        if (activeAnimatedCard != null && cardAnimTimer < 1f)
        {
            cardAnimTimer += Time.unscaledDeltaTime * 5.5f;
            float t = Mathf.Clamp01(cardAnimTimer);
            float ease = 1f - Mathf.Pow(1f - t, 3f);
            activeAnimatedCard.localScale = Vector3.Lerp(Vector3.one * 0.88f, Vector3.one, ease);
        }
    }

    void ConfigureCanvasScaler()
    {
        CanvasScaler scaler = GetComponent<CanvasScaler>();
        if (scaler == null) scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        // Resolución base 1280x720: escala proporcionalmente para verse grande y nítida en cualquier ventana
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        if (GetComponent<GraphicRaycaster>() == null)
        {
            gameObject.AddComponent<GraphicRaycaster>();
        }
    }

    void HideLegacyPlaceholders()
    {
        for (int i = 0; i < transform.childCount; i++)
        {
            transform.GetChild(i).gameObject.SetActive(false);
        }
    }

    void CreateProceduralSprites()
    {
        roundedPanelSprite = GenerateRoundedRectSprite(64, 64, 18, false);
        roundedOutlineSprite = GenerateRoundedRectSprite(64, 64, 18, true);
        pillSprite = GenerateRoundedRectSprite(64, 64, 28, false);
        circleSprite = GenerateCircleSprite(48);
        softGlowSprite = GenerateSoftGlowSprite(128);
    }

    // Mancha redonda difuminada (centro opaco, bordes transparentes) para halos y sombras suaves
    Sprite GenerateSoftGlowSprite(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        float c = (size - 1) * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / c;
                float a = Mathf.Clamp01(1f - d);
                a = a * a * (3f - 2f * a); // suavizado
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
    }

    static float EaseOutCubic(float t)
    {
        return 1f - Mathf.Pow(1f - t, 3f);
    }

    Sprite GenerateRoundedRectSprite(int width, int height, int radius, bool borderOnly)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        int borderThickness = 3;

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float dist = DistanceToRoundedBox(x + 0.5f, y + 0.5f, width, height, radius);
                float alpha = Mathf.Clamp01(0.5f - dist);

                if (borderOnly)
                {
                    float innerAlpha = Mathf.Clamp01(0.5f - (dist + borderThickness));
                    alpha = Mathf.Clamp01(alpha - innerAlpha);
                }

                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        tex.Apply();

        Vector4 border = new Vector4(radius, radius, radius, radius);
        return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
    }

    float DistanceToRoundedBox(float px, float py, float w, float h, float r)
    {
        float cx = Mathf.Clamp(px, r, w - r);
        float cy = Mathf.Clamp(py, r, h - r);
        return Vector2.Distance(new Vector2(px, py), new Vector2(cx, cy)) - r;
    }

    Sprite GenerateCircleSprite(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float center = size * 0.5f;
        float radius = center - 1.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(center, center));
                float a = Mathf.Clamp01(radius - d + 0.5f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    // =========================================================================
    // 1. MARCADOR EN PARTIDA (HUD)
    // =========================================================================
    void BuildHUD()
    {
        hudRoot = CreateFullRect("Arctic_HUD", transform);

        // Cápsula superior izquierda: Distancia
        RectTransform distCard = CreateCard(hudRoot.transform, "HUD_Distancia", new Vector2(220f, 60f), colCardBg, colIceBorder);
        distCard.anchorMin = new Vector2(0f, 1f);
        distCard.anchorMax = new Vector2(0f, 1f);
        distCard.pivot = new Vector2(0f, 1f);
        distCard.anchoredPosition = new Vector2(28f, -24f);

        hudDistanceText = CreateTMP(distCard, "DistVal", "0 m", uiFont, 32, Color.white, TextAlignmentOptions.Center);
        StretchFull(hudDistanceText.rectTransform, 10f, 0f);

        // Cápsula superior derecha: Peces
        RectTransform fishCard = CreateCard(hudRoot.transform, "HUD_Peces", new Vector2(240f, 60f), colCardBg, colAuroraCyan);
        fishCard.anchorMin = new Vector2(1f, 1f);
        fishCard.anchorMax = new Vector2(1f, 1f);
        fishCard.pivot = new Vector2(1f, 1f);
        fishCard.anchoredPosition = new Vector2(-28f, -24f);

        hudFishText = CreateTMP(fishCard, "FishVal", "Peces: 0", uiFont, 30, colTextIce, TextAlignmentOptions.Center);
        StretchFull(hudFishText.rectTransform, 10f, 0f);

        hudRoot.SetActive(false);
    }

    // =========================================================================
    // 2. PANTALLA DE INICIO
    // =========================================================================
    void BuildStartScreen()
    {
        startScreenRoot = CreateFullRect("Arctic_StartScreen", transform);

        // Contenedor del título arriba del todo
        GameObject titleHolder = new GameObject("TitleHolder");
        titleHolder.transform.SetParent(startScreenRoot.transform, false);
        titleRect = titleHolder.AddComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0.5f, 1f);
        titleRect.anchorMax = new Vector2(0.5f, 1f);
        titleRect.pivot = new Vector2(0.5f, 1f);
        titleRect.sizeDelta = new Vector2(1180f, 124f);
        titleRect.anchoredPosition = new Vector2(0f, titleBaseY);
        titleGroup = titleHolder.AddComponent<CanvasGroup>();
        titleGroup.blocksRaycasts = false;

        // Capa 0: sombra ovalada muy suave detrás del título para que destaque sobre la aurora brillante
        RectTransform titleShade = CreatePanel(titleRect, "TituloSombraSuave", new Color(0.01f, 0.04f, 0.12f, titleBackdropDarkness), null);
        titleShade.GetComponent<Image>().sprite = softGlowSprite;
        titleShade.GetComponent<Image>().raycastTarget = false;
        StretchFull(titleShade, -90f, -55f);

        // Capa 1: halo de aurora (solo el resplandor, sin letra) que late suavemente
        TextMeshProUGUI glowTMP = CreateTitleLayer("TituloHaloAurora");
        ApplyAuroraGlowMaterial(glowTMP);

        // Capa 2: capa trasera 100% blanca, rellena el interior de los copos de nieve sin manchas negras
        TextMeshProUGUI snowBackingTMP = CreateTitleLayer("TituloSnowBacking");
        ApplySnowFillMaterial(snowBackingTMP);

        // Capa 3: capa delantera, blanco nieve arriba y un degradado de hielo más profundo abajo
        TextMeshProUGUI titleTMP = CreateTitleLayer("TituloDescensoPolar");
        titleTMP.enableVertexGradient = true;
        titleTMP.colorGradient = new VertexGradient(
            Color.white,
            Color.white,
            new Color(0.16f, 0.62f, 1f, 1f),
            new Color(0.30f, 0.86f, 1f, 1f)
        );
        ApplyCleanIceStyle(titleTMP, new Color(0.04f, 0.18f, 0.40f, 1f), 0.05f);

        // Ola de letras + destello de luz que recorre el título
        TitleLetterFX fx = titleHolder.AddComponent<TitleLetterFX>();
        fx.layers = new TMP_Text[] { glowTMP, snowBackingTMP, titleTMP };
        fx.shimmerLayer = titleTMP;
        fx.waveHeight = letterWaveHeight;
        fx.waveSpeed = letterWaveSpeed;

        // Subtítulo pequeño con dos líneas decorativas a los lados
        BuildTagline();

        // Tarjeta inferior compacta (214 px) para dejar libre toda la silueta de la foquita
        RectTransform bottomDock = CreateCard(startScreenRoot.transform, "StartDock", new Vector2(600f, 214f), colCardBg, colIceBorder);
        bottomDock.anchorMin = new Vector2(0.5f, 0f);
        bottomDock.anchorMax = new Vector2(0.5f, 0f);
        bottomDock.pivot = new Vector2(0.5f, 0f);
        bottomDock.anchoredPosition = new Vector2(0f, 16f);

        // Indicador: Modo actual
        startModeBadgeText = CreateTMP(bottomDock, "ModoActualText", "Modo actual: Travesía Glacial (Normal)", uiFont, 22, colAuroraCyan, TextAlignmentOptions.Center);
        SetTopAnchored(startModeBadgeText.rectTransform, 560f, 28f, 0f, -12f);

        // Indicador: Récord del modo
        startRecordText = CreateTMP(bottomDock, "RecordInicioText", "Récord en este modo: 0 m", uiFont, 18, colTextMuted, TextAlignmentOptions.Center);
        SetTopAnchored(startRecordText.rectTransform, 560f, 24f, 0f, -38f);

        // Brillo que late detrás de JUGAR (se crea antes para quedar por detrás del botón)
        RectTransform playGlowRT = CreatePanel(bottomDock, "BrilloJugar", new Color(0f, 0f, 0f, 0f), null);
        playButtonGlow = playGlowRT.GetComponent<Image>();
        playButtonGlow.sprite = softGlowSprite;
        playButtonGlow.raycastTarget = false;
        playGlowRT.anchorMin = new Vector2(0.5f, 1f);
        playGlowRT.anchorMax = new Vector2(0.5f, 1f);
        playGlowRT.pivot = new Vector2(0.5f, 0.5f);
        playGlowRT.sizeDelta = new Vector2(540f, 84f);
        playGlowRT.anchoredPosition = new Vector2(0f, -93f);

        // Botón protagonista: JUGAR
        Button playBtn = CreateStyledButton(
            bottomDock,
            "BtnJugar",
            "JUGAR",
            new Vector2(420f, 50f),
            new Vector2(0f, -68f),
            colAuroraEmerald,
            Color.white,
            28
        );
        playBtn.onClick.AddListener(() =>
        {
            if (GameManager.instance != null) GameManager.instance.StartGame();
        });

        // Botón secundario: CONFIGURACIÓN
        Button configBtn = CreateStyledButton(
            bottomDock,
            "BtnConfiguracion",
            "CONFIGURACIÓN",
            new Vector2(420f, 42f),
            new Vector2(0f, -126f),
            colButtonNeutral,
            colTextIce,
            21
        );
        configBtn.onClick.AddListener(OpenSettingsModal);

        // Ayuda visual de controles abajo
        TextMeshProUGUI controlsHint = CreateTMP(
            bottomDock,
            "ControlsHint",
            "A / D o Flechas: Moverse    •    Espacio: Saltar",
            uiFont,
            16,
            colTextMuted,
            TextAlignmentOptions.Center
        );
        controlsHint.rectTransform.anchorMin = new Vector2(0.5f, 0f);
        controlsHint.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        controlsHint.rectTransform.pivot = new Vector2(0.5f, 0f);
        controlsHint.rectTransform.sizeDelta = new Vector2(560f, 22f);
        controlsHint.rectTransform.anchoredPosition = new Vector2(0f, 8f);
    }

    // Crea una capa del título. Todas las capas deben ser idénticas para quedar perfectamente encima.
    TextMeshProUGUI CreateTitleLayer(string name)
    {
        TextMeshProUGUI tmp = CreateTMP(titleRect, name, "DESCENSO POLAR", titleFont, Mathf.RoundToInt(titleFontSize), Color.white, TextAlignmentOptions.Center);
        StretchFull(tmp.rectTransform, 0f, 0f);
        tmp.characterSpacing = titleLetterSpacing;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.raycastTarget = false;
        return tmp;
    }

    void BuildTagline()
    {
        GameObject holder = new GameObject("Subtitulo");
        holder.transform.SetParent(startScreenRoot.transform, false);
        taglineRect = holder.AddComponent<RectTransform>();
        taglineRect.anchorMin = new Vector2(0.5f, 1f);
        taglineRect.anchorMax = new Vector2(0.5f, 1f);
        taglineRect.pivot = new Vector2(0.5f, 1f);
        taglineRect.sizeDelta = new Vector2(900f, 30f);
        taglineRect.anchoredPosition = new Vector2(0f, taglineBaseY);
        taglineGroup = holder.AddComponent<CanvasGroup>();
        taglineGroup.blocksRaycasts = false;
        taglineGroup.alpha = 0f;

        TextMeshProUGUI tagline = CreateTMP(taglineRect, "SubtituloTexto", taglineText.ToUpper(), uiFont, 20, colTextIce, TextAlignmentOptions.Center);
        StretchFull(tagline.rectTransform, 0f, 0f);
        tagline.characterSpacing = 6f;
        tagline.textWrappingMode = TextWrappingModes.NoWrap;
        tagline.raycastTarget = false;
        // Sombra suave para leerse bien sobre la nieve
        if (tagline.fontMaterial != null)
        {
            Material m = new Material(tagline.fontMaterial);
            m.EnableKeyword("UNDERLAY_ON");
            m.SetColor("_UnderlayColor", new Color(0.01f, 0.05f, 0.14f, 0.9f));
            m.SetFloat("_UnderlayOffsetY", -0.5f);
            m.SetFloat("_UnderlaySoftness", 0.3f);
            tagline.fontMaterial = m;
        }

        // Medimos el texto para colocar las líneas justo a sus lados
        float halfText = 200f;
        Vector2 pref = tagline.GetPreferredValues(tagline.text);
        if (pref.x > 1f) halfText = pref.x * 0.5f;

        for (int side = -1; side <= 1; side += 2)
        {
            RectTransform line = CreatePanel(taglineRect, side < 0 ? "LineaIzq" : "LineaDer", new Color(colAuroraCyan.r, colAuroraCyan.g, colAuroraCyan.b, 0.75f), pillSprite);
            line.GetComponent<Image>().raycastTarget = false;
            line.anchorMin = new Vector2(0.5f, 0.5f);
            line.anchorMax = new Vector2(0.5f, 0.5f);
            line.pivot = new Vector2(side < 0 ? 1f : 0f, 0.5f);
            line.sizeDelta = new Vector2(80f, 3f);
            line.anchoredPosition = new Vector2(side * (halfText + 18f), 0f);
        }
    }

    // =========================================================================
    // 3. POP-UP DE CONFIGURACIÓN (MODOS + AJUSTES AVANZADOS + VOLUMEN)
    // =========================================================================
    void BuildSettingsModal()
    {
        settingsModalRoot = CreateFullRect("Arctic_SettingsModal", transform);

        RectTransform backdrop = CreatePanel(settingsModalRoot.transform, "Backdrop", new Color(0.01f, 0.04f, 0.10f, 0.80f), null);
        StretchFull(backdrop, 0f, 0f);

        // Tarjeta central ajustada a 1120x660 para llenar la pantalla sin salirse
        RectTransform card = CreateCard(settingsModalRoot.transform, "SettingsCard", new Vector2(1120f, 660f), colCardBg, colAuroraCyan);
        card.anchorMin = new Vector2(0.5f, 0.5f);
        card.anchorMax = new Vector2(0.5f, 0.5f);
        card.pivot = new Vector2(0.5f, 0.5f);
        card.anchoredPosition = Vector2.zero;

        // Cabecera
        TextMeshProUGUI header = CreateTMP(card, "HeaderConfig", "CONFIGURACIÓN DE PARTIDA", uiFont, 30, Color.white, TextAlignmentOptions.Center);
        SetTopAnchored(header.rectTransform, 640f, 38f, 0f, -14f);

        // Fila Volumen General
        RectTransform volRow = CreatePanel(card, "VolRow", colSubCardBg, roundedPanelSprite);
        SetTopAnchored(volRow, 1040f, 44f, 0f, -58f);

        TextMeshProUGUI volLabel = CreateTMP(volRow, "VolLabel", "Volumen General", uiFont, 21, colTextIce, TextAlignmentOptions.Left);
        SetLeftAnchored(volLabel.rectTransform, 220f, 36f, 20f, 0f);

        volumeSlider = CreateStyledSlider(volRow, "VolSlider", 580f, 0f, 1f, false, (val) =>
        {
            if (isRefreshingUI) return;
            GameSettings.SetVolume(val);
            volumeValueText.text = Mathf.RoundToInt(val * 100f) + " %";
        });
        SetLeftAnchored(volumeSlider.GetComponent<RectTransform>(), 580f, 28f, 250f, 0f);

        volumeValueText = CreateTMP(volRow, "VolVal", "100 %", uiFont, 21, colAuroraCyan, TextAlignmentOptions.Right);
        SetRightAnchored(volumeValueText.rectTransform, 130f, 36f, -20f, 0f);

        // Selector de 4 Modos
        string[] modeNames = new string[]
        {
            "Paseo Ártico\n<size=15>(Fácil)</size>",
            "Travesía Glacial\n<size=15>(Normal)</size>",
            "Avalancha Extrema\n<size=15>(Difícil)</size>",
            "Personalizado\n<size=15>(Avanzado)</size>"
        };

        float btnW = 246f;
        float gap = 18f;
        float startX = -((btnW * 4f + gap * 3f) * 0.5f) + (btnW * 0.5f);

        for (int i = 0; i < 4; i++)
        {
            int index = i;
            Button mBtn = CreateStyledButton(
                card,
                "ModeBtn_" + i,
                modeNames[i],
                new Vector2(btnW, 54f),
                new Vector2(startX + i * (btnW + gap), -110f),
                colButtonNeutral,
                Color.white,
                19
            );
            modeButtonImages[i] = mBtn.GetComponent<Image>();
            modeButtonLabels[i] = mBtn.GetComponentInChildren<TextMeshProUGUI>();

            mBtn.onClick.AddListener(() =>
            {
                GameSettings.SetMode((DifficultyMode)index);
                RefreshSettingsUI();
            });
        }

        // Descripción del modo seleccionado
        RectTransform descBox = CreatePanel(card, "ModeDescBox", colSubCardBg, roundedPanelSprite);
        SetTopAnchored(descBox, 1040f, 44f, 0f, -172f);

        modeDescriptionText = CreateTMP(descBox, "DescText", "", uiFont, 18, colTextIce, TextAlignmentOptions.Center);
        StretchFull(modeDescriptionText.rectTransform, 16f, 2f);

        // Título sección personalizada
        TextMeshProUGUI customHeader = CreateTMP(card, "CustomHeader", "AJUSTES AVANZADOS (MODO PERSONALIZADO)", uiFont, 19, colAuroraCyan, TextAlignmentOptions.Center);
        SetTopAnchored(customHeader.rectTransform, 900f, 28f, 0f, -222f);

        // Contenedor de opciones personalizadas
        RectTransform customContainer = CreateFullRect("CustomContainer", card).GetComponent<RectTransform>();
        customContainer.anchorMin = new Vector2(0.5f, 1f);
        customContainer.anchorMax = new Vector2(0.5f, 1f);
        customContainer.pivot = new Vector2(0.5f, 1f);
        customContainer.sizeDelta = new Vector2(1040f, 330f);
        customContainer.anchoredPosition = new Vector2(0f, -254f);
        customSectionGroup = customContainer.gameObject.AddComponent<CanvasGroup>();

        // --- COLUMNA IZQUIERDA: VELOCIDAD Y DENSIDAD ---
        RectTransform leftCol = CreatePanel(customContainer, "LeftCol", colSubCardBg, roundedPanelSprite);
        leftCol.anchorMin = new Vector2(0f, 0f);
        leftCol.anchorMax = new Vector2(0f, 1f);
        leftCol.pivot = new Vector2(0f, 0.5f);
        leftCol.sizeDelta = new Vector2(508f, 0f);
        leftCol.anchoredPosition = Vector2.zero;

        // 1. Velocidad Inicial
        initSpeedSlider = CreateLabeledSlider(leftCol, "Velocidad inicial", 8f, 22f, false, -10f, out initSpeedValueText, (val) =>
        {
            if (isRefreshingUI) return;
            GameSettings.SetCustomSpeeds(val, GameSettings.CustomAcceleration, GameSettings.CustomMaxSpeed, GameSettings.CustomInfiniteMaxSpeed);
            RefreshSettingsUI();
        });

        // 2. Aceleración
        accelSlider = CreateLabeledSlider(leftCol, "Aceleración por segundo", 0f, 0.60f, false, -70f, out accelValueText, (val) =>
        {
            if (isRefreshingUI) return;
            GameSettings.SetCustomSpeeds(GameSettings.CustomInitialSpeed, val, GameSettings.CustomMaxSpeed, GameSettings.CustomInfiniteMaxSpeed);
            RefreshSettingsUI();
        });

        // 3. Velocidad Máxima
        maxSpeedSlider = CreateLabeledSlider(leftCol, "Velocidad máxima", 16f, 45f, false, -130f, out maxSpeedValueText, (val) =>
        {
            if (isRefreshingUI) return;
            GameSettings.SetCustomSpeeds(GameSettings.CustomInitialSpeed, GameSettings.CustomAcceleration, val, GameSettings.CustomInfiniteMaxSpeed);
            RefreshSettingsUI();
        });

        // 4. Casilla: Velocidad máxima sin límite
        infiniteSpeedToggle = CreateStyledToggle(leftCol, "Velocidad máxima sin límite", new Vector2(468f, 34f), new Vector2(20f, -192f), (isOn) =>
        {
            if (isRefreshingUI) return;
            GameSettings.SetCustomSpeeds(GameSettings.CustomInitialSpeed, GameSettings.CustomAcceleration, GameSettings.CustomMaxSpeed, isOn);
            RefreshSettingsUI();
        });

        // 5. Selector de Densidad de Obstáculos
        TextMeshProUGUI densLabel = CreateTMP(leftCol, "DensLabel", "Densidad de obstáculos", uiFont, 18, colTextIce, TextAlignmentOptions.Left);
        SetLeftTopAnchored(densLabel.rectTransform, 450f, 26f, 20f, -234f);

        string[] densNames = new string[] { "Baja", "Normal", "Alta" };
        for (int d = 0; d < 3; d++)
        {
            int dIdx = d;
            Button dBtn = CreateStyledButton(
                leftCol,
                "DensBtn_" + d,
                densNames[d],
                new Vector2(146f, 38f),
                new Vector2(-160f + d * 160f, -264f),
                colButtonNeutral,
                Color.white,
                18
            );
            densityButtonImages[d] = dBtn.GetComponent<Image>();
            dBtn.onClick.AddListener(() =>
            {
                if (isRefreshingUI) return;
                GameSettings.SetCustomDensity(dIdx);
                RefreshSettingsUI();
            });
        }

        // --- COLUMNA DERECHA: OBSTÁCULOS, BOLA DE NIEVE Y PECES ---
        RectTransform rightCol = CreatePanel(customContainer, "RightCol", colSubCardBg, roundedPanelSprite);
        rightCol.anchorMin = new Vector2(1f, 0f);
        rightCol.anchorMax = new Vector2(1f, 1f);
        rightCol.pivot = new Vector2(1f, 0.5f);
        rightCol.sizeDelta = new Vector2(508f, 0f);
        rightCol.anchoredPosition = Vector2.zero;

        TextMeshProUGUI obsTitle = CreateTMP(rightCol, "ObsTitle", "Obstáculos activos en pista (mínimo 1)", uiFont, 18, colTextIce, TextAlignmentOptions.Left);
        SetLeftTopAnchored(obsTitle.rectTransform, 468f, 26f, 20f, -10f);

        string[] obsNames = new string[] { "Pinos", "Rocas", "Muñecos", "Troncos", "Agujeros" };
        Vector2[] obsPositions = new Vector2[]
        {
            new Vector2(20f, -42f),
            new Vector2(176f, -42f),
            new Vector2(332f, -42f),
            new Vector2(20f, -82f),
            new Vector2(176f, -82f)
        };

        for (int o = 0; o < 5; o++)
        {
            int obsIndex = o;
            obstacleToggles[o] = CreateStyledToggle(rightCol, obsNames[o], new Vector2(148f, 34f), obsPositions[o], (isOn) =>
            {
                if (isRefreshingUI) return;
                bool accepted = GameSettings.SetObstacleToggle(obsIndex, isOn);
                if (!accepted)
                {
                    RefreshSettingsUI();
                }
            });
        }

        // Toggle Bola de Nieve
        snowballToggle = CreateStyledToggle(rightCol, "Bola de nieve persecutora", new Vector2(468f, 34f), new Vector2(20f, -132f), (isOn) =>
        {
            if (isRefreshingUI) return;
            GameSettings.SetCustomSnowball(isOn, GameSettings.CustomSnowballFrequency);
            RefreshSettingsUI();
        });

        // Slider Frecuencia Bola de Nieve
        snowballFreqSlider = CreateLabeledSlider(rightCol, "Frecuencia de la bola", 5f, 30f, true, -174f, out snowballFreqValueText, (val) =>
        {
            if (isRefreshingUI) return;
            GameSettings.SetCustomSnowball(GameSettings.CustomSnowballEnabled, val);
            RefreshSettingsUI();
        });

        // Toggle Peces en pista
        fishToggle = CreateStyledToggle(rightCol, "Peces coleccionables en pista", new Vector2(468f, 34f), new Vector2(20f, -244f), (isOn) =>
        {
            if (isRefreshingUI) return;
            GameSettings.SetCustomFish(isOn);
            RefreshSettingsUI();
        });

        // Botón inferior de cerrar y aplicar
        Button applyBtn = CreateStyledButton(
            card,
            "BtnAplicarConfig",
            "LISTO Y VOLVER",
            new Vector2(360f, 52f),
            new Vector2(0f, -596f),
            colAuroraEmerald,
            Color.white,
            24
        );
        applyBtn.onClick.AddListener(CloseSettingsModal);

        settingsModalRoot.SetActive(false);
    }

    // =========================================================================
    // 4. PANTALLA DE GAME OVER
    // =========================================================================
    void BuildGameOverScreen()
    {
        gameOverRoot = CreateFullRect("Arctic_GameOverScreen", transform);

        RectTransform veil = CreatePanel(gameOverRoot.transform, "GameOverVeil", new Color(0.01f, 0.04f, 0.10f, 0.68f), null);
        StretchFull(veil, 0f, 0f);

        gameOverCardRect = CreateCard(gameOverRoot.transform, "GameOverCard", new Vector2(720f, 410f), colCardBg, colIceBorder);
        gameOverCardRect.anchorMin = new Vector2(0.5f, 0.5f);
        gameOverCardRect.anchorMax = new Vector2(0.5f, 0.5f);
        gameOverCardRect.pivot = new Vector2(0.5f, 0.5f);
        gameOverCardRect.anchoredPosition = Vector2.zero;

        // Contenedor del título de hielo en dos capas
        GameObject goTitleHolder = new GameObject("GameOverTitleHolder");
        goTitleHolder.transform.SetParent(gameOverCardRect, false);
        RectTransform goTitleRect = goTitleHolder.AddComponent<RectTransform>();
        SetTopAnchored(goTitleRect, 680f, 96f, 0f, -18f);

        // Capa trasera: hielo blanco-cian brillante que resalta los carámbanos sobre el fondo oscuro
        TextMeshProUGUI goTitleBack = CreateTMP(
            goTitleRect,
            "TituloGameOverBack",
            "FIN DE PARTIDA",
            gameOverFont,
            74,
            Color.white,
            TextAlignmentOptions.Center
        );
        StretchFull(goTitleBack.rectTransform, 0f, 0f);
        ApplyIceCapsBackingMaterial(goTitleBack);

        // Capa delantera: degradado glacial con brillo cian
        TextMeshProUGUI goTitle = CreateTMP(
            goTitleRect,
            "TituloGameOver",
            "FIN DE PARTIDA",
            gameOverFont,
            74,
            Color.white,
            TextAlignmentOptions.Center
        );
        StretchFull(goTitle.rectTransform, 0f, 0f);
        goTitle.enableVertexGradient = true;
        goTitle.colorGradient = new VertexGradient(
            Color.white,
            Color.white,
            new Color(0.42f, 0.90f, 1f, 1f),
            new Color(0.42f, 0.90f, 1f, 1f)
        );
        ApplyCleanIceStyle(goTitle, new Color(0.06f, 0.28f, 0.52f, 1f), 0.04f);

        // Insignia de Nuevo Récord (solo aparece cuando bates tu récord)
        RectTransform recordPill = CreateCard(gameOverCardRect, "NuevoRecordPill", new Vector2(340f, 38f), new Color(0.28f, 0.22f, 0.04f, 0.95f), colGold);
        SetTopAnchored(recordPill, 340f, 38f, 0f, -118f);
        newRecordBadge = recordPill.gameObject;

        TextMeshProUGUI recordPillText = CreateTMP(recordPill, "NewRecTxt", "NUEVO RÉCORD PERSONAL", uiFont, 19, colGold, TextAlignmentOptions.Center);
        StretchFull(recordPillText.rectTransform, 8f, 0f);

        // Caja de resumen de estadísticas
        gameOverStatsBoxRect = CreatePanel(gameOverCardRect, "StatsBox", colSubCardBg, roundedPanelSprite);
        SetTopAnchored(gameOverStatsBoxRect, 620f, 152f, 0f, -122f);

        gameOverStatsText = CreateTMP(gameOverStatsBoxRect, "StatsSummary", "", uiFont, 26, Color.white, TextAlignmentOptions.Center);
        StretchFull(gameOverStatsText.rectTransform, 20f, 10f);

        // Botón Reintentar
        Button retryBtn = CreateStyledButton(
            gameOverCardRect,
            "BtnReintentar",
            "REINTENTAR",
            new Vector2(290f, 60f),
            new Vector2(-160f, -296f),
            colAuroraEmerald,
            Color.white,
            26
        );
        gameOverRetryBtnRect = retryBtn.GetComponent<RectTransform>();
        retryBtn.onClick.AddListener(() =>
        {
            if (GameManager.instance != null) GameManager.instance.RestartGame();
        });

        // Botón Menú Principal
        Button menuBtn = CreateStyledButton(
            gameOverCardRect,
            "BtnMenuPrincipal",
            "MENÚ PRINCIPAL",
            new Vector2(290f, 60f),
            new Vector2(160f, -296f),
            colButtonNeutral,
            colTextIce,
            24
        );
        gameOverMenuBtnRect = menuBtn.GetComponent<RectTransform>();
        menuBtn.onClick.AddListener(() =>
        {
            if (GameManager.instance != null) GameManager.instance.ReturnToMainMenu();
        });

        gameOverRoot.SetActive(false);
    }

    // =========================================================================
    // 5. PANTALLA DE PAUSA (TECLA ESC)
    // =========================================================================
    void BuildPauseScreen()
    {
        pauseRoot = CreateFullRect("Arctic_PauseScreen", transform);

        RectTransform veil = CreatePanel(pauseRoot.transform, "PauseVeil", new Color(0.01f, 0.04f, 0.10f, 0.72f), null);
        StretchFull(veil, 0f, 0f);

        pauseCardRect = CreateCard(pauseRoot.transform, "PauseCard", new Vector2(560f, 414f), colCardBg, colAuroraCyan);
        pauseCardRect.anchorMin = new Vector2(0.5f, 0.5f);
        pauseCardRect.anchorMax = new Vector2(0.5f, 0.5f);
        pauseCardRect.pivot = new Vector2(0.5f, 0.5f);
        pauseCardRect.anchoredPosition = Vector2.zero;

        // Cabecera
        TextMeshProUGUI pauseTitle = CreateTMP(pauseCardRect, "PauseTitle", "JUEGO EN PAUSA", uiFont, 34, Color.white, TextAlignmentOptions.Center);
        SetTopAnchored(pauseTitle.rectTransform, 500f, 42f, 0f, -20f);

        TextMeshProUGUI pauseHint = CreateTMP(pauseCardRect, "PauseHint", "Pulsa Esc para continuar", uiFont, 17, colTextMuted, TextAlignmentOptions.Center);
        SetTopAnchored(pauseHint.rectTransform, 500f, 24f, 0f, -64f);

        // Controlador de Volumen General
        RectTransform volBox = CreatePanel(pauseCardRect, "PauseVolBox", colSubCardBg, roundedPanelSprite);
        SetTopAnchored(volBox, 480f, 70f, 0f, -100f);

        TextMeshProUGUI volLabel = CreateTMP(volBox, "PauseVolLabel", "Volumen General", uiFont, 19, colTextIce, TextAlignmentOptions.Left);
        SetLeftTopAnchored(volLabel.rectTransform, 260f, 24f, 18f, -8f);

        pauseVolumeValueText = CreateTMP(volBox, "PauseVolVal", "100 %", uiFont, 19, colAuroraCyan, TextAlignmentOptions.Right);
        SetRightTopAnchored(pauseVolumeValueText.rectTransform, 120f, 24f, -18f, -8f);

        pauseVolumeSlider = CreateStyledSlider(volBox, "PauseVolSlider", 444f, 0f, 1f, false, (val) =>
        {
            if (isRefreshingUI) return;
            GameSettings.SetVolume(val);
            if (pauseVolumeValueText != null)
            {
                pauseVolumeValueText.text = Mathf.RoundToInt(val * 100f) + " %";
            }
        });
        SetLeftTopAnchored(pauseVolumeSlider.GetComponent<RectTransform>(), 444f, 24f, 18f, -36f);

        // Botón protagonista: REANUDAR (destacado en verde esmeralda)
        Button resumeBtn = CreateStyledButton(
            pauseCardRect,
            "BtnReanudar",
            "REANUDAR",
            new Vector2(480f, 56f),
            new Vector2(0f, -188f),
            colAuroraEmerald,
            Color.white,
            25
        );
        resumeBtn.onClick.AddListener(() =>
        {
            if (GameManager.instance != null) GameManager.instance.ResumeGame();
        });

        // Botón secundario: REINICIAR
        Button restartBtn = CreateStyledButton(
            pauseCardRect,
            "BtnReiniciarPausa",
            "REINICIAR",
            new Vector2(480f, 50f),
            new Vector2(0f, -258f),
            colButtonNeutral,
            colTextIce,
            22
        );
        restartBtn.onClick.AddListener(() =>
        {
            if (GameManager.instance != null) GameManager.instance.RestartGame();
        });

        // Botón secundario: MENÚ PRINCIPAL
        Button menuBtn = CreateStyledButton(
            pauseCardRect,
            "BtnMenuPausa",
            "MENÚ PRINCIPAL",
            new Vector2(480f, 50f),
            new Vector2(0f, -322f),
            colButtonNeutral,
            colTextIce,
            22
        );
        menuBtn.onClick.AddListener(() =>
        {
            if (GameManager.instance != null) GameManager.instance.ReturnToMainMenu();
        });

        pauseRoot.SetActive(false);
    }

    // =========================================================================
    // CONTROL DE ESTADOS DE PANTALLA
    // =========================================================================
    public void ShowStartScreen()
    {
        RefreshStartBadges();
        titleIntroTimer = 0f; // repetir la animación de entrada del título
        if (startScreenRoot != null) startScreenRoot.SetActive(true);
        if (settingsModalRoot != null) settingsModalRoot.SetActive(false);
        if (hudRoot != null) hudRoot.SetActive(false);
        if (gameOverRoot != null) gameOverRoot.SetActive(false);
        if (pauseRoot != null) pauseRoot.SetActive(false);
    }

    public void HideAllScreens()
    {
        if (startScreenRoot != null) startScreenRoot.SetActive(false);
        if (settingsModalRoot != null) settingsModalRoot.SetActive(false);
        if (hudRoot != null) hudRoot.SetActive(false);
        if (gameOverRoot != null) gameOverRoot.SetActive(false);
        if (pauseRoot != null) pauseRoot.SetActive(false);
    }

    public void ShowGameplayHUD()
    {
        if (startScreenRoot != null) startScreenRoot.SetActive(false);
        if (settingsModalRoot != null) settingsModalRoot.SetActive(false);
        if (hudRoot != null) hudRoot.SetActive(true);
        if (gameOverRoot != null) gameOverRoot.SetActive(false);
        if (pauseRoot != null) pauseRoot.SetActive(false);
    }

    public void ShowPauseScreen()
    {
        if (hudRoot != null) hudRoot.SetActive(false);
        if (pauseRoot != null) pauseRoot.SetActive(true);

        isRefreshingUI = true;
        if (pauseVolumeSlider != null) pauseVolumeSlider.value = GameSettings.MasterVolume;
        if (pauseVolumeValueText != null) pauseVolumeValueText.text = Mathf.RoundToInt(GameSettings.MasterVolume * 100f) + " %";
        isRefreshingUI = false;

        PlayCardPopAnimation(pauseCardRect);
    }

    public void ShowGameOverScreen(int finalDistance, int fishCount, int bestDistance, bool isNewRecord, DifficultyMode mode)
    {
        if (hudRoot != null) hudRoot.SetActive(false);
        if (gameOverRoot != null) gameOverRoot.SetActive(true);
        if (pauseRoot != null) pauseRoot.SetActive(false);

        if (newRecordBadge != null)
        {
            newRecordBadge.SetActive(isNewRecord);
        }

        // Compactamos la tarjeta cuando no hay nuevo récord para evitar huecos vacíos
        if (isNewRecord)
        {
            if (gameOverCardRect != null) gameOverCardRect.sizeDelta = new Vector2(720f, 456f);
            if (gameOverStatsBoxRect != null) SetTopAnchored(gameOverStatsBoxRect, 620f, 152f, 0f, -168f);
            if (gameOverRetryBtnRect != null) gameOverRetryBtnRect.anchoredPosition = new Vector2(-160f, -342f);
            if (gameOverMenuBtnRect != null) gameOverMenuBtnRect.anchoredPosition = new Vector2(160f, -342f);
        }
        else
        {
            if (gameOverCardRect != null) gameOverCardRect.sizeDelta = new Vector2(720f, 404f);
            if (gameOverStatsBoxRect != null) SetTopAnchored(gameOverStatsBoxRect, 620f, 152f, 0f, -118f);
            if (gameOverRetryBtnRect != null) gameOverRetryBtnRect.anchoredPosition = new Vector2(-160f, -292f);
            if (gameOverMenuBtnRect != null) gameOverMenuBtnRect.anchoredPosition = new Vector2(160f, -292f);
        }

        string recordLine = (mode == DifficultyMode.Personalizado)
            ? "Modo: <color=#38E0D1>Personalizado</color>"
            : "Récord (" + GameSettings.GetModeShortName(mode) + "): <color=#FFD647>" + bestDistance + " m</color>";

        if (gameOverStatsText != null)
        {
            gameOverStatsText.text =
                "Distancia recorrida: <b>" + finalDistance + " m</b>\n" +
                "Peces recogidos: <color=#38E0D1><b>" + fishCount + "</b></color>\n" +
                recordLine;
        }

        PlayCardPopAnimation(gameOverCardRect);
    }

    public void UpdateHUD(int meters, int fish)
    {
        if (hudDistanceText != null) hudDistanceText.text = meters + " m";
        if (hudFishText != null) hudFishText.text = "Peces: " + fish;
    }

    void OpenSettingsModal()
    {
        RefreshSettingsUI();
        if (settingsModalRoot != null)
        {
            settingsModalRoot.SetActive(true);
            RectTransform card = settingsModalRoot.transform.Find("SettingsCard") as RectTransform;
            PlayCardPopAnimation(card);
        }
    }

    void CloseSettingsModal()
    {
        if (settingsModalRoot != null) settingsModalRoot.SetActive(false);
        RefreshStartBadges();

        if (GameManager.instance != null)
        {
            GameManager.instance.ApplySettingsToScene();
        }
    }

    void RefreshStartBadges()
    {
        DifficultyMode mode = GameSettings.CurrentMode;
        if (startModeBadgeText != null)
        {
            startModeBadgeText.text = "Modo actual: " + GameSettings.GetModeDisplayName(mode);
        }

        if (startRecordText != null)
        {
            if (mode == DifficultyMode.Personalizado)
            {
                startRecordText.text = "Partida libre con reglas personalizadas";
            }
            else
            {
                int best = GameSettings.GetBestDistance(mode);
                startRecordText.text = "Récord en este modo: <color=#FFD647>" + best + " m</color>";
            }
        }
    }

    void RefreshSettingsUI()
    {
        isRefreshingUI = true;

        DifficultyMode mode = GameSettings.CurrentMode;
        bool isCustom = (mode == DifficultyMode.Personalizado);

        if (volumeSlider != null) volumeSlider.value = GameSettings.MasterVolume;
        if (volumeValueText != null) volumeValueText.text = Mathf.RoundToInt(GameSettings.MasterVolume * 100f) + " %";

        for (int i = 0; i < 4; i++)
        {
            if (modeButtonImages[i] != null)
            {
                modeButtonImages[i].color = ((int)mode == i) ? colAuroraEmerald : colButtonNeutral;
            }
        }

        if (modeDescriptionText != null)
        {
            modeDescriptionText.text = GameSettings.GetModeDescription(mode);
        }

        if (customSectionGroup != null)
        {
            customSectionGroup.interactable = isCustom;
            customSectionGroup.alpha = isCustom ? 1f : 0.45f;
        }

        float shownInit = GameSettings.GetActiveInitialSpeed();
        float shownAccel = GameSettings.GetActiveAcceleration();
        float shownMax = isCustom ? GameSettings.CustomMaxSpeed : GameSettings.GetActiveMaxSpeed();
        bool shownInf = isCustom && GameSettings.CustomInfiniteMaxSpeed;

        if (initSpeedSlider != null) initSpeedSlider.value = shownInit;
        if (initSpeedValueText != null) initSpeedValueText.text = Mathf.RoundToInt(shownInit) + " m/s";

        if (accelSlider != null) accelSlider.value = shownAccel;
        if (accelValueText != null) accelValueText.text = shownAccel.ToString("0.00");

        if (maxSpeedSlider != null)
        {
            maxSpeedSlider.value = Mathf.Clamp(shownMax, 16f, 45f);
            maxSpeedSlider.interactable = isCustom && !shownInf;
        }
        if (maxSpeedValueText != null)
        {
            maxSpeedValueText.text = shownInf ? "Sin límite" : (Mathf.RoundToInt(shownMax) + " m/s");
        }

        if (infiniteSpeedToggle != null) infiniteSpeedToggle.isOn = shownInf;

        int activeDens = isCustom ? GameSettings.CustomDensityIndex : (mode == DifficultyMode.Facil ? 0 : (mode == DifficultyMode.Dificil ? 2 : 1));
        for (int d = 0; d < 3; d++)
        {
            if (densityButtonImages[d] != null)
            {
                densityButtonImages[d].color = (activeDens == d) ? colAuroraCyan : colButtonNeutral;
            }
        }

        if (obstacleToggles[0] != null) obstacleToggles[0].isOn = !isCustom || GameSettings.CustomEnablePines;
        if (obstacleToggles[1] != null) obstacleToggles[1].isOn = !isCustom || GameSettings.CustomEnableRocks;
        if (obstacleToggles[2] != null) obstacleToggles[2].isOn = !isCustom || GameSettings.CustomEnableSnowmen;
        if (obstacleToggles[3] != null) obstacleToggles[3].isOn = !isCustom || GameSettings.CustomEnableLogs;
        if (obstacleToggles[4] != null) obstacleToggles[4].isOn = !isCustom || GameSettings.CustomEnableIceHoles;

        bool ballActive = GameSettings.GetActiveSnowballEnabled();
        float ballInterval = GameSettings.GetActiveSnowballInterval();

        if (snowballToggle != null) snowballToggle.isOn = ballActive;
        if (snowballFreqSlider != null)
        {
            snowballFreqSlider.value = Mathf.Clamp(ballInterval, 5f, 30f);
            snowballFreqSlider.interactable = isCustom && ballActive;
        }
        if (snowballFreqValueText != null)
        {
            snowballFreqValueText.text = ballActive ? ("Cada " + Mathf.RoundToInt(ballInterval) + " s") : "Desactivada";
        }

        if (fishToggle != null) fishToggle.isOn = GameSettings.GetActiveFishEnabled();

        isRefreshingUI = false;
    }

    void PlayCardPopAnimation(RectTransform card)
    {
        if (card == null) return;
        activeAnimatedCard = card;
        cardAnimTimer = 0f;
        card.localScale = Vector3.one * 0.88f;
    }

    // =========================================================================
    // MÉTODOS AUXILIARES DE CONSTRUCCIÓN DE UI
    // =========================================================================
    GameObject CreateFullRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return go;
    }

    RectTransform CreatePanel(Transform parent, string name, Color color, Sprite sprite)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        Image img = go.AddComponent<Image>();
        img.color = color;
        if (sprite != null)
        {
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
        }
        return rt;
    }

    RectTransform CreateCard(Transform parent, string name, Vector2 size, Color fillColor, Color borderColor)
    {
        RectTransform card = CreatePanel(parent, name, fillColor, roundedPanelSprite);
        card.sizeDelta = size;

        RectTransform border = CreatePanel(card, "GlowBorder", borderColor, roundedOutlineSprite);
        StretchFull(border, 0f, 0f);
        border.GetComponent<Image>().raycastTarget = false;

        return card;
    }

    TextMeshProUGUI CreateTMP(Transform parent, string name, string text, TMP_FontAsset font, int fontSize, Color color, TextAlignmentOptions align)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        if (font != null) tmp.font = font;
        tmp.fontSize = fontSize;
        tmp.color = color;
        tmp.alignment = align;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        return tmp;
    }

    void ApplySnowFillMaterial(TextMeshProUGUI tmp)
    {
        if (tmp == null || tmp.fontMaterial == null) return;
        Material mat = new Material(tmp.fontMaterial);
        Color snowWhite = new Color(0.97f, 0.99f, 1f, 1f);
        mat.SetColor("_FaceColor", snowWhite);
        mat.SetFloat("_FaceDilate", 0.26f);

        mat.EnableKeyword("OUTLINE_ON");
        mat.SetColor("_OutlineColor", snowWhite);
        mat.SetFloat("_OutlineWidth", 0.16f);

        mat.EnableKeyword("UNDERLAY_ON");
        mat.SetColor("_UnderlayColor", new Color(0.02f, 0.08f, 0.20f, 0.92f));
        mat.SetFloat("_UnderlayOffsetX", 0.35f);
        mat.SetFloat("_UnderlayOffsetY", -0.45f);
        mat.SetFloat("_UnderlayDilate", 0.25f);
        mat.SetFloat("_UnderlaySoftness", 0.22f);
        tmp.fontMaterial = mat;
    }

    void ApplyIceCapsBackingMaterial(TextMeshProUGUI tmp)
    {
        if (tmp == null || tmp.fontMaterial == null) return;
        Material mat = new Material(tmp.fontMaterial);
        Color iceGlow = new Color(0.78f, 0.96f, 1f, 1f);
        mat.SetColor("_FaceColor", iceGlow);
        mat.SetFloat("_FaceDilate", 0.16f);

        mat.EnableKeyword("OUTLINE_ON");
        mat.SetColor("_OutlineColor", new Color(0.20f, 0.78f, 0.96f, 0.95f));
        mat.SetFloat("_OutlineWidth", 0.14f);

        mat.EnableKeyword("UNDERLAY_ON");
        mat.SetColor("_UnderlayColor", new Color(0.01f, 0.05f, 0.14f, 0.92f));
        mat.SetFloat("_UnderlayOffsetX", 0.30f);
        mat.SetFloat("_UnderlayOffsetY", -0.40f);
        mat.SetFloat("_UnderlayDilate", 0.20f);
        mat.SetFloat("_UnderlaySoftness", 0.20f);
        tmp.fontMaterial = mat;
    }

    // Capa de halo: la letra es invisible y solo se ve una sombra difuminada de color aurora
    void ApplyAuroraGlowMaterial(TextMeshProUGUI tmp)
    {
        if (tmp == null || tmp.fontMaterial == null) return;
        Material mat = new Material(tmp.fontMaterial);
        mat.SetColor("_FaceColor", new Color(1f, 1f, 1f, 0f));

        mat.EnableKeyword("UNDERLAY_ON");
        mat.SetColor("_UnderlayColor", titleGlowColor);
        mat.SetFloat("_UnderlayOffsetX", 0f);
        mat.SetFloat("_UnderlayOffsetY", 0f);
        mat.SetFloat("_UnderlayDilate", titleGlowSize);
        mat.SetFloat("_UnderlaySoftness", 0.75f);
        tmp.fontMaterial = mat;
        tmp.UpdateMeshPadding();
        titleGlowMaterial = mat;
    }

    void ApplyCleanIceStyle(TextMeshProUGUI tmp, Color outlineColor, float thinWidth)
    {
        if (tmp == null || tmp.fontMaterial == null) return;
        Material mat = new Material(tmp.fontMaterial);
        mat.EnableKeyword("OUTLINE_ON");
        mat.SetColor("_OutlineColor", outlineColor);
        mat.SetFloat("_OutlineWidth", thinWidth);

        mat.EnableKeyword("UNDERLAY_ON");
        mat.SetColor("_UnderlayColor", new Color(0.01f, 0.05f, 0.14f, 0.85f));
        mat.SetFloat("_UnderlayOffsetX", 0.35f);
        mat.SetFloat("_UnderlayOffsetY", -0.45f);
        mat.SetFloat("_UnderlayDilate", 0.12f);
        mat.SetFloat("_UnderlaySoftness", 0.25f);
        tmp.fontMaterial = mat;
    }

    Button CreateStyledButton(Transform parent, string name, string label, Vector2 size, Vector2 anchoredPos, Color bgColor, Color textColor, int fontSize)
    {
        RectTransform rt = CreatePanel(parent, name, bgColor, pillSprite);
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.sizeDelta = size;
        rt.anchoredPosition = anchoredPos;

        RectTransform border = CreatePanel(rt, "BtnBorder", new Color(1f, 1f, 1f, 0.32f), roundedOutlineSprite);
        StretchFull(border, 0f, 0f);
        border.GetComponent<Image>().raycastTarget = false;

        Button btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = rt.GetComponent<Image>();
        rt.gameObject.AddComponent<UIButtonJuice>();

        TextMeshProUGUI tmp = CreateTMP(rt, "Label", label, uiFont, fontSize, textColor, TextAlignmentOptions.Center);
        StretchFull(tmp.rectTransform, 10f, 4f);

        return btn;
    }

    Slider CreateLabeledSlider(Transform parent, string labelText, float min, float max, bool wholeNumbers, float topY, out TextMeshProUGUI valueOut, UnityEngine.Events.UnityAction<float> onChanged)
    {
        TextMeshProUGUI lbl = CreateTMP(parent, "Lbl_" + labelText, labelText, uiFont, 18, colTextIce, TextAlignmentOptions.Left);
        SetLeftTopAnchored(lbl.rectTransform, 320f, 24f, 20f, topY);

        valueOut = CreateTMP(parent, "Val_" + labelText, "", uiFont, 18, colAuroraCyan, TextAlignmentOptions.Right);
        SetRightTopAnchored(valueOut.rectTransform, 140f, 24f, -20f, topY);

        Slider slider = CreateStyledSlider(parent, "Sld_" + labelText, 468f, min, max, wholeNumbers, onChanged);
        SetLeftTopAnchored(slider.GetComponent<RectTransform>(), 468f, 24f, 20f, topY - 24f);

        return slider;
    }

    Slider CreateStyledSlider(Transform parent, string name, float width, float min, float max, bool wholeNumbers, UnityEngine.Events.UnityAction<float> onChanged)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.sizeDelta = new Vector2(width, 24f);

        RectTransform bg = CreatePanel(rt, "Background", new Color(0.02f, 0.06f, 0.12f, 0.95f), pillSprite);
        bg.anchorMin = new Vector2(0f, 0.25f);
        bg.anchorMax = new Vector2(1f, 0.75f);
        bg.offsetMin = Vector2.zero;
        bg.offsetMax = Vector2.zero;

        GameObject fillArea = new GameObject("Fill Area");
        fillArea.transform.SetParent(rt, false);
        RectTransform fillAreaRT = fillArea.AddComponent<RectTransform>();
        fillAreaRT.anchorMin = new Vector2(0f, 0.25f);
        fillAreaRT.anchorMax = new Vector2(1f, 0.75f);
        fillAreaRT.offsetMin = new Vector2(6f, 0f);
        fillAreaRT.offsetMax = new Vector2(-6f, 0f);

        RectTransform fill = CreatePanel(fillAreaRT, "Fill", colAuroraCyan, pillSprite);
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = Vector2.one;
        fill.offsetMin = Vector2.zero;
        fill.offsetMax = Vector2.zero;

        GameObject handleArea = new GameObject("Handle Slide Area");
        handleArea.transform.SetParent(rt, false);
        RectTransform handleAreaRT = handleArea.AddComponent<RectTransform>();
        handleAreaRT.anchorMin = Vector2.zero;
        handleAreaRT.anchorMax = Vector2.one;
        handleAreaRT.offsetMin = new Vector2(12f, 0f);
        handleAreaRT.offsetMax = new Vector2(-12f, 0f);

        RectTransform handle = CreatePanel(handleAreaRT, "Handle", Color.white, circleSprite);
        handle.sizeDelta = new Vector2(22f, 22f);

        Slider slider = go.AddComponent<Slider>();
        slider.fillRect = fill;
        slider.handleRect = handle;
        slider.targetGraphic = handle.GetComponent<Image>();
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = min;
        slider.maxValue = max;
        slider.wholeNumbers = wholeNumbers;
        slider.onValueChanged.AddListener(onChanged);

        return slider;
    }

    Toggle CreateStyledToggle(Transform parent, string labelText, Vector2 size, Vector2 leftTopPos, UnityEngine.Events.UnityAction<bool> onChanged)
    {
        GameObject go = new GameObject("Tgl_" + labelText);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.sizeDelta = size;
        rt.anchoredPosition = leftTopPos;

        RectTransform box = CreatePanel(rt, "Box", new Color(0.02f, 0.06f, 0.12f, 0.95f), roundedPanelSprite);
        box.anchorMin = new Vector2(0f, 0.5f);
        box.anchorMax = new Vector2(0f, 0.5f);
        box.pivot = new Vector2(0f, 0.5f);
        box.sizeDelta = new Vector2(26f, 26f);
        box.anchoredPosition = Vector2.zero;

        RectTransform boxBorder = CreatePanel(box, "BoxBorder", colIceBorder, roundedOutlineSprite);
        StretchFull(boxBorder, 0f, 0f);
        boxBorder.GetComponent<Image>().raycastTarget = false;

        RectTransform check = CreatePanel(box, "Checkmark", colAuroraEmerald, roundedPanelSprite);
        StretchFull(check, 4f, 4f);

        TextMeshProUGUI lbl = CreateTMP(rt, "Label", labelText, uiFont, 18, colTextIce, TextAlignmentOptions.Left);
        lbl.rectTransform.anchorMin = new Vector2(0f, 0f);
        lbl.rectTransform.anchorMax = new Vector2(1f, 1f);
        lbl.rectTransform.offsetMin = new Vector2(34f, 0f);
        lbl.rectTransform.offsetMax = Vector2.zero;

        Toggle tgl = go.AddComponent<Toggle>();
        tgl.targetGraphic = box.GetComponent<Image>();
        tgl.graphic = check.GetComponent<Image>();
        tgl.onValueChanged.AddListener(onChanged);

        return tgl;
    }

    void StretchFull(RectTransform rt, float padX, float padY)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(padX, padY);
        rt.offsetMax = new Vector2(-padX, -padY);
    }

    void SetTopAnchored(RectTransform rt, float w, float h, float x, float y)
    {
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.sizeDelta = new Vector2(w, h);
        rt.anchoredPosition = new Vector2(x, y);
    }

    void SetLeftAnchored(RectTransform rt, float w, float h, float x, float y)
    {
        rt.anchorMin = new Vector2(0f, 0.5f);
        rt.anchorMax = new Vector2(0f, 0.5f);
        rt.pivot = new Vector2(0f, 0.5f);
        rt.sizeDelta = new Vector2(w, h);
        rt.anchoredPosition = new Vector2(x, y);
    }

    void SetRightAnchored(RectTransform rt, float w, float h, float x, float y)
    {
        rt.anchorMin = new Vector2(1f, 0.5f);
        rt.anchorMax = new Vector2(1f, 0.5f);
        rt.pivot = new Vector2(1f, 0.5f);
        rt.sizeDelta = new Vector2(w, h);
        rt.anchoredPosition = new Vector2(x, y);
    }

    void SetLeftTopAnchored(RectTransform rt, float w, float h, float x, float y)
    {
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.sizeDelta = new Vector2(w, h);
        rt.anchoredPosition = new Vector2(x, y);
    }

    void SetRightTopAnchored(RectTransform rt, float w, float h, float x, float y)
    {
        rt.anchorMin = new Vector2(1f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 1f);
        rt.sizeDelta = new Vector2(w, h);
        rt.anchoredPosition = new Vector2(x, y);
    }
}

// Hace que las letras del título se muevan como una ola y que un destello de luz las recorra.
// Mueve todas las capas exactamente igual para que sigan perfectamente alineadas.
public class TitleLetterFX : MonoBehaviour
{
    public TMP_Text[] layers;
    public TMP_Text shimmerLayer;          // Capa sobre la que pasa el destello
    public float waveHeight = 4f;
    public float waveSpeed = 2.4f;
    public float waveSpread = 0.55f;       // Desfase entre letras
    public float shimmerEvery = 4f;        // Segundos entre destellos
    public float shimmerWidth = 2.5f;      // Ancho del destello (en letras)
    public Color shimmerColor = new Color(0.92f, 1f, 1f, 1f);

    void LateUpdate()
    {
        if (layers == null) return;
        float time = Time.unscaledTime;
        float cycle = (time % shimmerEvery) / shimmerEvery;

        foreach (TMP_Text layer in layers)
        {
            if (layer == null || !layer.isActiveAndEnabled) continue;

            layer.ForceMeshUpdate(); // vuelve a generar las letras en su posición original
            TMP_TextInfo info = layer.textInfo;
            int count = info.characterCount;
            // El destello cruza el título en el primer 60% del ciclo y luego descansa
            float shimmerPos = Mathf.Lerp(-shimmerWidth, count + shimmerWidth, cycle / 0.6f);
            bool doShimmer = (layer == shimmerLayer);

            for (int i = 0; i < count; i++)
            {
                TMP_CharacterInfo ch = info.characterInfo[i];
                if (!ch.isVisible) continue;

                int mi = ch.materialReferenceIndex;
                int vi = ch.vertexIndex;
                Vector3[] verts = info.meshInfo[mi].vertices;

                float offset = Mathf.Sin(time * waveSpeed - i * waveSpread) * waveHeight;
                for (int j = 0; j < 4; j++) verts[vi + j].y += offset;

                if (doShimmer)
                {
                    float k = Mathf.Clamp01(1f - Mathf.Abs(i - shimmerPos) / shimmerWidth);
                    if (k > 0f)
                    {
                        Color32[] cols = info.meshInfo[mi].colors32;
                        for (int j = 0; j < 4; j++)
                            cols[vi + j] = Color32.Lerp(cols[vi + j], shimmerColor, k * 0.8f);
                    }
                }
            }

            layer.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices | TMP_VertexDataUpdateFlags.Colors32);
        }
    }
}

public class UIButtonJuice : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    private Vector3 targetScale = Vector3.one;

    void Update()
    {
        transform.localScale = Vector3.Lerp(transform.localScale, targetScale, Time.unscaledDeltaTime * 16f);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        targetScale = Vector3.one * 1.045f;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        targetScale = Vector3.one;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        targetScale = Vector3.one * 0.96f;
        if (AudioManager.instance != null) AudioManager.instance.PlayClick();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        targetScale = Vector3.one * 1.045f;
    }
}