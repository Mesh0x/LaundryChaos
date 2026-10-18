using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class GumThrower : MonoBehaviour
{
    [Header("Sprite Animasyon Ayarları")]
    [Tooltip("Animasyon karelerini sırayla buraya sürükle.")]
    [SerializeField] private Sprite[] animationFrames;
    [SerializeField] private float frameRate = 8f; // Piksel art için taban kare hızı
    [SerializeField] private bool loop = true;

    [Header("Sakız Fırlatma Ayarları")]
    [Tooltip("Animasyonun kaçıncı karesinde sakız fırlatılsın? (0'dan başlar)")]
    [SerializeField] private int throwFrameIndex = 3;
    [SerializeField] private GameObject gumPrefab;
    [SerializeField] private Transform mouthPoint; // Sakızın çıkış noktası (boşsa transform kullanılır)

    [Header("Hedef Zemin Alanı (Fırlatma Koordinatları)")]
    [SerializeField] private float minDropX = -3f;
    [SerializeField] private float maxDropX = 3f;
    [SerializeField] private float minDropY = -4f;
    [SerializeField] private float maxDropY = -1.5f;

    [Header("Mermi Değerleri")]
    [SerializeField] private float baseDirtiness = 20f;
    [SerializeField] private float flightTime = 0.55f;

    private SpriteRenderer _spriteRenderer;
    private int _currentFrame = 0;
    private float _frameTimer = 0f;
    private bool _hasThrownThisCycle = false;

    private void Awake()
    {
        _spriteRenderer = GetComponent<SpriteRenderer>();
        if (_spriteRenderer == null) _spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
        if (mouthPoint == null) mouthPoint = transform;
    }

    private void OnEnable()
    {
        _currentFrame = 0;
        _frameTimer = 0f;
        _hasThrownThisCycle = false;
    }

    private void Update()
    {
        if (animationFrames == null || animationFrames.Length == 0) return;

        // GumFrequency bonusu arttıkça animasyon karesi ve sakız atma sıklığı hızlanır
        float speedBonus = 0f;
        if (SkillTreeManager.Instance != null)
        {
            speedBonus = SkillTreeManager.Instance.GetTotalEffectValue(SkillData.SkillEffectType.GumFrequency);
        }

        float effectiveFps = frameRate * (1f + Mathf.Max(0f, speedBonus));
        float frameInterval = 1f / Mathf.Max(1f, effectiveFps);

        _frameTimer += Time.deltaTime;

        if (_frameTimer >= frameInterval)
        {
            _frameTimer -= frameInterval;
            _currentFrame++;

            // Animasyon sonuna gelindiğinde başa dön
            if (_currentFrame >= animationFrames.Length)
            {
                if (loop)
                {
                    _currentFrame = 0;
                    _hasThrownThisCycle = false;
                }
                else
                {
                    _currentFrame = animationFrames.Length - 1;
                    return;
                }
            }

            // Sprite görselini güncelle
            if (animationFrames[_currentFrame] != null)
            {
                _spriteRenderer.sprite = animationFrames[_currentFrame];
            }

            // Belirlenen kareye gelindiğinde sakızı tam zamanında fırlat
            if (_currentFrame == throwFrameIndex && !_hasThrownThisCycle)
            {
                _hasThrownThisCycle = true;
                ThrowGum();
            }
        }
    }

    public void ThrowGum()
    {
        if (gumPrefab == null) return;

        float targetX = Random.Range(minDropX, maxDropX);
        float targetY = Random.Range(minDropY, maxDropY);
        Vector3 targetLandingPos = new Vector3(targetX, targetY, 0f);

        Vector3 spawnPos = mouthPoint != null ? mouthPoint.position : transform.position;
        GameObject gumObj = Instantiate(gumPrefab, spawnPos, Quaternion.identity);

        if (gumObj.TryGetComponent<Gum>(out Gum proj))
        {
            float finalDirtiness = baseDirtiness;

            // GumPotency skill bonusunu doğrudan taban kirliliğe ekle
            if (SkillTreeManager.Instance != null)
            {
                float potencyBonus = SkillTreeManager.Instance.GetTotalEffectValue(SkillData.SkillEffectType.GumPotency);
                finalDirtiness += potencyBonus;
            }

            proj.Launch(spawnPos, targetLandingPos, flightTime, finalDirtiness);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.magenta;
        Vector3 center = new Vector3((minDropX + maxDropX) * 0.5f, (minDropY + maxDropY) * 0.5f, 0f);
        Vector3 size = new Vector3(Mathf.Abs(maxDropX - minDropX), Mathf.Abs(maxDropY - minDropY), 0.1f);
        Gizmos.DrawWireCube(center, size);
    }
}