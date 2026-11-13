using System.Collections;
using UnityEngine;

public class MachineBuildSequence : MonoBehaviour
{
    [Header("Makine Görsel Hedefi")]
    [Tooltip("Boş bırakılırsa bu objenin kendi Transform'unu kullanır. Child görsel varsa onu sürükle.")]
    [SerializeField] private Transform machineVisualRoot;
    [SerializeField] private SpriteRenderer[] machineRenderers;

    [Header("Ayrı Worker Objesi / Prefab Ayarları")]
    [Tooltip("Üzerinde BuilderWorker scripti olan Scene objesi VEYA Prefab sürükle")]
    [SerializeField] private GameObject workerObjectOrPrefab;
    [Tooltip("Worker'ın çıkacağı nokta (Boş bırakılırsa bu makinenin pozisyonunu kullanır)")]
    [SerializeField] private Transform workerSpawnPoint;
    [Tooltip("Çekiç animasyonu kaç tam tur (vuruş) oynatılsın?")]
    [SerializeField] private int hammerLoopCount = 2;

    [Header("Pop-Up / Oturma Ayarları")]
    [SerializeField] private float popDuration = 0.32f;
    [SerializeField] private float popOvershootScale = 1.18f;

    [Header("Toz Partikülleri & Sesler")]
    [Tooltip("Makine ortaya çıkarken patlayan büyük toz bulutu")]
    [SerializeField] private ParticleSystem spawnDustCloudPS;
    [Tooltip("Kurulum tamamlandığında çalacak ses")]
    [SerializeField] private AudioSource buildCompleteAudio;

    private Vector3 _originalScale = Vector3.one;
    private Coroutine _buildRoutine;
    private GameObject _spawnedRuntimeWorker;
    private bool _isInitialized = false;

    private void Awake()
    {
        EnsureInitialized();
    }

    private void EnsureInitialized()
    {
        if (_isInitialized) return;
        _isInitialized = true;

        if (machineVisualRoot == null)
            machineVisualRoot = transform;

        _originalScale = machineVisualRoot.localScale;

        if (machineRenderers == null || machineRenderers.Length == 0)
            machineRenderers = GetComponentsInChildren<SpriteRenderer>(true);

        if (workerObjectOrPrefab != null && workerObjectOrPrefab.scene.IsValid())
        {
            workerObjectOrPrefab.SetActive(false);
        }
    }

    private void OnDestroy()
    {
        if (_spawnedRuntimeWorker != null)
        {
            Destroy(_spawnedRuntimeWorker);
        }
    }

    /// <summary>
    /// Oyun ilk açıldığında kayıtlı makineleri animasyonsuz, anında görünür yapar.
    /// </summary>
    [ContextMenu("Test: Makineyi Anında Göster (Sıfırla)")]
    public void ShowInstant()
    {
        EnsureInitialized();

        if (_buildRoutine != null)
        {
            StopCoroutine(_buildRoutine);
            _buildRoutine = null;
        }

        CleanupWorker();
        SetMachineVisualsVisible(true);
        machineVisualRoot.localScale = _originalScale;
    }

    /// <summary>
    /// Oyuncu mağazadan yeni satın aldığında çağrılır: BuilderWorker çıkar -> Çekiç animasyonunu oynatır -> Toz bulutuyla makine gelir.
    /// </summary>
    [ContextMenu("Test: Kurulum Animasyonunu Oynat")]
    public void PlayBuildAnimation()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning("[MachineBuildSequence] Kurulum testini görmek için önce Play moduna geçmelisin.");
            return;
        }

        EnsureInitialized();

        if (!gameObject.activeInHierarchy)
            gameObject.SetActive(true);

        if (_buildRoutine != null)
            StopCoroutine(_buildRoutine);

        _buildRoutine = StartCoroutine(BuildSequenceRoutine());
    }

    private IEnumerator BuildSequenceRoutine()
    {
        // 1. Makineyi gizle
        SetMachineVisualsVisible(false);

        // 2. Worker objesini çıkar ve çalışmasını bekle
        GameObject activeWorker = PrepareWorkerInstance();

        if (activeWorker != null)
        {
            if (activeWorker.TryGetComponent<BuilderWorker>(out var workerScript))
            {
                bool finished = false;
                workerScript.StartWorking(hammerLoopCount, () => finished = true);
                yield return new WaitUntil(() => finished);
            }
            else
            {
                yield return new WaitForSeconds(0.8f);
            }
        }
        else
        {
            yield return new WaitForSeconds(0.4f);
        }

        // 3. Worker'ı gizle/yok et ve büyük toz bulutunu patlat
        CleanupWorker();

        if (spawnDustCloudPS != null) spawnDustCloudPS.Play();
        if (buildCompleteAudio != null) buildCompleteAudio.Play();

        // 4. Makineyi toz bulutunun içinden Pop-Up / Squish efektiyle çıkar
        SetMachineVisualsVisible(true);
        float popElapsed = 0f;
        while (popElapsed < popDuration)
        {
            popElapsed += Time.deltaTime;
            float t = Mathf.Clamp01(popElapsed / Mathf.Max(0.01f, popDuration));

            float scaleMult;
            if (t < 0.65f)
            {
                float upT = t / 0.65f;
                scaleMult = Mathf.Lerp(0.15f, popOvershootScale, Mathf.Sin(upT * Mathf.PI * 0.5f));
            }
            else
            {
                float settleT = (t - 0.65f) / 0.35f;
                scaleMult = Mathf.Lerp(popOvershootScale, 1f, settleT);
            }

            machineVisualRoot.localScale = _originalScale * scaleMult;
            yield return null;
        }

        machineVisualRoot.localScale = _originalScale;
        _buildRoutine = null;
    }

    private GameObject PrepareWorkerInstance()
    {
        if (workerObjectOrPrefab == null) return null;

        Vector3 spawnPos = workerSpawnPoint != null ? workerSpawnPoint.position : transform.position;

        if (workerObjectOrPrefab.scene.IsValid())
        {
            if (workerSpawnPoint != null)
                workerObjectOrPrefab.transform.position = spawnPos;

            workerObjectOrPrefab.SetActive(true);
            return workerObjectOrPrefab;
        }

        if (_spawnedRuntimeWorker != null)
            Destroy(_spawnedRuntimeWorker);

        _spawnedRuntimeWorker = Instantiate(workerObjectOrPrefab, spawnPos, Quaternion.identity);
        return _spawnedRuntimeWorker;
    }

    private void CleanupWorker()
    {
        if (workerObjectOrPrefab != null && workerObjectOrPrefab.scene.IsValid())
        {
            if (workerObjectOrPrefab.TryGetComponent<BuilderWorker>(out var workerScript))
                workerScript.StopWorking();

            workerObjectOrPrefab.SetActive(false);
        }

        if (_spawnedRuntimeWorker != null)
        {
            Destroy(_spawnedRuntimeWorker);
            _spawnedRuntimeWorker = null;
        }
    }

    private void SetMachineVisualsVisible(bool visible)
    {
        if (machineRenderers == null) return;

        for (int i = 0; i < machineRenderers.Length; i++)
        {
            SpriteRenderer sr = machineRenderers[i];
            if (sr == null) continue;

            if (workerObjectOrPrefab != null && workerObjectOrPrefab.scene.IsValid() &&
                (sr.gameObject == workerObjectOrPrefab || sr.transform.IsChildOf(workerObjectOrPrefab.transform)))
            {
                continue;
            }

            sr.enabled = visible;
        }
    }
}