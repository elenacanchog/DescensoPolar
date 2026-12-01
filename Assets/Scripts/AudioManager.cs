using System.Collections;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.InputSystem;

public class AudioManager : MonoBehaviour
{
    public static AudioManager instance;

    [Header("Volumen General por Categoría")]
    [Range(0f, 1f)] public float musicVolume = 0.50f;
    [Range(0f, 1f)] public float sfxVolume = 0.85f;

    [Header("1. Música de Menú")]
    public AudioClip menuMusicClip;
    [Range(0f, 1f)] public float menuMusicVolume = 0.60f;

    [Header("2. Música de Carrera")]
    public AudioClip gameplayMusicClip;
    [Range(0f, 1f)] public float gameplayMusicVolume = 0.55f;

    [Header("3. Salto de la Foca")]
    public AudioClip sealJumpClip;
    [Range(0f, 1f)] public float sealJumpVolume = 0.80f;
    [Tooltip("Duración máxima en segundos para cortar el segundo ladrido de la foca")]
    [Range(0.15f, 1.5f)] public float sealJumpDuration = 0.45f;

    [Header("4. Clic de Botones")]
    public AudioClip uiClickClip;
    [Range(0f, 1f)] public float uiClickVolume = 0.70f;

    [Header("5. Choque de la Foca con Obstáculo")]
    public AudioClip collisionClip;
    [Range(0f, 1f)] public float collisionVolume = 0.90f;
    [Tooltip("Adelanta el inicio del audio en segundos para saltar silencios o silbidos iniciales")]
    [Range(0f, 1.5f)] public float collisionStartOffset = 0f;

    [Header("6. Impacto de la Bola de Nieve (Si está vacío usa el de choque)")]
    public AudioClip snowballHitClip;
    [Range(0f, 1f)] public float snowballHitVolume = 0.95f;

    [Header("7. Combo 3 Peces Seguidos")]
    public AudioClip fishComboClip;
    [Range(0f, 1f)] public float fishComboVolume = 0.85f;

    [Header("8. Pez Individual (Opcional)")]
    public AudioClip singleFishClip;
    [Range(0f, 1f)] public float singleFishVolume = 0.65f;

    [Header("9. Deslizamiento / Cambio de Dirección")]
    public AudioClip laneSwitchClip;
    [Range(0f, 1f)] public float laneSwitchVolume = 0.60f;
    [Tooltip("Salta el silencio inicial del clip para que suene al instante al girar")]
    [Range(0f, 0.5f)] public float slideStartOffset = 0.08f;

    [Header("10. Salirse del Carril / Hundirse en la Nieve")]
    public AudioClip offTrackSinkClip;
    [Range(0f, 1f)] public float offTrackSinkVolume = 0.85f;

    private AudioSource musicSource;
    private AudioSource sfxSource;
    private AudioSource sealVoiceSource;
    private AudioSource impactSource;
    private AudioSource slideSource;
    private Coroutine sealCutRoutine;

#if UNITY_WEBGL && !UNITY_EDITOR
    private bool webAudioUnlocked = false;

    [DllImport("__Internal")]
    private static extern void InitWebGLAudioUnlock();
#endif

    void Awake()
    {
        instance = this;
        GameSettings.EnsureLoaded();

#if UNITY_WEBGL && !UNITY_EDITOR
        InitWebGLAudioUnlock();
#endif

        AudioListener.pause = false;
        AudioListener.volume = GameSettings.MasterVolume;

        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.loop = true;
        musicSource.playOnAwake = false;

        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.loop = false;
        sfxSource.playOnAwake = false;

        sealVoiceSource = gameObject.AddComponent<AudioSource>();
        sealVoiceSource.loop = false;
        sealVoiceSource.playOnAwake = false;

        impactSource = gameObject.AddComponent<AudioSource>();
        impactSource.loop = false;
        impactSource.playOnAwake = false;

        slideSource = gameObject.AddComponent<AudioSource>();
        slideSource.loop = false;
        slideSource.playOnAwake = false;
    }

    void Start()
    {
        if (menuMusicClip != null)
        {
            Debug.Log($"[AudioCheck] MenuClip: {menuMusicClip.name} | Estado: {menuMusicClip.loadState} | Duracion: {menuMusicClip.length}s | Vol: {AudioListener.volume}");
        }
    }

    void Update()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        if (!webAudioUnlocked)
        {
            bool userInteracted = (Mouse.current != null && (Mouse.current.leftButton.wasPressedThisFrame || Mouse.current.rightButton.wasPressedThisFrame)) ||
                                  (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame);
            if (userInteracted)
            {
                webAudioUnlocked = true;
                AudioListener.pause = false;
                AudioListener.volume = GameSettings.MasterVolume;

                if (musicSource != null && musicSource.clip != null)
                {
                    float clipVol = (musicSource.clip == menuMusicClip) ? menuMusicVolume : gameplayMusicVolume;
                    musicSource.volume = musicVolume * clipVol;
                    musicSource.Play();
                }
            }
        }
#endif

