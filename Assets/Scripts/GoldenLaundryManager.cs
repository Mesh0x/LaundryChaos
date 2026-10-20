using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GoldenLaundryManager : MonoBehaviour
{
    public static GoldenLaundryManager Instance { get; private set; }

    [Header("Test & Spawn Ayarları")]
    [Tooltip("Fırlatılacak Altın Çamaşır Prefab'ı")]
    [SerializeField] private GameObject goldenLaundryPrefab;
    [SerializeField] private float dropMinX = -2.5f;
    [SerializeField] private float dropMaxX = 2.5f;
    [SerializeField] private float dropMinY = -3.5f;
    [SerializeField] private float dropMaxY = -1.5f;
    [SerializeField] private float spawnHeightY = 4.5f;

    [Header("Global Altın Çamaşır İzin Sistemi")]
    [Tooltip("İki altın çamaşır arasında geçmesi gereken minimum küresel süre (saniye)")]
    [SerializeField] private float globalGoldenCooldown = 50f;
    [Tooltip("Skill yokken taban şans (%0.8)")]
    [SerializeField] private float baseGoldenChance = 0.008f;

    [Header("Frenzy Taban Ayarları")]
    [Tooltip("Skill yokken taban Frenzy süresi (saniye)")]
    [SerializeField] private float baseFrenzyDuration = 8f;
    [SerializeField] private float frenzyCashMultiplier = 3f;
    [SerializeField] private float frenzyThrowSpeedMultiplier = 2.5f;

    [Header("UI Geri Bildirimi")]
    [SerializeField] private GameObject frenzyBannerPanel;
    [SerializeField] private TextMeshProUGUI frenzyTimerText;
    [Tooltip("Fill Method: Vertical, Fill Origin: Bottom ayarlanmış Image")]
    [SerializeField] private Image frenzyFillBar;

  [Header("Frenzy Esnasında Saçılan Nakit (Cash Fountain)")]
    [Tooltip("Bar azalırken fırlatılacak UI Image para prefab'ı")]
    [SerializeField] private GameObject cashParticlePrefab;
    [Tooltip("Ekranda saçılan paranın net piksel boyutu")]
    [SerializeField] private Vector2 cashDisplaySize = new Vector2(65f, 65f); // Rahatça görünen dolgun boyut
    [Tooltip("Kaç saniyede bir nakit fırlatılsın?")]
    [SerializeField] private float cashSpawnInterval = 0.25f;
    [Tooltip("Her nakit fırlatıldığında kasaya eklenecek para miktarı")]
    [SerializeField] private int cashRewardPerTick = 15;
    [Tooltip("Nakit fırlatma çıkış noktası (Boşsa fill barın eriyen çizgisi baz alınır)")]
    [SerializeField] private Transform cashSpawnPoint;

    [Header("Ses Efektleri")]
    [SerializeField] private AudioClip goldenPickupSfx;
    [SerializeField] private AudioClip cashTickSfx;

    public bool IsFrenzyActive { get; private set; } = false;
    public float FrenzyCashMultiplier => IsFrenzyActive ? frenzyCashMultiplier : 1f;
    public float FrenzyThrowSpeedMultiplier => IsFrenzyActive ? frenzyThrowSpeedMultiplier : 1f;

    public static event Action OnFrenzyStarted;
    public static event Action OnFrenzyEnded;

    private float _totalDuration = 8f;
    private float _remainingTime = 0f;
    private float _globalCooldownTimer = 0f;
    private Coroutine _frenzyCoroutine;

   private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }

        if (frenzyBannerPanel != null) frenzyBannerPanel.SetActive(false);

        // KOD ZORLAMASINI KALDIRDIK:
        // Artık Inspector'dan Horizontal yaptığında kod bunu ezmez.
        if (frenzyFillBar != null)
        {
            frenzyFillBar.type = Image.Type.Filled;
            frenzyFillBar.fillMethod = Image.FillMethod.Horizontal;
            frenzyFillBar.fillOrigin = (int)Image.OriginHorizontal.Left; // Sağdan sola doğru erir
        }
    }
    private void Update()
    {
        _globalCooldownTimer += Time.deltaTime;

        // G TUŞU: Test amaçlı anında altın tişört fırlat
        if (Input.GetKeyDown(KeyCode.G))
        {
            SpawnGoldenLaundryDirect();
        }
    }

    public bool TryRequestGoldenDrop()
    {
        if (_globalCooldownTimer < globalGoldenCooldown) return false;
        if (IsFrenzyActive) return false;

        float bonusChance = 0f;
        if (SkillTreeManager.Instance != null)
        {
            bonusChance = SkillTreeManager.Instance.GetTotalEffectValue(SkillData.SkillEffectType.GoldenLaundryChance);
        }

        float finalChance = Mathf.Min(baseGoldenChance + bonusChance, 0.04f);

        if (UnityEngine.Random.value <= finalChance)
        {
            _globalCooldownTimer = 0f;
            return true;
        }

        return false;
    }

    public void SpawnGoldenLaundryDirect()
    {
        if (goldenLaundryPrefab == null)
        {
            Debug.Log("<color=red>[GoldenLaundryManager]</color> Golden Laundry Prefab atanmamış!");
            return;
        }

        float targetX = UnityEngine.Random.Range(dropMinX, dropMaxX);
        float targetY = UnityEngine.Random.Range(dropMinY, dropMaxY);
        Vector3 targetPos = new Vector3(targetX, targetY, 0f);
        Vector3 spawnPos = new Vector3(targetX, spawnHeightY, 0f);

        GameObject goldObj = Instantiate(goldenLaundryPrefab, spawnPos, Quaternion.identity);

        if (EnvironmentVisibilityController.Instance != null)
        {
            EnvironmentVisibilityController.Instance.HideNewObjectRenderer(goldObj);
        }

        if (goldObj.TryGetComponent<GoldenLaundryItem>(out GoldenLaundryItem goldItem))
        {
            goldItem.Launch(spawnPos, targetPos);
        }
    }

    public void TriggerFrenzy()
    {
        if (goldenPickupSfx != null && Camera.main != null)
        {
            AudioSource.PlayClipAtPoint(goldenPickupSfx, Camera.main.transform.position);
        }

        float bonusDuration = 0f;
        if (SkillTreeManager.Instance != null)
        {
            bonusDuration = SkillTreeManager.Instance.GetTotalEffectValue(SkillData.SkillEffectType.GoldenLaundryDuration);
        }

        _totalDuration = bonusDuration > 0f ? bonusDuration : baseFrenzyDuration;

        if (_frenzyCoroutine != null)
        {
            StopCoroutine(_frenzyCoroutine);
        }

        _frenzyCoroutine = StartCoroutine(FrenzyRoutine());
    }

    private IEnumerator FrenzyRoutine()
    {
        IsFrenzyActive = true;
        _remainingTime = _totalDuration;

        if (frenzyBannerPanel != null) frenzyBannerPanel.SetActive(true);

        OnFrenzyStarted?.Invoke();

        float cashTimer = 0f;

        while (_remainingTime > 0f)
        {
            _remainingTime -= Time.deltaTime;
            cashTimer += Time.deltaTime;

            // Yukarıdan aşağıya doğru eriyen bar (1.0 -> 0.0)
            float fillRatio = Mathf.Clamp01(_remainingTime / _totalDuration);
            if (frenzyFillBar != null)
            {
                frenzyFillBar.fillAmount = fillRatio;
            }

            if (frenzyTimerText != null)
            {
                frenzyTimerText.text = $"FRENZY! {_remainingTime:F1}s";
            }

            // Bar azalırken düzenli aralıklarla Nakit Saçma
            if (cashTimer >= cashSpawnInterval)
            {
                cashTimer = 0f;
                SpawnBurstCashReward();
            }

            yield return null;
        }

        IsFrenzyActive = false;
        if (frenzyFillBar != null) frenzyFillBar.fillAmount = 0f;
        if (frenzyBannerPanel != null) frenzyBannerPanel.SetActive(false);

        OnFrenzyEnded?.Invoke();
        _frenzyCoroutine = null;
    }

    
 private void SpawnBurstCashReward()
    {
        // 1. Kasaya Nakit Ekle
        if (GameManager.Instance != null)
        {
            GameManager.Instance.AddCashOnly(cashRewardPerTick);
        }

        // 2. Ses Çal
        if (cashTickSfx != null && Camera.main != null)
        {
            AudioSource.PlayClipAtPoint(cashTickSfx, Camera.main.transform.position, 0.6f);
        }

        if (cashParticlePrefab == null || frenzyFillBar == null) return;

        // 3. Ana Canvas'ı bul
        Canvas rootCanvas = GetComponentInParent<Canvas>();
        if (rootCanvas == null && frenzyBannerPanel != null) rootCanvas = frenzyBannerPanel.GetComponentInParent<Canvas>();
        if (rootCanvas == null) rootCanvas = FindFirstObjectByType<Canvas>();

        RectTransform canvasRect = rootCanvas != null ? rootCanvas.transform as RectTransform : null;
        if (canvasRect == null) return;

        // 4. YATAY ERİYEN KENARIN DÜNYA KOORDİNATINI HESAPLA (Horizontal Sınır)
        RectTransform barRect = frenzyFillBar.rectTransform;
        Vector3[] corners = new Vector3[4];
        barRect.GetWorldCorners(corners);
        // corners[0] = Sol Alt, corners[1] = Sol Üst, corners[2] = Sağ Üst, corners[3] = Sağ Alt

        float currentFill = frenzyFillBar.fillAmount; // 1.0 (en sağ) -> 0.0 (en sol)

        // Sol kenardan sağ kenara doğru fill kadar ilerle
        Vector3 bottomEdgeAtFill = Vector3.Lerp(corners[0], corners[3], currentFill);
        Vector3 topEdgeAtFill = Vector3.Lerp(corners[1], corners[2], currentFill);

        // Eriyen dikey çizginin üzerinde rastgele bir Y noktası (çizginin boydan boya her yerinden fışkırsın)
        float randomT = UnityEngine.Random.Range(0.2f, 0.8f);
        Vector3 spawnWorldPos = Vector3.Lerp(bottomEdgeAtFill, topEdgeAtFill, randomT);

        // 5. Canvas Yerel Noktasına Çevir ve Üret
        Camera uiCamera = (rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay) ? null : rootCanvas.worldCamera;
        Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(uiCamera, spawnWorldPos);

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPoint, uiCamera, out Vector2 localCanvasPos))
        {
            GameObject spawnedCash = Instantiate(cashParticlePrefab, canvasRect);
            RectTransform cashRect = spawnedCash.GetComponent<RectTransform>();

            if (cashRect != null)
            {
                cashRect.anchoredPosition = localCanvasPos;
            }

            spawnedCash.transform.SetAsLastSibling();
            StartCoroutine(AnimateCashFling(spawnedCash, localCanvasPos));
        }
    }

    private IEnumerator AnimateCashFling(GameObject cashObj, Vector2 startLocalPos)
    {
        if (cashObj == null) yield break;

        RectTransform rect = cashObj.GetComponent<RectTransform>();
        CanvasGroup canvasGroup = cashObj.GetComponent<CanvasGroup>();
        if (canvasGroup == null && rect != null)
        {
            canvasGroup = cashObj.AddComponent<CanvasGroup>();
        }

        // Sağa ve sola yay çizerek fırlama
        float horizontalSpeed = UnityEngine.Random.Range(-260f, 260f);
        float verticalJumpForce = UnityEngine.Random.Range(160f, 280f);
        float gravity = 650f;

        float currentVelocityX = horizontalSpeed;
        float currentVelocityY = verticalJumpForce;

        float elapsed = 0f;
        float duration = 0.65f;
        float rotSpeed = UnityEngine.Random.Range(-240f, 240f);

        Vector2 currentPos = startLocalPos;

        while (elapsed < duration)
        {
            if (cashObj == null) yield break;

            elapsed += Time.deltaTime;
            float dt = Time.deltaTime;

            currentVelocityY -= gravity * dt;

            currentPos.x += currentVelocityX * dt;
            currentPos.y += currentVelocityY * dt;

            if (rect != null)
            {
                rect.anchoredPosition = currentPos;
            }

            cashObj.transform.Rotate(0f, 0f, rotSpeed * dt);

            if (elapsed > duration * 0.5f && canvasGroup != null)
            {
                float fadeT = (elapsed - (duration * 0.5f)) / (duration * 0.5f);
                canvasGroup.alpha = Mathf.Lerp(1f, 0f, fadeT);
            }

            yield return null;
        }

        Destroy(cashObj);
    }
}