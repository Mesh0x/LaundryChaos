using TMPro;
using UnityEngine;

public class FloatingText : MonoBehaviour
{
    [Header("Doğrudan Referans (Boşsa Otomatik Bulur)")]
    [SerializeField] private TMP_Text tmpText;

    [SerializeField] private float moveSpeed = 1.5f;
    [SerializeField] private float duration = 1.5f;
    
    private float _timer = 0f;
    private Color _startColor;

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
        ResolveTextComponent();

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
        _timer += Time.deltaTime;
        float progress = _timer / duration;

        if (progress >= 1f)
        {
            Destroy(gameObject);
            return;
        }

        transform.position += Vector3.up * (moveSpeed * Time.deltaTime);

        if (tmpText != null)
        {
            Color newColor = _startColor;
            newColor.a = Mathf.Lerp(_startColor.a, 0f, progress);
            tmpText.color = newColor;
        }
    }
}