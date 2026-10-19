using UnityEngine;

public class SoundManager : MonoBehaviour
{
    public static SoundManager Instance { get; private set; }

    [Header("Audio Sources")]
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioSource pitchSfxSource;

    [Header("Pitch Scaling (Kombo Toplama)")]
    [SerializeField] private float basePitch = 1.0f;
    [SerializeField] private float pitchStep = 0.045f;
    [SerializeField] private float maxPitch = 1.45f;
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
    private AudioClip _generatedLandClip;
    private AudioClip _generatedMachineLoadClip; // Çamaşır makineye girme sesi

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

        _sfxVolume = PlayerPrefs.GetFloat(SfxVolumeKey, 0.8f);
        ApplyVolume();

        _currentPitch = basePitch;

        GenerateProceduralAudioClips();
    }

    private void Update()
    {
        if (Time.time - _lastCollectTime > pitchResetTime && _currentPitch > basePitch)
        {
            _currentPitch = Mathf.MoveTowards(_currentPitch, basePitch, Time.deltaTime * 3f);
        }
    }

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
        _generatedLandClip = CreateLandThudSound();
        _generatedMachineLoadClip = CreateMachineLoadSound();
    }

    // 1. Çamaşır Alma: Tok, yuvarlak, sulu ve çıtır "Plop / Pop" efekti
   // 1. Çamaşır Alma: Tokluğu azaltılmış, daha hafif, berrak ve çıtır baloncuk "Pop"
    private AudioClip CreateCollectBubbleSound()
    {
        float duration = 0.065f;
        int sampleCount = Mathf.RoundToInt(SampleRate * duration);
        float[] samples = new float[sampleCount];

        // 360Hz -> 620Hz: Ağır alt baslar temizlendi, daha hafif ve neşeli tona taşındı
        float startFreq = 360f;
        float peakFreq = 620f;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleCount;

            // Hızlı kavisli yükseliş
            float freqProgress = Mathf.Sin(Mathf.Clamp01(t * 2.2f) * (Mathf.PI * 0.5f));
            float currentFreq = Mathf.Lerp(startFreq, peakFreq, freqProgress);
            float phase = 2f * Mathf.PI * currentFreq * (i / (float)SampleRate);

            // Daha hızlı ve keskin sönümleme (tokluğu önler)
            float attack = Mathf.Clamp01(t * 35f);
            float decay = Mathf.Exp(-t * 18f);
            float envelope = attack * decay;

            // Saf ana pop tonu (ağırlaştıran alt harmonik kaldırıldı)
            float body = Mathf.Sin(phase);

            // Girişte minik, çıtır kumaş/balon ayrılma pıtırtısı
            float transientClick = (t < 0.04f) ? Mathf.Sin(2f * Mathf.PI * 1100f * (i / (float)SampleRate)) * (1f - (t / 0.04f)) * 0.18f : 0f;

            samples[i] = (body * envelope * 0.4f) + transientClick;
        }

        AudioClip clip = AudioClip.Create("Synth_CollectCrispPop", sampleCount, 1, SampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    // 7. Makineye Çamaşır Girişi: Bir tık daha ince, berrak arcade "Ting! / Point" tınısı
    private AudioClip CreateMachineLoadSound()
    {
        float duration = 0.10f;
        int sampleCount = Mathf.RoundToInt(SampleRate * duration);
        float[] samples = new float[sampleCount];

        // G6 (1568 Hz) ve D7 (2349 Hz): Çok daha parlak, saf ve tatlı arcade puan tınısı
        float freq1 = 1567.98f;
        float freq2 = 2349.32f;

        int offsetSamples = Mathf.RoundToInt(SampleRate * 0.015f);

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleCount;

            // 1. Ana parlak çan
            float env1 = Mathf.Exp(-t * 24f);
            float tone1 = Mathf.Sin(2f * Mathf.PI * freq1 * (i / (float)SampleRate)) * env1;

            // 2. Bir tık gecikmeli vuran ince kristal ışıltı
            float tone2 = 0f;
            if (i >= offsetSamples)
            {
                float t2 = (float)(i - offsetSamples) / sampleCount;
                float env2 = Mathf.Exp(-t2 * 26f);
                tone2 = Mathf.Sin(2f * Mathf.PI * freq2 * ((i - offsetSamples) / (float)SampleRate)) * env2;
            }

            // Sıfır tokluk, saf puan/arıza hissi olmayan melodik ding
            samples[i] = (tone1 * 0.32f + tone2 * 0.42f) * 0.38f;
        }

        AudioClip clip = AudioClip.Create("Synth_MachinePointChimeThin", sampleCount, 1, SampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    // 2. Sepet Boşaltma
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

    // 3. Para/Makine
    private AudioClip CreateCashCoinSound()
    {
        float duration = 0.35f;
        int sampleCount = Mathf.RoundToInt(SampleRate * duration);
        float[] samples = new float[sampleCount];

        float freqA = 1318.5f;
        float freqB = 1975.5f;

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

    // 4. Upgrade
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

    // 5. Buton Tıklaması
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

    // 6. Yere İniş: Tok esnek darbe
    private AudioClip CreateLandThudSound()
    {
        float duration = 0.12f;
        int sampleCount = Mathf.RoundToInt(SampleRate * duration);
        float[] samples = new float[sampleCount];

        float startFreq = 160f;
        float endFreq = 55f;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleCount;
            float currentFreq = Mathf.Lerp(startFreq, endFreq, Mathf.Pow(t, 0.4f));
            float phase = 2f * Mathf.PI * currentFreq * (i / (float)SampleRate);
            float envelope = Mathf.Pow(1f - t, 3.2f);

            float baseThud = Mathf.Sin(phase);
            float harmonic = Mathf.Sin(phase * 0.5f) * 0.4f;

            samples[i] = (baseThud + harmonic) * envelope * 0.5f;
        }

        AudioClip clip = AudioClip.Create("Synth_LandThud", sampleCount, 1, SampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    // 7. Makineye Çamaşır Girişi: Metalik Tambur Tokmağı / Islak Kumaş Çarpması
    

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

    public void PlayCharacterLandSound()
    {
        if (_generatedLandClip == null || sfxSource == null) return;

        sfxSource.pitch = Random.Range(0.92f, 1.08f);
        sfxSource.PlayOneShot(_generatedLandClip);
    }

    public void PlayMachineLoadSound()
    {
        if (_generatedMachineLoadClip == null || sfxSource == null) return;

        // Tamburun doluluğuna organik hava katmak için hafif rastgele pitch
        sfxSource.pitch = Random.Range(0.96f, 1.04f);
        sfxSource.PlayOneShot(_generatedMachineLoadClip);
    }

    #endregion
}