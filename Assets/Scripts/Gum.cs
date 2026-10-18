using System.Collections;
using UnityEngine;

public class Gum : MonoBehaviour
{
    [Header("Görsel / Efekt")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private float rotationSpeed = 360f;

    [Header("Kirlilik Değerleri")]
    [SerializeField] private float splashRadius = 1.2f;
    [SerializeField] private float addedDirtiness = 15f;

    [Header("Yere Yapışma & Yayılma Efekti")]
    [SerializeField] private float splatDuration = 0.8f;      // Yerde ne kadar süre kalsın?
    [SerializeField] private Vector3 squishScale = new Vector3(1.8f, 0.4f, 1f); // Yayılınca alacağı basık şekil

    private Vector3 _startPos;
    private Vector3 _targetPos;
    private float _flightDuration = 0.5f;
    private float _elapsed = 0f;
    private float _arcHeight = 1.2f;
    private bool _isFlying = false;
    private bool _hasLanded = false;

    private void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
    }

    public void Launch(Vector3 start, Vector3 target, float duration, float dirtinessBonus)
    {
        _startPos = start;
        _targetPos = target;
        _flightDuration = Mathf.Max(0.15f, duration);
        addedDirtiness = dirtinessBonus;
        transform.position = start;
        _elapsed = 0f;
        _isFlying = true;
        _hasLanded = false;
    }

    private void Update()
    {
        if (!_isFlying || _hasLanded) return;

        _elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(_elapsed / _flightDuration);

        // Parabolik kavisli uçuş
        Vector3 currentPos = Vector3.Lerp(_startPos, _targetPos, t);
        currentPos.y += Mathf.Sin(t * Mathf.PI) * _arcHeight;
        transform.position = currentPos;

        // Havada dönüş
        transform.Rotate(0f, 0f, rotationSpeed * Time.deltaTime);

        if (t >= 1f)
        {
            OnLand();
        }
    }

    private void OnLand()
    {
        _isFlying = false;
        _hasLanded = true;
        transform.position = _targetPos;
        transform.rotation = Quaternion.identity; // Yere tam düz otursun

        // Etraftaki çamaşırları kirlet
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, splashRadius);
        foreach (var hit in hits)
        {
            if (hit.TryGetComponent<LaundryBomb>(out LaundryBomb laundry))
            {
                ApplyDirtinessToLaundry(laundry, addedDirtiness);
            }
        }

        // Doğrudan silmek yerine yayılma ve erime efektini başlat
        StartCoroutine(SplatAndFadeRoutine());
    }

    private IEnumerator SplatAndFadeRoutine()
    {
        Vector3 initialScale = transform.localScale;
        Vector3 targetScale = Vector3.Scale(initialScale, squishScale);

        // 1. Aşama: Şak diye yere yayılma (Squish)
        float squishTime = 0.08f;
        float elapsedSquish = 0f;

        while (elapsedSquish < squishTime)
        {
            elapsedSquish += Time.deltaTime;
            float t = elapsedSquish / squishTime;
            transform.localScale = Vector3.Lerp(initialScale, targetScale, t);
            yield return null;
        }

        transform.localScale = targetScale;

        // 2. Aşama: Yerde bir süre leke gibi kalsın ve yavaşça solarak yok olsun (Fade Out)
        float fadeTime = splatDuration;
        float elapsedFade = 0f;
        Color startColor = spriteRenderer != null ? spriteRenderer.color : Color.white;

        while (elapsedFade < fadeTime)
        {
            elapsedFade += Time.deltaTime;
            float t = elapsedFade / fadeTime;

            if (spriteRenderer != null)
            {
                Color c = startColor;
                c.a = Mathf.Lerp(startColor.a, 0f, t);
                spriteRenderer.color = c;
            }

            yield return null;
        }

        Destroy(gameObject);
    }

    private void ApplyDirtinessToLaundry(LaundryBomb laundry, float amount)
    {
        var field = typeof(LaundryBomb).GetField("currentDirtiness", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                 ?? typeof(LaundryBomb).GetField("dirtiness", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

        if (field != null)
        {
            float current = (float)field.GetValue(laundry);
            field.SetValue(laundry, current + amount);
        }
        else
        {
            var method = typeof(LaundryBomb).GetMethod("ApplyPoopStain") 
                      ?? typeof(LaundryBomb).GetMethod("AddDirt")
                      ?? typeof(LaundryBomb).GetMethod("IncreaseDirtiness");

            if (method != null)
            {
                var parameters = method.GetParameters();
                if (parameters.Length == 1 && parameters[0].ParameterType == typeof(float))
                {
                    method.Invoke(laundry, new object[] { amount });
                }
                else
                {
                    method.Invoke(laundry, null);
                }
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(transform.position, splashRadius);
    }
}