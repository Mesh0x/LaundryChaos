using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CrowDropping : MonoBehaviour
{
    [Header("Düşüş Ayarları")]
    [SerializeField] private float fallSpeed = 8.5f;

    [Header("Kirlilik & Alan Ayarları")]
    [SerializeField] private float splashRadius = 3.0f;
    [SerializeField] private float baseDirtinessPower = 3.0f;
    [SerializeField] private LayerMask laundryLayer; // Çamaşırların layer'ını Inspector'dan seç

    [Header("Yerde Kalma Ayarları")]
    [SerializeField] private float groundStayDuration = 5.0f;
    [SerializeField] private float fadeDuration = 0.8f;

    [Header("Görsel Efektler")]
    [SerializeField] private Vector3 splatScale = new Vector3(1.35f, 0.7f, 1f);
    [SerializeField] private GameObject splashParticlePrefab;
    [SerializeField] private float impactBounceDuration = 0.12f;

    private float _targetGroundY;
    private bool _hasLanded;
    private SpriteRenderer _sr;

    private readonly HashSet<LaundryBomb> _affectedLaundries = new HashSet<LaundryBomb>();
    private readonly Collider2D[] _hitBuffer = new Collider2D[20]; // Sahne taraması yerine sabit tampon

    private void Awake()
    {
        _sr = GetComponent<SpriteRenderer>();
        if (splashRadius < 2.5f) splashRadius = 3.0f;
        if (baseDirtinessPower < 2.0f) baseDirtinessPower = 3.0f;
    }

    public void Initialize(float groundY)
    {
        _targetGroundY = groundY;
        _hasLanded = false;
        _affectedLaundries.Clear();
    }

    private void Update()
    {
        if (_hasLanded) return;

        transform.position += Vector3.down * (fallSpeed * Time.deltaTime);

        if (transform.position.y <= _targetGroundY)
        {
            Vector3 finalPosition = transform.position;
            finalPosition.y = _targetGroundY;
            transform.position = finalPosition;

            _hasLanded = true;
            StartCoroutine(GroundSplatAndDecayRoutine());
        }
    }

    private IEnumerator GroundSplatAndDecayRoutine()
    {
        if (splashParticlePrefab != null)
        {
            Instantiate(splashParticlePrefab, transform.position, Quaternion.identity);
        }

        Vector3 baseScale = transform.localScale;
        Vector3 impactScale = new Vector3(baseScale.x * 1.6f, baseScale.y * 0.4f, baseScale.z);
        Vector3 finalSplatScale = Vector3.Scale(baseScale, splatScale);

        float bounceElapsed = 0f;
        while (bounceElapsed < impactBounceDuration)
        {
            bounceElapsed += Time.deltaTime;
            float t = impactBounceDuration > 0f ? bounceElapsed / impactBounceDuration : 1f;
            transform.localScale = Vector3.Lerp(impactScale, finalSplatScale, t);
            yield return null;
        }

        transform.localScale = finalSplatScale;

        // İlk vuruş anında etraftakileri kirlet
        CheckAndInfectNearbyLaundry();

        float timer = 0f;
        const float checkInterval = 0.4f; // 0.2s yerine 0.4s yeterli
        float nextCheck = 0f;

        while (timer < groundStayDuration)
        {
            timer += Time.deltaTime;
            if (timer >= nextCheck)
            {
                nextCheck = timer + checkInterval;
                CheckAndInfectNearbyLaundry();
            }
            yield return null;
        }

        float elapsed = 0f;
        Color initialColor = _sr != null ? _sr.color : Color.white;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            if (_sr != null)
            {
                float fadeProgress = fadeDuration > 0f ? elapsed / fadeDuration : 1f;
                float alpha = Mathf.Lerp(initialColor.a, 0f, fadeProgress);
                _sr.color = new Color(initialColor.r, initialColor.g, initialColor.b, alpha);
            }
            yield return null;
        }

        Destroy(gameObject);
    }

    private void CheckAndInfectNearbyLaundry()
    {
        float bonusPotency = SkillTreeManager.Instance != null
            ? SkillTreeManager.Instance.GetTotalEffectValue(SkillData.SkillEffectType.CrowPoopPotency)
            : 0f;

        float finalDirtToAdd = baseDirtinessPower + bonusPotency;

        // TÜM SAHNEYİ TARAMAK YERİNE SADECE ALANDAKİ COLLIDER'LARI AL
        int hitCount = Physics2D.OverlapCircleNonAlloc(transform.position, splashRadius, _hitBuffer, laundryLayer);

        for (int i = 0; i < hitCount; i++)
        {
            Collider2D col = _hitBuffer[i];
            if (col == null) continue;

            if (col.TryGetComponent<LaundryBomb>(out var bomb))
            {
                if (_affectedLaundries.Contains(bomb)) continue;

                bomb.ApplyExternalDirtiness(finalDirtToAdd);
                _affectedLaundries.Add(bomb);
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, splashRadius);
    }
}