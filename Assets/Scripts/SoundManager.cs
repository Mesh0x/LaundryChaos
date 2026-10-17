using UnityEngine;

public class SoundManager : MonoBehaviour
{
    public static SoundManager Instance { get; private set; }

    [Header("Audio Sources")]
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioSource pitchSfxSource;

    [Header("Pitch Scaling (Kombo Toplama)")]
    [SerializeField] private float basePitch = 1.0f;
    [SerializeField] private float pitchStep = 0.045f; // Eski 0.07f yerine daha tatlı yükselir
    [SerializeField] private float maxPitch = 1.45f;   // Eski 1.85f yerine kulağı tırmalamayan üst tavan
    [SerializeField] private float pitchResetTime = 0.5f;

    // Ses Ayarları
    private const string SfxVolumeKey = "Settings_SFXVolume";
    private float _sfxVolume = 0.8f;
    public float SfxVolume => _sfxVolume;

    // Kod ile RAM'de sentezlenecek ses klipleri
    private AudioClip _generatedCollectClip;
    private AudioClip _generatedDumpClip;
    private AudioClip _generatedCashClip;
    private AudioClip _generatedUpgradeClip;
    private AudioClip _generatedClickClip;

    private float _currentPitch;
    private float _lastCollectTime;
    private const int SampleRate = 44100;

    private void Awake()
    {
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

        if (sfxSource == null)
            sfxSource = gameObject.AddComponent<AudioSource>();

        if (pitchSfxSource == null)
            pitchSfxSource = gameObject.AddComponent<AudioSource>();

        // Kayıtlı ses seviyesini yükle ve AudioSource'lara aktar
        _sfxVolume = PlayerPrefs.GetFloat(SfxVolumeKey, 0.8f);
        ApplyVolume();

        _currentPitch = basePitch;

        // Tüm sesleri matematiksel formüllerle bellekte üret
        GenerateProceduralAudioClips();
    }

    private void Update()
    {
        if (Time.time - _lastCollectTime > pitchResetTime && _currentPitch > basePitch)
        {
            _currentPitch = Mathf.MoveTowards(_currentPitch, basePitch, Time.deltaTime * 3f);
        }
    }

    /// <summary>
    /// Settings slider'ından çağrılır: Tüm ses efektlerinin sesini günceller.
    /// </summary>
    public void SetVolume(float volume)
    {
        _sfxVolume = Mathf.Clamp01(volume);
        ApplyVolume();

        PlayerPrefs.SetFloat(SfxVolumeKey, _sfxVolume);
        PlayerPrefs.Save();
    }

    private void ApplyVolume()
    {
        if (sfxSource != null) sfxSource.volume = _sfxVolume;
        if (pitchSfxSource != null) pitchSfxSource.volume = _sfxVolume;
    }

    #region Prosedürel Ses Sentezleyiciler

    private void GenerateProceduralAudioClips()
    {
        _generatedCollectClip = CreateCollectBubbleSound();
        _generatedDumpClip = CreateBasketDumpSound();
        _generatedCashClip = CreateCashCoinSound();
        _generatedUpgradeClip = CreateUpgradeFanfareSound();
        _generatedClickClip = CreateButtonClickSound();
    }

    // 1. Çamaşır Alma: Tok, pürüzsüz ve kadifemsi baloncuk pop sesi (Cırtlak tizler törpülendi)
    private AudioClip CreateCollectBubbleSound()
    {
        float duration = 0.085f;
        int sampleCount = Mathf.RoundToInt(SampleRate * duration);
        float[] samples = new float[sampleCount];

        // Frekans aralığı daha tok ve sıcak tutuldu (280Hz -> 520Hz)
        float startFreq = 280f;
        float endFreq = 520f;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleCount;

            // Logaritmik frekans kayması: Başta hızlı yükselir, sonra yumuşar
            float currentFreq = Mathf.Lerp(startFreq, endFreq, Mathf.Pow(t, 0.45f));
            float phase = 2f * Mathf.PI * currentFreq * (i / (float)SampleRate);

            // Yumuşak açılış ve kadifemsi sönümleme
            float attack = Mathf.Clamp01(t * 18f);
            float decay = Mathf.Pow(1f - t, 2.4f);
            float envelope = attack * decay;

            // Ana ton + tokluk veren alt harmonik gövde sinüsü
            float primaryTone = Mathf.Sin(phase);
            float warmSubTone = Mathf.Sin(phase * 0.5f) * 0.35f;

            samples[i] = (primaryTone + warmSubTone) * envelope * 0.38f;
        }

