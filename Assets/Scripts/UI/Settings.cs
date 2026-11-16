using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Settings : MonoBehaviour
{
    [Header("Slider Referansları")]
    [Tooltip("Arka plan müziği ses seviyesi slider'ı (0.0 - 1.0)")]
    [SerializeField] private Slider musicSlider;

    [Tooltip("Ses efektleri (SFX) ses seviyesi slider'ı (0.0 - 1.0)")]
    [SerializeField] private Slider sfxSlider;

    [Header("Dil Seçimi (TMP Dropdown)")]
    [Tooltip("Panele eklediğin TextMeshPro - Dropdown bileşenini buraya sürükle")]
    [SerializeField] private TMP_Dropdown languageDropdown;

    private const string MusicVolumeKey = "Settings_MusicVolume";
    private const string SfxVolumeKey = "Settings_SFXVolume";

    private static readonly List<string> LanguageLabels = new List<string>
    {
        "English",
        "Türkçe",
        "Español",
        "Русский",
        "日本語",
        "简体中文"
    };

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
        InitializeLanguageDropdown();
    }

    private void OnEnable()
    {
        InitializeSliders();
        InitializeLanguageDropdown();
    }

    private void InitializeSliders()
    {
        float savedMusicVol = PlayerPrefs.GetFloat(MusicVolumeKey, 0.5f);
        if (musicSlider != null)
        {
            musicSlider.onValueChanged.RemoveListener(OnMusicSliderChanged);
            musicSlider.value = savedMusicVol;
            musicSlider.onValueChanged.AddListener(OnMusicSliderChanged);
        }

        float savedSfxVol = PlayerPrefs.GetFloat(SfxVolumeKey, 0.8f);
        if (sfxSlider != null)
        {
            sfxSlider.onValueChanged.RemoveListener(OnSfxSliderChanged);
            sfxSlider.value = savedSfxVol;
            sfxSlider.onValueChanged.AddListener(OnSfxSliderChanged);
        }
    }

    private void InitializeLanguageDropdown()
    {
        if (languageDropdown == null) return;

        languageDropdown.onValueChanged.RemoveListener(OnLanguageDropdownChanged);

        languageDropdown.ClearOptions();
        languageDropdown.AddOptions(LanguageLabels);

        int currentLangIndex = LocalizationManager.Instance != null
            ? (int)LocalizationManager.Instance.CurrentLanguage
            : PlayerPrefs.GetInt("Game_SelectedLanguage", 0);

        languageDropdown.SetValueWithoutNotify(Mathf.Clamp(currentLangIndex, 0, LanguageLabels.Count - 1));
        languageDropdown.RefreshShownValue();

        languageDropdown.onValueChanged.AddListener(OnLanguageDropdownChanged);
    }

    public void OnLanguageDropdownChanged(int index)
    {
        if (LocalizationManager.Instance != null)
        {
            LocalizationManager.Instance.SetLanguageByIndex(index);
        }
        else
        {
            PlayerPrefs.SetInt("Game_SelectedLanguage", index);
            PlayerPrefs.Save();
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