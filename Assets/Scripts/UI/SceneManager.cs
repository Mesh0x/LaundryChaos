using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SceneTransitionManager : MonoBehaviour
{
    public static SceneTransitionManager Instance { get; private set; }

    [Header("Geçiş Hızı")]
    [SerializeField] private float fadeDuration = 0.45f;

    [Header("Açılış Isınma Süresi (Warmup)")]
    [Tooltip("Siyah perdenin arkasında havuzun ve sahnenin oturması için tanınan minimum bekleme (saniye)")]
    [SerializeField] private float initialWarmupDelay = 1.2f;

    private CanvasGroup _fadeCanvasGroup;
    private bool _isTransitioning = false;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            BuildFadeCanvas();
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    private void Start()
    {
        // Oyun ilk açıldığında perdeyi hemen kaldırma, ısınmayı bekle
        if (_fadeCanvasGroup != null)
        {
            _fadeCanvasGroup.alpha = 1f;
            _fadeCanvasGroup.blocksRaycasts = true;
            StartCoroutine(InitialWarmupAndRevealRoutine());
        }
    }

    private IEnumerator InitialWarmupAndRevealRoutine()
    {
        // 1. Minimum ısınma payı (Kritik Awake/Start çağrıları geçsin)
        yield return new WaitForSeconds(initialWarmupDelay);

        // 2. LaundryPool aktif olarak prewarm yapıyorsa bitmesini bekle
        float safetyTimeout = 3.0f;
        float elapsed = 0f;
        while (elapsed < safetyTimeout)
        {
            // Sahneye ilk düşen nesnelerin oturması için frame beklemesi
            elapsed += Time.deltaTime;
            yield return null;
        }

        // 3. Sistem hazır olduğunda siyah perdeyi kaldır
        yield return StartCoroutine(FadeRoutine(0f));
    }

    public void LoadScene(string sceneName)
    {
        if (_isTransitioning) return;
        StartCoroutine(TransitionRoutine(sceneName));
    }

    public void LoadScene(int sceneBuildIndex)
    {
        if (_isTransitioning) return;
        StartCoroutine(TransitionRoutineIndex(sceneBuildIndex));
    }

    private IEnumerator TransitionRoutine(string sceneName)
    {
        _isTransitioning = true;

        // 1. Kararma (Fade Out)
        yield return StartCoroutine(FadeRoutine(1f));

        // 2. Asenkron sahne yükleme
        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(sceneName);
        while (!asyncLoad.isDone)
        {
            yield return null;
        }

        // Sahne mimarisi, pool ve botlar oturana kadar perde arkasında nefes al
        yield return new WaitForSeconds(0.6f);

        // 3. Açılma (Fade In)
        yield return StartCoroutine(FadeRoutine(0f));

        _isTransitioning = false;
    }

    private IEnumerator TransitionRoutineIndex(int sceneIndex)
    {
        _isTransitioning = true;

        yield return StartCoroutine(FadeRoutine(1f));

        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(sceneIndex);
        while (!asyncLoad.isDone)
        {
            yield return null;
        }

        yield return new WaitForSeconds(0.6f);

        yield return StartCoroutine(FadeRoutine(0f));

        _isTransitioning = false;
    }

    private IEnumerator FadeRoutine(float targetAlpha)
    {
        if (_fadeCanvasGroup == null) yield break;

        float startAlpha = _fadeCanvasGroup.alpha;
        float elapsed = 0f;

        _fadeCanvasGroup.blocksRaycasts = targetAlpha > 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime; // Time.timeScale'den bağımsız çalışsın
            _fadeCanvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, elapsed / fadeDuration);
            yield return null;
        }

        _fadeCanvasGroup.alpha = targetAlpha;
        _fadeCanvasGroup.blocksRaycasts = targetAlpha > 0.5f;
    }

    private void BuildFadeCanvas()
    {
        GameObject canvasObj = new GameObject("TransitionCanvas");
        canvasObj.transform.SetParent(transform);

        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 9999;

        canvasObj.AddComponent<CanvasScaler>();

        _fadeCanvasGroup = canvasObj.AddComponent<CanvasGroup>();
        _fadeCanvasGroup.alpha = 1f;
        _fadeCanvasGroup.blocksRaycasts = true;

        GameObject blackImageObj = new GameObject("BlackOverlay");
        blackImageObj.transform.SetParent(canvasObj.transform);

        Image img = blackImageObj.AddComponent<Image>();
        img.color = Color.black;

        RectTransform rt = blackImageObj.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}