        AudioClip clip = AudioClip.Create("Synth_Collect", sampleCount, 1, SampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    // 2. Sepet Boşaltma: Tok, seri bas pıtırtısı
    private AudioClip CreateBasketDumpSound()
    {
        float duration = 0.05f;
        int sampleCount = Mathf.RoundToInt(SampleRate * duration);
        float[] samples = new float[sampleCount];

        float startFreq = 220f;
        float endFreq = 90f;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleCount;
            float currentFreq = Mathf.Lerp(startFreq, endFreq, t);
            float phase = 2f * Mathf.PI * currentFreq * (i / (float)SampleRate);
            
            float envelope = Mathf.Pow(1f - t, 2f);
            samples[i] = Mathf.Sin(phase) * envelope * 0.4f;
        }

        AudioClip clip = AudioClip.Create("Synth_Dump", sampleCount, 1, SampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    // 3. Para/Makine: Metalik çift tınlama (FM sentezi / iki çan frekansı)
    private AudioClip CreateCashCoinSound()
    {
        float duration = 0.35f;
        int sampleCount = Mathf.RoundToInt(SampleRate * duration);
        float[] samples = new float[sampleCount];

        float freqA = 1318.5f; // E6
        float freqB = 1975.5f; // B6

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleCount;
            
            float toneA = Mathf.Sin(2f * Mathf.PI * freqA * (i / (float)SampleRate));
            float toneB = Mathf.Sin(2f * Mathf.PI * freqB * (i / (float)SampleRate));
            
            float envA = Mathf.Exp(-t * 9f);
            float envB = (t > 0.04f) ? Mathf.Exp(-(t - 0.04f) * 11f) : 0f;

            samples[i] = (toneA * envA * 0.3f) + (toneB * envB * 0.35f);
        }

        AudioClip clip = AudioClip.Create("Synth_Cash", sampleCount, 1, SampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    // 4. Upgrade: Yükselen neşeli arpej (C5 -> E5 -> G5 -> C6)
    private AudioClip CreateUpgradeFanfareSound()
    {
        float noteDuration = 0.065f;
        float[] chordFreqs = { 523.25f, 659.25f, 783.99f, 1046.50f };
        int totalSamples = Mathf.RoundToInt(SampleRate * noteDuration * chordFreqs.Length);
        float[] samples = new float[totalSamples];

        int samplesPerNote = Mathf.RoundToInt(SampleRate * noteDuration);

        for (int noteIdx = 0; noteIdx < chordFreqs.Length; noteIdx++)
        {
            float freq = chordFreqs[noteIdx];
            for (int s = 0; s < samplesPerNote; s++)
            {
                int globalIndex = (noteIdx * samplesPerNote) + s;
                if (globalIndex >= totalSamples) break;

                float t = (float)s / samplesPerNote;
                float phase = 2f * Mathf.PI * freq * (s / (float)SampleRate);
                
                float envelope = (1f - t);
                samples[globalIndex] = Mathf.Sin(phase) * envelope * 0.35f;
            }
        }

        AudioClip clip = AudioClip.Create("Synth_Upgrade", totalSamples, 1, SampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    // 5. Buton Tıklaması: Çok kısa, temiz arayüz çıtırtısı
    private AudioClip CreateButtonClickSound()
    {
        float duration = 0.035f;
        int sampleCount = Mathf.RoundToInt(SampleRate * duration);
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleCount;
            float phase = 2f * Mathf.PI * 700f * (i / (float)SampleRate);
            samples[i] = Mathf.Sin(phase) * (1f - t) * 0.25f;
        }

        AudioClip clip = AudioClip.Create("Synth_Click", sampleCount, 1, SampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    #endregion

    #region Oynatma Metotları

    public void PlayCollectSound()
    {
        if (_generatedCollectClip == null || pitchSfxSource == null) return;

        pitchSfxSource.pitch = _currentPitch;
        pitchSfxSource.PlayOneShot(_generatedCollectClip);

        _lastCollectTime = Time.time;
        _currentPitch = Mathf.Min(_currentPitch + pitchStep, maxPitch);
    }

    public void PlayBasketDumpSound()
    {
        if (_generatedDumpClip == null || sfxSource == null) return;
        
        sfxSource.pitch = Random.Range(0.95f, 1.05f);
        sfxSource.PlayOneShot(_generatedDumpClip);
    }

    public void PlayCashSound()
    {
        if (_generatedCashClip == null || sfxSource == null) return;

        sfxSource.pitch = Random.Range(0.98f, 1.03f);
        sfxSource.PlayOneShot(_generatedCashClip);
    }

    public void PlayUpgradeSound()
    {
        if (_generatedUpgradeClip == null || sfxSource == null) return;

        sfxSource.pitch = 1.0f;
        sfxSource.PlayOneShot(_generatedUpgradeClip);
    }

    public void PlayButtonClick()
    {
        if (_generatedClickClip == null || sfxSource == null) return;

        sfxSource.pitch = 1.0f;
        sfxSource.PlayOneShot(_generatedClickClip);
    }

    #endregion
}