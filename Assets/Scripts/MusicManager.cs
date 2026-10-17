using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class MusicManager : MonoBehaviour
{
    public static MusicManager Instance { get; private set; }

    [Header("Müzik Parçaları")]
    [Tooltip("Varsayılan arka plan müziği")]
    [SerializeField] private AudioClip backgroundMusic;

    private AudioSource _audioSource;
    private const string MusicVolumeKey = "Settings_MusicVolume";
    private float _currentVolume = 0.5f;

    public float CurrentVolume => _currentVolume;

    private void Awake()
    {
        // Singleton & Sahneler arası yok olmama (DontDestroyOnLoad)
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        _audioSource = GetComponent<AudioSource>();
        _audioSource.loop = true;
        _audioSource.playOnAwake = false;

        // Kaydedilmiş ses seviyesini yükle (Varsayılan 0.5f)
        _currentVolume = PlayerPrefs.GetFloat(MusicVolumeKey, 0.5f);
        _audioSource.volume = _currentVolume;

        if (backgroundMusic != null)
        {
            _audioSource.clip = backgroundMusic;
            _audioSource.Play();
        }
    }

    /// <summary>
    /// Settings menüsündeki Slider'ın (0.0f - 1.0f) doğrudan tetikleyeceği fonksiyon.
    /// </summary>
    public void SetVolume(float volume)
    {
        _currentVolume = Mathf.Clamp01(volume);
        
        if (_audioSource != null)
        {
            _audioSource.volume = _currentVolume;
        }

        PlayerPrefs.SetFloat(MusicVolumeKey, _currentVolume);
        PlayerPrefs.Save();
    }

    /// <summary>
    /// Müziği duraklatır/devam ettirir.
    /// </summary>
    public void ToggleMusic(bool isMuted)
    {
        if (_audioSource == null) return;

        if (isMuted)
        {
            _audioSource.Pause();
        }
        else
        {
            _audioSource.UnPause();
        }
    }

    /// <summary>
    /// Sahne değiştiğinde farklı bir müzik parçasına yumuşak geçiş yapmak istersen.
    /// </summary>
    public void PlayMusic(AudioClip newClip)
    {
        if (newClip == null || _audioSource.clip == newClip) return;

        _audioSource.clip = newClip;
        _audioSource.Play();
    }
}