        if (musicSource != null && musicSource.isPlaying && musicSource.clip != null)
        {
            float clipVol = (musicSource.clip == menuMusicClip) ? menuMusicVolume : gameplayMusicVolume;
            musicSource.volume = musicVolume * clipVol;
        }
    }

    public void PlayMenuMusic()
    {
        PlayMusicTrack(menuMusicClip, menuMusicVolume);
    }

    public void PlayGameplayMusic()
    {
        PlayMusicTrack(gameplayMusicClip, gameplayMusicVolume);
    }

    public void StopMusic()
    {
        if (musicSource != null) musicSource.Stop();
    }

    private void PlayMusicTrack(AudioClip clip, float individualVolume)
    {
        if (musicSource == null || clip == null) return;

        bool sameClipPlaying = (musicSource.clip == clip && musicSource.isPlaying);
        musicSource.clip = clip;
        musicSource.volume = musicVolume * individualVolume;

#if UNITY_WEBGL && !UNITY_EDITOR
        if (!webAudioUnlocked) return;
#endif

        if (!sameClipPlaying)
        {
            musicSource.Play();
        }
    }

    public void PlaySealJump()
    {
        if (sealVoiceSource == null || sealJumpClip == null) return;

        if (sealCutRoutine != null)
        {
            StopCoroutine(sealCutRoutine);
        }

        sealVoiceSource.Stop();
        sealVoiceSource.clip = sealJumpClip;
        sealVoiceSource.time = 0f;
        sealVoiceSource.volume = sfxVolume * sealJumpVolume;
        sealVoiceSource.Play();

        sealCutRoutine = StartCoroutine(StopSealVoiceAfterDelay(sealJumpDuration));
    }

    private IEnumerator StopSealVoiceAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        if (sealVoiceSource != null && sealVoiceSource.isPlaying)
        {
            sealVoiceSource.Stop();
        }
    }

    public void PlayClick()
    {
        PlaySFX(uiClickClip, uiClickVolume);
    }

    public void PlayCollision()
    {
        PlayImpactClip(collisionClip, collisionVolume, collisionStartOffset);
    }

    public void PlaySnowballHit()
    {
        if (snowballHitClip != null)
        {
            PlayImpactClip(snowballHitClip, snowballHitVolume, 0f);
        }
        else
        {
            PlayImpactClip(collisionClip, snowballHitVolume, collisionStartOffset);
        }
    }

    private void PlayImpactClip(AudioClip clip, float individualVolume, float startOffset)
    {
        if (impactSource == null || clip == null) return;

        impactSource.Stop();
        impactSource.clip = clip;
        if (startOffset > 0.01f)
        {
            impactSource.time = Mathf.Clamp(startOffset, 0f, Mathf.Max(0f, clip.length - 0.05f));
        }
        impactSource.volume = sfxVolume * individualVolume;
        impactSource.Play();
    }

    public void PlayFishCombo()
    {
        PlaySFX(fishComboClip, fishComboVolume);
    }

    public void PlayFishSingle()
    {
        PlaySFX(singleFishClip, singleFishVolume);
    }

    public void PlayLaneSwitch(float speedRatio = 1f)
    {
        if (slideSource == null || laneSwitchClip == null) return;

        slideSource.Stop();
        slideSource.clip = laneSwitchClip;
        if (slideStartOffset > 0.01f)
        {
            slideSource.time = Mathf.Clamp(slideStartOffset, 0f, Mathf.Max(0f, laneSwitchClip.length - 0.05f));
        }

        float basePitch = Mathf.Lerp(0.96f, 1.15f, Mathf.Clamp01((speedRatio - 1f) * 0.8f));
        slideSource.pitch = basePitch + Random.Range(-0.04f, 0.04f);
        slideSource.volume = sfxVolume * laneSwitchVolume;
        slideSource.Play();
    }

    public void PlayOffTrackSink()
    {
        if (offTrackSinkClip != null)
        {
            PlaySFX(offTrackSinkClip, offTrackSinkVolume);
        }
        else
        {
            PlayImpactClip(collisionClip, offTrackSinkVolume * 0.75f, collisionStartOffset);
        }
    }

    private void PlaySFX(AudioClip clip, float individualVolume)
    {
        if (sfxSource == null || clip == null) return;
        sfxSource.PlayOneShot(clip, sfxVolume * individualVolume);
    }
}