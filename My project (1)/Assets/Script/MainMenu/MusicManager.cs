using UnityEngine;
using UnityEngine.UI;

public class MusicManager : MonoBehaviour
{
    private const string BgmVolumeKey = "BGMVolume";

    public static MusicManager Instance;
    private AudioSource audioSource;
    public AudioClip backgroundMusic;
    [SerializeField] private Slider bgmSlider;
    [SerializeField] private Slider sfxSlider;

    private float currentVolume = 1f;

    private void Awake()
    {
        Instance = this;
        audioSource = GetComponent<AudioSource>();

        float defaultVolume = audioSource != null ? audioSource.volume : 1f;
        currentVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(BgmVolumeKey, defaultVolume));

        if (audioSource != null)
        {
            audioSource.volume = currentVolume;
        }
    }

    void Start()
    {
        if (backgroundMusic != null)
        {
            PlayBackgroundMusic(false, backgroundMusic);
        }

        if (bgmSlider != null)
        {
            bgmSlider.SetValueWithoutNotify(currentVolume);
            bgmSlider.onValueChanged.AddListener(SetVolume);
        }

        if (sfxSlider != null)
        {
            sfxSlider.SetValueWithoutNotify(SoundEffectManager.GetSavedVolume());
            sfxSlider.onValueChanged.AddListener(SoundEffectManager.SetVolume);
        }
    }

    private void OnDestroy()
    {
        if (bgmSlider != null)
        {
            bgmSlider.onValueChanged.RemoveListener(SetVolume);
        }

        if (sfxSlider != null)
        {
            sfxSlider.onValueChanged.RemoveListener(SoundEffectManager.SetVolume);
        }
    }

    public static float GetSavedVolume()
    {
        return Mathf.Clamp01(PlayerPrefs.GetFloat(BgmVolumeKey, 1f));
    }

    public static void SetVolume(float volume)
    {
        volume = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat(BgmVolumeKey, volume);
        PlayerPrefs.Save();

        if (Instance == null) return;

        Instance.currentVolume = volume;

        if (Instance.audioSource != null)
        {
            Instance.audioSource.volume = volume;
        }

        if (Instance.bgmSlider != null && !Mathf.Approximately(Instance.bgmSlider.value, volume))
        {
            Instance.bgmSlider.SetValueWithoutNotify(volume);
        }
    }

    public void OnValueChanged()
    {
        if (bgmSlider != null)
        {
            SetVolume(bgmSlider.value);
        }
    }

    public void PlayBackgroundMusic(bool resetSong, AudioClip audioClip = null)
    {
        if (audioSource == null) return;

        if (audioClip != null)
        {
            audioSource.clip = audioClip;
        }

        audioSource.volume = currentVolume;

        if (audioSource.clip != null)
        {
            if (resetSong)
            {
                audioSource.Stop();
            }
            if (!audioSource.isPlaying)
            {
                audioSource.Play();
            }
        }
    }

    public void PauseBackgroundMusic()
    {
        if (audioSource != null)
        {
            audioSource.Pause();
        }
    }

    public void StopBackgroundMusic()
    {
        if (audioSource != null)
        {
            audioSource.Stop();
        }
    }
}
