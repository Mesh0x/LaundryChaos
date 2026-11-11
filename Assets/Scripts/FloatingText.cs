using TMPro;
using UnityEngine;

public class FloatingText : MonoBehaviour
{
    [Header("Doğrudan Referans (Boşsa Otomatik Bulur)")]
    [SerializeField] private TMP_Text tmpText;

    [SerializeField] private float moveSpeed = 1.5f;
    [SerializeField] private float duration = 1.5f;

    // TMP rengi her frame değiştirmek mesh'i her frame yeniden yazar, bu yüzden fade ~30 FPS'te güncellenir
    private const float FADE_UPDATE_INTERVAL = 0.033f;

    private float _timer = 0f;
    private float _fadeTimer = 0f;
    private Color _startColor;

    /// <summary>
    /// Havuzlu spawn (opsiyonel). Sadece world-space text için.
    /// Eski Instantiate + Setup kullanımı aynen çalışmaya devam eder, süre bitince Destroy edilir.
    /// </summary>
    public static FloatingText Spawn(GameObject prefab, Vector3 position, string text, Color color)
    {
        if (prefab == null) return null;

        bool usePool = LaundryPool.Instance != null;
        GameObject go = usePool
            ? LaundryPool.Instance.Spawn(prefab, position)
            : Object.Instantiate(prefab, position, Quaternion.identity);

        if (go == null) return null;

        FloatingText ft = go.GetComponent<FloatingText>();
        if (ft == null) return null;

        ft.Setup(text, color);
        return ft;
    }

    private void Awake()
    {
        ResolveTextComponent();
    }

    private void ResolveTextComponent()
    {
        if (tmpText == null)
        {
            tmpText = GetComponent<TMP_Text>();
            if (tmpText == null)
            {
                tmpText = GetComponentInChildren<TMP_Text>(true);
            }
        }

        if (tmpText != null)
        {
            _startColor = tmpText.color;
        }
    }

    public void Setup(string text, Color color)
    {
        // Havuzdan tekrar kullanılırsa sayaçlar sıfırlansın
        _timer = 0f;
        _fadeTimer = 0f;

        if (tmpText == null) ResolveTextComponent();

        if (tmpText != null)
        {
            tmpText.text = text;
            tmpText.color = color;
            _startColor = color;

            // Metni anında ekrana basmaya zorla
            tmpText.ForceMeshUpdate();
        }
        else
        {
            Debug.LogError($"[FloatingText] DİKKAT! '{gameObject.name}' üzerinde hiçbir TextMeshPro bileşeni bulunamadı! Prefab içine TMP_Text sürükle.");
        }
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        _timer += dt;
        float progress = _timer / duration;

        if (progress >= 1f)
        {
            Finish();
            return;
        }

        transform.position += Vector3.up * (moveSpeed * dt);

        if (tmpText != null)
        {
            _fadeTimer += dt;
            if (_fadeTimer >= FADE_UPDATE_INTERVAL)
            {
                _fadeTimer = 0f;

                Color newColor = _startColor;
                newColor.a = Mathf.Lerp(_startColor.a, 0f, progress);
                tmpText.color = newColor;
            }
        }
    }

    private void Finish()
    {
        // Havuzdan çıkan popup'lar Destroy edilmez, geri havuza girer
        if (LaundryPool.Instance != null && LaundryPool.Instance.IsPooled(gameObject))
        {
            LaundryPool.Instance.Despawn(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }
}