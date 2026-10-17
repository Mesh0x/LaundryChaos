using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SceneTransitionManager : MonoBehaviour
{
    public static SceneTransitionManager Instance { get; private set; }

    [Header("Geçiş Hızı")]
    [SerializeField] private float fadeDuration = 0.35f;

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
        // Oyun açılır açılmaz siyah perdeyi yumuşakça kaldır
        if (_fadeCanvasGroup != null)
        {
            _fadeCanvasGroup.alpha = 1f;
            StartCoroutine(FadeRoutine(0f));
        }
    }

    /// <summary>
    /// Sahne geçişi için doğrudan çağır:
    /// SceneTransitionManager.Instance.LoadScene("OyunSahnesi");
    /// </summary>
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

        // 2. Arka planda asenkron yükleme
        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(sceneName);
        while (!asyncLoad.isDone)
        {
            yield return null;
        }

        // Sahne oturması için 1 frame bekleme
        yield return null;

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

        yield return null;

        yield return StartCoroutine(FadeRoutine(0f));

        _isTransitioning = false;
    }

    private IEnumerator FadeRoutine(float targetAlpha)
    {
        if (_fadeCanvasGroup == null) yield break;

        float startAlpha = _fadeCanvasGroup.alpha;
        float elapsed = 0f;

        // Geçiş esnasında arkadaki butonlara tıklanmasın
        _fadeCanvasGroup.blocksRaycasts = targetAlpha > 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            _fadeCanvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, elapsed / fadeDuration);
            yield return null;
        }

        _fadeCanvasGroup.alpha = targetAlpha;
        _fadeCanvasGroup.blocksRaycasts = targetAlpha > 0.5f;
    }

    // Canvas ve Siyah Image'ı kodla sıfırdan kurar, elle UI yapmana gerek kalmaz
    private void BuildFadeCanvas()
    {
        GameObject canvasObj = new GameObject("TransitionCanvas");
        canvasObj.transform.SetParent(transform);

        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 9999; // Her şeyin en önünde dursun

        canvasObj.AddComponent<CanvasScaler>();

        _fadeCanvasGroup = canvasObj.AddComponent<CanvasGroup>();
        _fadeCanvasGroup.alpha = 1f;
        _fadeCanvasGroup.blocksRaycasts = true;

        // Siyah perde görseli
        GameObject blackImageObj = new GameObject("BlackOverlay");
        blackImageObj.transform.SetParent(canvasObj.transform);

        Image img = blackImageObj.AddComponent<Image>();
        img.color = Color.black;

        // Tüm ekranı kaplat (Stretch/Fill)
        RectTransform rt = blackImageObj.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}