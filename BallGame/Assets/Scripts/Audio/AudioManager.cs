using UnityEngine;
using UnityEngine.Audio;
using DG.Tweening;
using UnityEngine.SceneManagement;

public enum GameSfx
{
    Move,
    Attack,
    Hit,
    Death,
    ItemPickup,
    ItemUse,
    ButtonClick,
    Achievement,
    Transition,
    Impact
}

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance
    {
        get;
        private set;
    }

    [Header("Audio Mixer")]
    [SerializeField] private AudioMixer audioMixer;

    [Header("Audio Sources")]
    [SerializeField] private AudioSource bgmSource;
    [SerializeField] private AudioSource sfxSource;

    [Header("씬 설정")]
    [SerializeField]
    private string mainMenuScene = "MainMenuScene";

    [Header("BGM")]
    [SerializeField] private AudioClip mainMenuBGM;
    [SerializeField] private AudioClip stageBGM;

    [Header("전투 효과음")]
    [SerializeField] private AudioClip moveSFX;
    [SerializeField] private AudioClip attackSFX;
    [SerializeField] private AudioClip hitSFX;
    [SerializeField] private AudioClip deathSFX;

    [Header("아이템 효과음")]
    [SerializeField] private AudioClip itemPickupSFX;
    [SerializeField] private AudioClip itemUseSFX;

    [Header("UI 효과음")]
    [SerializeField] private AudioClip buttonClickSFX;
    [SerializeField] private AudioClip achievementSFX;

    [Header("결과 화면 효과음")]
    [SerializeField] private AudioClip transitionSFX;
    [SerializeField] private AudioClip impactSFX;

    public const float DefaultMaster = 0.8f;
    public const float DefaultBGM = 0.75f;
    public const float DefaultSFX = 1f;

    public float MasterVolume { get; private set; }
    public float BGMVolume { get; private set; }
    public float SFXVolume { get; private set; }

    private bool initialized;

    private Tween bgmFadeTween;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        DontDestroyOnLoad(gameObject);

        MasterVolume = Mathf.Clamp01(
            PlayerPrefs.GetFloat(
                "Audio_Master", DefaultMaster
            )
        );

        BGMVolume = Mathf.Clamp01(
            PlayerPrefs.GetFloat(
                "Audio_BGM", DefaultBGM
            )
        );

        SFXVolume = Mathf.Clamp01(
            PlayerPrefs.GetFloat(
                "Audio_SFX", DefaultSFX
            )
        );

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void Start()
    {
        if (Instance != this)
            return;

        ApplyAllVolumes();

        initialized = true;

        PlaySceneBGM(
            SceneManager.GetActiveScene().name
        );
    }

    private void OnDestroy()
    {
        if (Instance != this)
            return;

        SceneManager.sceneLoaded -= OnSceneLoaded;

        Instance = null;
    }

    private void OnSceneLoaded(
        Scene scene,
        LoadSceneMode mode
    )
    {
        if (!initialized)
            return;

        PlaySceneBGM(scene.name);
    }

    private void PlaySceneBGM(string sceneName)
    {
        if (sceneName == mainMenuScene)
        {
            // 메인 메뉴는 버튼을 눌러야 재생
            StopBGM();
        }
        else
        {
            // 게임 스테이지는 자동 재생
            PlayBGM(stageBGM);
        }
    }

    public void PlayBGM(AudioClip clip)
    {
        if (bgmSource == null)
            return;

        bgmFadeTween?.Kill();
        bgmFadeTween = null;

        bgmSource.volume = 1f;

        if (clip == null)
        {
            bgmSource.Stop();
            return;
        }

        if (bgmSource.clip == clip &&
            bgmSource.isPlaying)
        {
            return;
        }

        bgmSource.Stop();

        bgmSource.clip = clip;
        bgmSource.loop = true;

        bgmSource.Play();
    }

    public void StopBGM()
    {
        bgmFadeTween?.Kill();
        bgmFadeTween = null;

        if (bgmSource == null)
            return;

        bgmSource.Stop();

        bgmSource.volume = 1f;
    }

    public void PlaySfx(GameSfx type)
    {
        AudioClip clip = null;

        switch (type)
        {
            case GameSfx.Move:
                clip = moveSFX;
                break;

            case GameSfx.Attack:
                clip = attackSFX;
                break;

            case GameSfx.Hit:
                clip = hitSFX;
                break;

            case GameSfx.Death:
                clip = deathSFX;
                break;

            case GameSfx.ItemPickup:
                clip = itemPickupSFX;
                break;

            case GameSfx.ItemUse:
                clip = itemUseSFX;
                break;

            case GameSfx.ButtonClick:
                clip = buttonClickSFX;
                break;

            case GameSfx.Achievement:
                clip = achievementSFX;
                break;

            case GameSfx.Transition:
                clip = transitionSFX;
                break;

            case GameSfx.Impact:
                clip = impactSFX;
                break;
        }

        PlaySfx(clip);
    }

    public void PlaySfx(AudioClip clip)
    {
        if (clip == null || sfxSource == null)
            return;

        sfxSource.PlayOneShot(clip);
    }

    public void SetMasterVolume(float value)
    {
        MasterVolume = Mathf.Clamp01(value);

        ApplyVolume(
            "MasterVolume",
            MasterVolume
        );

        PlayerPrefs.SetFloat(
            "Audio_Master",
            MasterVolume
        );
    }

    public void SetBGMVolume(float value)
    {
        BGMVolume = Mathf.Clamp01(value);

        ApplyVolume(
            "BGMVolume",
            BGMVolume
        );

        PlayerPrefs.SetFloat(
            "Audio_BGM",
            BGMVolume
        );
    }

    public void SetSFXVolume(float value)
    {
        SFXVolume = Mathf.Clamp01(value);

        ApplyVolume(
            "SFXVolume",
            SFXVolume
        );

        PlayerPrefs.SetFloat(
            "Audio_SFX",
            SFXVolume
        );
    }

    private void ApplyAllVolumes()
    {
        ApplyVolume("MasterVolume", MasterVolume);
        ApplyVolume("BGMVolume", BGMVolume);
        ApplyVolume("SFXVolume", SFXVolume);
    }

    private void ApplyVolume(
        string parameter,
        float value
    )
    {
        if (audioMixer == null)
            return;

        float decibel = value <= 0.0001f
            ? -80f
            : Mathf.Max(
                -80f,
                Mathf.Log10(value) * 20f
            );

        if (!audioMixer.SetFloat(parameter, decibel))
        {
            Debug.LogWarning(
                $"Mixer 파라미터 확인: {parameter}"
            );
        }
    }

    public void ResetVolume()
    {
        SetMasterVolume(DefaultMaster);
        SetBGMVolume(DefaultBGM);
        SetSFXVolume(DefaultSFX);

        SaveSettings();
    }

    public void SaveSettings()
    {
        PlayerPrefs.Save();
    }

    private void OnApplicationQuit()
    {
        if (Instance == this)
            SaveSettings();
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused && Instance == this)
            SaveSettings();
    }

    public void PlayMainMenuBGM()
    {
        Debug.Log("메인 메뉴 BGM 재생 요청");

        if (bgmSource == null)
        {
            Debug.LogError("BGM Source가 연결되지 않았습니다.");
            return;
        }

        if (mainMenuBGM == null)
        {
            Debug.LogError("Main Menu BGM이 연결되지 않았습니다.");
            return;
        }

        // 이미 정상적으로 재생 중이라면 유지
        if (bgmSource.clip == mainMenuBGM &&
            bgmSource.isPlaying &&
            (bgmSource.volume > 0.001f ||
             (bgmFadeTween != null && bgmFadeTween.IsActive())))
        {
            return;
        }

        // 기존 페이드 제거
        bgmFadeTween?.Kill();

        // 기존 음악 정지
        bgmSource.Stop();

        // 음악 설정
        bgmSource.clip = mainMenuBGM;
        bgmSource.loop = true;
        bgmSource.volume = 0f;
        bgmSource.mute = false;

        // 볼륨 0으로 음악 재생 시작
        bgmSource.Play();

        // 1.2초 동안 볼륨 증가
        bgmFadeTween = DOTween.To(
            () => bgmSource.volume,
            value => bgmSource.volume = value,
            1f,
            7f
        )
        .SetEase(Ease.OutQuad)
        .SetUpdate(true);

        Debug.Log(
            $"BGM 재생 시작: {mainMenuBGM.name}"
        );
    }
}