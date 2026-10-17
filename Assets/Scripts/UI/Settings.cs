using UnityEngine;
using UnityEngine.UI;

public class Settings : MonoBehaviour
{
    [Header("Slider Referansları")]
    [Tooltip("Arka plan müziği ses seviyesi slider'ı (0.0 - 1.0)")]
    [SerializeField] private Slider musicSlider;

    [Tooltip("Ses efektleri (SFX) ses seviyesi slider'ı (0.0 - 1.0)")]
    [SerializeField] private Slider sfxSlider;

    private const string MusicVolumeKey = "Settings_MusicVolume";
    private const string SfxVolumeKey = "Settings_SFXVolume";

    private void Awake()
    {
        if (musicSlider != null)
        {
            musicSlider.minValue = 0f;
            musicSlider.maxValue = 1f;
        }

        if (sfxSlider != null)
        {
            sfxSlider.minValue = 0f;
            sfxSlider.maxValue = 1f;
        }
    }

    private void Start()
    {
        InitializeSliders();
    }

    private void OnEnable()
    {
        InitializeSliders();
    }

    private void InitializeSliders()
    {
        // 1. Müzik Değerini Oku ve Slider'a Ata
        float savedMusicVol = PlayerPrefs.GetFloat(MusicVolumeKey, 0.5f);
        if (musicSlider != null)
        {
            musicSlider.onValueChanged.RemoveListener(OnMusicSliderChanged);
            musicSlider.value = savedMusicVol;
            musicSlider.onValueChanged.AddListener(OnMusicSliderChanged);
        }

        // 2. SFX Değerini Oku ve Slider'a Ata
        float savedSfxVol = PlayerPrefs.GetFloat(SfxVolumeKey, 0.8f);
        if (sfxSlider != null)
        {
            sfxSlider.onValueChanged.RemoveListener(OnSfxSliderChanged);
            sfxSlider.value = savedSfxVol;
            sfxSlider.onValueChanged.AddListener(OnSfxSliderChanged);
        }
    }

    public void OnMusicSliderChanged(float value)
    {
        if (MusicManager.Instance != null)
        {
            MusicManager.Instance.SetVolume(value);
        }
        else
        {
            PlayerPrefs.SetFloat(MusicVolumeKey, value);
            PlayerPrefs.Save();
        }
    }

    public void OnSfxSliderChanged(float value)
    {
        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.SetVolume(value);
        }
        else
        {
            PlayerPrefs.SetFloat(SfxVolumeKey, value);
            PlayerPrefs.Save();
        }
    }
}