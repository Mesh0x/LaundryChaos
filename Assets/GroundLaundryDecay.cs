using System.Collections;
using UnityEngine;

public class GroundLaundryDecay : MonoBehaviour
{
    [Tooltip("Yerde toplanmadan durabileceği maksimum süre (saniye)")]
    [SerializeField] private float waitDuration = 3f;

    [Tooltip("Yok olurken kaybolma/solma süresi")]
    [SerializeField] private float fadeDuration = 0.8f;

    private SpriteRenderer _sr;
    private Collider2D _col;
    private bool _isDecaying = false;

    private void Awake()
    {
        _sr = GetComponent<SpriteRenderer>();
        _col = GetComponent<Collider2D>();
    }

    /// <summary>
    /// Çamaşır fırlatılıp hedeflenen yere indiği karede çağrılır
    /// </summary>
    public void StartDecayTimer()
    {
        StartCoroutine(DecayRoutine());
    }

    private IEnumerator DecayRoutine()
    {
        // 3 saniye yerde bekle
        yield return new WaitForSeconds(waitDuration);

        _isDecaying = true;

        // Toplanamasın diye temasını kapat
        if (_col != null) _col.enabled = false;

        // Yavaşça solma (Fade Out)
        float elapsed = 0f;
        Color initialColor = _sr != null ? _sr.color : Color.white;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            if (_sr != null)
            {
                float alpha = Mathf.Lerp(1f, 0f, elapsed / fadeDuration);
                _sr.color = new Color(initialColor.r, initialColor.g, initialColor.b, alpha);
            }
            yield return null;
        }

        // GameManager'daki yerdeki çamaşır limit sayacını düşür
        if (GameManager.Instance != null)
        {
            GameManager.Instance.DecreaseGroundLaundry();
        }

        Destroy(gameObject);
    }

    // Eğer oyuncu veya sepet çamaşırı toplarsa bu rutini durdurmak için
    public void CancelDecay()
    {
        StopAllCoroutines();
    }
}