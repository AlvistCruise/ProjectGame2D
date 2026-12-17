using UnityEngine;

public class SoundEffectManager : MonoBehaviour
{
    private const string SfxVolumeKey = "SFXVolume";

    private static SoundEffectManager Instance;
    private static AudioSource audioSource;
    private static SoundEffectLibrary soundEffectLibrary;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            audioSource = GetComponent<AudioSource>();
            soundEffectLibrary = GetComponent<SoundEffectLibrary>();

            if (audioSource != null)
            {
                audioSource.volume = GetSavedVolume();
            }

            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public static float GetSavedVolume()
    {
        return Mathf.Clamp01(PlayerPrefs.GetFloat(SfxVolumeKey, 1f));
    }

    public static void SetVolume(float volume)
    {
        volume = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat(SfxVolumeKey, volume);
        PlayerPrefs.Save();

        if (audioSource != null)
        {
            audioSource.volume = volume;
        }
    }

    public static void Play(string soundName)
    {
        if (soundEffectLibrary == null || audioSource == null) return;

        AudioClip audioClip = soundEffectLibrary.GetRandomClip(soundName);
        if (audioClip != null)
        {
            audioSource.volume = GetSavedVolume();
            audioSource.PlayOneShot(audioClip);
        }
    }
}
