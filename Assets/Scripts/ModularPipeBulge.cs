using System.Collections;
using UnityEngine;

public class ModularPipeBulge : MonoBehaviour
{
    public enum BulgeAxis { Vertical, Horizontal }

    [Header("Boru Parçaları")]
    [Tooltip("Eğer boru tek parçaysa sadece o parçayı ekle. Eklemeli/kıvrımlı boruysa parçaları akış sırasıyla buraya sürükle.")]
    [SerializeField] private Transform[] pipeSegments;

    [Header("Şişme (Bulge) Ayarları")]
    [Tooltip("Boru yatay mı uzanıyor dikey mi? (Yatay boru yukarı-aşağı şişer, dikey boru sağa-sola şişer)")]
    [SerializeField] private BulgeAxis expandDirection = BulgeAxis.Vertical;
    [SerializeField] private float bulgeMultiplier = 1.35f; // Ne kadar genişleyecek?
    [SerializeField] private float travelDuration = 0.35f;  // Dalgasının baştan sona geçiş süresi

    private Vector3[] _originalScales;

    private void Awake()
    {
        // Eğer diziye elle bir şey atılmadıysa objenin kendi transform'unu al
        if (pipeSegments == null || pipeSegments.Length == 0)
        {
            pipeSegments = new Transform[] { transform };
        }

        _originalScales = new Vector3[pipeSegments.Length];
        for (int i = 0; i < pipeSegments.Length; i++)
        {
            if (pipeSegments[i] != null)
                _originalScales[i] = pipeSegments[i].localScale;
        }
    }

    /// <summary>
    /// Borudan bir şey aktığında çağır: Baştan sona çizgi film gibi şişme dalgası geçer
    /// </summary>
    public void TriggerBulge()
    {
        StopAllCoroutines();
        StartCoroutine(BulgeWaveRoutine());
    }

    private IEnumerator BulgeWaveRoutine()
    {
        float timePerSegment = travelDuration / Mathf.Max(1, pipeSegments.Length);

        for (int i = 0; i < pipeSegments.Length; i++)
        {
            Transform segment = pipeSegments[i];
            if (segment != null)
            {
                StartCoroutine(AnimateSingleSegment(segment, _originalScales[i], timePerSegment * 1.6f));
            }
            yield return new WaitForSeconds(timePerSegment);
        }
    }

    private IEnumerator AnimateSingleSegment(Transform target, Vector3 originalScale, float duration)
    {
        Vector3 peakScale = originalScale;

        // Borunun duruşuna göre doğru ekseni şişir
        if (expandDirection == BulgeAxis.Vertical)
        {
            peakScale.y = originalScale.y * bulgeMultiplier;
            peakScale.x = originalScale.x * 1.05f; // Minik bir boyuna çekme
        }
        else
        {
            peakScale.x = originalScale.x * bulgeMultiplier;
            peakScale.y = originalScale.y * 1.05f;
        }

        float half = duration * 0.5f;
        float elapsed = 0f;

        // 1. Şişme
        while (elapsed < half)
        {
            elapsed += Time.deltaTime;
            target.localScale = Vector3.Lerp(originalScale, peakScale, elapsed / half);
            yield return null;
        }

        // 2. İnme / Normale dönüş
        elapsed = 0f;
        while (elapsed < half)
        {
            elapsed += Time.deltaTime;
            target.localScale = Vector3.Lerp(peakScale, originalScale, elapsed / half);
            yield return null;
        }

        target.localScale = originalScale;
    }
}