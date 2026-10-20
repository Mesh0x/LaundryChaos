using System.Collections;
using UnityEngine;

public class GoldenLaundryItem : MonoBehaviour
{
    [Header("Görsel & Parıltı")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Color goldenGlowColor = new Color(1f, 0.85f, 0.2f, 1f);
    [SerializeField] private GameObject sparkleVfxPrefab;

    [Header("Havada Uçuş & Süzülme")]
    [SerializeField] private float flyDuration = 0.8f;
    [SerializeField] private float arcHeight = 2.0f;

    private bool _isCollected = false;
    private Vector3 _startPos;
    private Vector3 _targetPos;

    // Botların bunu almasını engelleyen bayrak
    public bool IsBotIgnored => true;

    private void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        // Tıklamayı algılamak için BoxCollider2D şart
        if (GetComponent<Collider2D>() == null)
        {
            BoxCollider2D col = gameObject.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
        }
    }

    public void Launch(Vector3 start, Vector3 target)
    {
        _startPos = start;
        _targetPos = target;
        StartCoroutine(ParabolicFlyRoutine());
    }

    private IEnumerator ParabolicFlyRoutine()
    {
        float elapsed = 0f;
        while (elapsed < flyDuration)
        {
            if (_isCollected) yield break;

            elapsed += Time.deltaTime;
            float t = elapsed / flyDuration;

            // Parabolik yay (Arc)
            Vector3 currentPos = Vector3.Lerp(_startPos, _targetPos, t);
            currentPos.y += Mathf.Sin(t * Mathf.PI) * arcHeight;

            transform.position = currentPos;
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * Mathf.PI * 4f) * 20f);

            yield return null;
        }

        transform.position = _targetPos;
        transform.rotation = Quaternion.identity;

        // Yere inince hafif nabız gibi parıldama efekti
        StartCoroutine(PulseRoutine());
    }

    private IEnumerator PulseRoutine()
    {
        Vector3 baseScale = transform.localScale;
        while (!_isCollected)
        {
            float wave = (Mathf.Sin(Time.time * 6f) + 1f) * 0.5f;
            transform.localScale = Vector3.Lerp(baseScale, baseScale * 1.25f, wave);
            yield return null;
        }
    }

    private void OnMouseDown()
    {
        if (_isCollected) return;
        CollectGoldenLaundry();
    }

    public void CollectGoldenLaundry()
    {
        if (_isCollected) return;
        _isCollected = true;

        if (sparkleVfxPrefab != null)
        {
            Instantiate(sparkleVfxPrefab, transform.position, Quaternion.identity);
        }

        // Frenzy modunu başlat
        if (GoldenLaundryManager.Instance != null)
        {
            GoldenLaundryManager.Instance.TriggerFrenzy();
        }

        // Ekstra direkt nakit ve XP ödülü patlat
        if (GameManager.Instance != null)
        {
            GameManager.Instance.AddCashOnly(250);
        }

        Destroy(gameObject);
    }
}