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
    private AudioClip _generatedMachineLoadClip;
    private AudioClip _generatedFabricatorLaunchClip; // YENİ: Fabrikatör fırlatma sesi
    private AudioClip _generatedFanMotorClip;

    private float _currentPitch;
    private float _lastCollectTime;

    // Ses ayarı her slider hareketinde diske yazılmasın (mobilde takılma yapar)
    private bool _volumeDirty;
    private float _volumeSaveTime;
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

        if (sfxSource == null) sfxSource = gameObject.AddComponent<AudioSource>();
        if (pitchSfxSource == null) pitchSfxSource = gameObject.AddComponent<AudioSource>();

        _sfxVolume = PlayerPrefs.GetFloat(SfxVolumeKey, 0.8f);
        ApplyVolume();
        _currentPitch = basePitch;

        // Senkron çalıştırmak yerine Coroutine ile karelere bölerek üret
        StartCoroutine(GenerateProceduralAudioClipsRoutine());
    }

    private System.Collections.IEnumerator GenerateProceduralAudioClipsRoutine()
    {
        _generatedCollectClip = CreateCollectBubbleSound();
        yield return null; // 1 frame bekle, CPU nefes alsın

        _generatedDumpClip = CreateBasketDumpSound();
        _generatedCashClip = CreateCashCoinSound();
        yield return null;

        _generatedUpgradeClip = CreateUpgradeFanfareSound();
        _generatedClickClip = CreateButtonClickSound();
        yield return null;

        _generatedLandClip = CreateLandThudSound();
        _generatedMachineLoadClip = CreateMachineLoadSound();
        yield return null;

        _generatedFabricatorLaunchClip = CreateFabricatorLaunchSound();
        _generatedFanMotorClip = CreateFanMotorSound();
    }

    private void Update()
    {
        if (_volumeDirty && Time.unscaledTime >= _volumeSaveTime) FlushVolume();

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
        _volumeDirty = true;
        _volumeSaveTime = Time.unscaledTime + 0.5f;
    }

    private void FlushVolume()
    {
        if (!_volumeDirty) return;
        _volumeDirty = false;
        PlayerPrefs.Save();
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused) FlushVolume();
    }

    private void OnApplicationQuit()
    {
        FlushVolume();
    }

    private void ApplyVolume()
    {
        if (sfxSource != null) sfxSource.volume = _sfxVolume;
        if (pitchSfxSource != null) pitchSfxSource.volume = _sfxVolume;
    }

    #region Prosedürel Ses Sentezleyiciler

    // 1. Çamaşır Alma: Tokluğu azaltılmış, daha hafif, berrak ve çıtır baloncuk "Pop"
    private AudioClip CreateCollectBubbleSound()
    {
        float duration = 0.065f;
        int sampleCount = Mathf.RoundToInt(SampleRate * duration);
        float[] samples = new float[sampleCount];

        float startFreq = 360f;
        float peakFreq = 620f;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleCount;

            float freqProgress = Mathf.Sin(Mathf.Clamp01(t * 2.2f) * (Mathf.PI * 0.5f));
            float currentFreq = Mathf.Lerp(startFreq, peakFreq, freqProgress);
            float phase = 2f * Mathf.PI * currentFreq * (i / (float)SampleRate);

            float attack = Mathf.Clamp01(t * 35f);
            float decay = Mathf.Exp(-t * 18f);
            float envelope = attack * decay;

            float body = Mathf.Sin(phase);
            float transientClick = (t < 0.04f) ? Mathf.Sin(2f * Mathf.PI * 1100f * (i / (float)SampleRate)) * (1f - (t / 0.04f)) * 0.18f : 0f;

            samples[i] = (body * envelope * 0.4f) + transientClick;
        }

        AudioClip clip = AudioClip.Create("Synth_CollectCrispPop", sampleCount, 1, SampleRate, false);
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

    // 7. Makineye Çamaşır Girişi: İnce, berrak arcade "Ting! / Point" tınısı
    private AudioClip CreateMachineLoadSound()
    {
        float duration = 0.10f;
        int sampleCount = Mathf.RoundToInt(SampleRate * duration);
        float[] samples = new float[sampleCount];

        float freq1 = 1567.98f;
        float freq2 = 2349.32f;

        int offsetSamples = Mathf.RoundToInt(SampleRate * 0.015f);

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleCount;

            float env1 = Mathf.Exp(-t * 24f);
            float tone1 = Mathf.Sin(2f * Mathf.PI * freq1 * (i / (float)SampleRate)) * env1;

            float tone2 = 0f;
            if (i >= offsetSamples)
            {
                float t2 = (float)(i - offsetSamples) / sampleCount;
                float env2 = Mathf.Exp(-t2 * 26f);
                tone2 = Mathf.Sin(2f * Mathf.PI * freq2 * ((i - offsetSamples) / (float)SampleRate)) * env2;
            }

            samples[i] = (tone1 * 0.32f + tone2 * 0.42f) * 0.38f;
        }

        AudioClip clip = AudioClip.Create("Synth_MachinePointChimeThin", sampleCount, 1, SampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    // 8. Fabricator Fırlatma: Basınçlı hava tahliyesi ("pff-thump!")
    private AudioClip CreateFabricatorLaunchSound()
    {
        float duration = 0.22f;
        int sampleCount = Mathf.RoundToInt(SampleRate * duration);
        float[] samples = new float[sampleCount];

        System.Random rnd = new System.Random();

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleCount;
            float progress = (float)i / sampleCount;

            // Düşük frekanslı mekanik vuruş (120 Hz -> 40 Hz)
            float freq = Mathf.Lerp(120f, 40f, progress);
            float subBass = Mathf.Sin(2f * Mathf.PI * freq * (i / (float)SampleRate));

            // Basınçlı hava fısıltısı (Pnömatik gürültü)
            float noise = ((float)rnd.NextDouble() * 2f - 1f);

            // Zarf: Hızlı yükseliş (attack) ve üssel sönümleme (decay)
            float attack = Mathf.Clamp01(t / 0.015f);
            float decay = Mathf.Exp(-t * 18f);

            float sample = (subBass * 0.55f + noise * 0.45f) * attack * decay;
            samples[i] = Mathf.Clamp(sample * 0.55f, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create("Synth_FabricatorLaunch", sampleCount, 1, SampleRate, false);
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

    public void PlayCharacterLandSound()
    {
        if (_generatedLandClip == null || sfxSource == null) return;

        sfxSource.pitch = Random.Range(0.92f, 1.08f);
        sfxSource.PlayOneShot(_generatedLandClip);
    }

    public void PlayMachineLoadSound()
    {
        if (_generatedMachineLoadClip == null || sfxSource == null) return;

        sfxSource.pitch = Random.Range(0.96f, 1.04f);
        sfxSource.PlayOneShot(_generatedMachineLoadClip);
    }

    public void PlayFabricatorLaunchSound()
    {
        if (_generatedFabricatorLaunchClip == null || sfxSource == null) return;

        // Her atışta organik bir farklılık olması için hafif pitch varyasyonu
        float prevPitch = sfxSource.pitch;
        sfxSource.pitch = Random.Range(0.92f, 1.08f);
        sfxSource.PlayOneShot(_generatedFabricatorLaunchClip);
        sfxSource.pitch = prevPitch;
    }
// RAM'de sentezlenecek ses klipleri listene ekle:
    

    // GenerateProceduralAudioClips() metodu içine ekle:
    

    // Yeni Prosedürel Fan Sesi Metodu
    private AudioClip CreateFanMotorSound()
    {
        // 1 saniyelik, sürekli tekrar edebilen (loop) bir motor uğultusu yaratır
        float duration = 1.0f;
        int sampleCount = Mathf.RoundToInt(SampleRate * duration);
        float[] samples = new float[sampleCount];

        System.Random rnd = new System.Random();

        float subFreq = 45f;   // Kalın uğultu (Motor gövdesi)
        float bladeFreq = 120f; // Pervane dönüş sesi (Rüzgar)

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleCount;

            // 1. Motorun Sub-Bass Uğultusu
            float subBass = Mathf.Sin(2f * Mathf.PI * subFreq * (i / (float)SampleRate));

            // 2. Pervanenin Havayı Kesme Sesi (Testere dişi ve hafif dalgalanmalı)
            float bladeCut = Mathf.Sin(2f * Mathf.PI * bladeFreq * (i / (float)SampleRate));
            float bladeWobble = Mathf.Sin(2f * Mathf.PI * 4f * t); // Saniyede 4 kez hafif dalgalanma

            // 3. Rüzgar Fısıltısı (Filtrelenmiş Beyaz Gürültü)
            float windNoise = ((float)rnd.NextDouble() * 2f - 1f) * 0.15f;

            // Hepsini Harmanla
            float sample = (subBass * 0.4f) + (bladeCut * (0.3f + (bladeWobble * 0.1f))) + windNoise;

            samples[i] = Mathf.Clamp(sample * 0.35f, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create("Synth_FanMotor", sampleCount, 1, SampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    // Fan.cs'nin sesi alabilmesi için Public Getter
    public AudioClip GetFanMotorClip()
    {
        return _generatedFanMotorClip;
    }
    #endregion
}