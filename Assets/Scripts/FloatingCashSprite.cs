using System.Collections;
using UnityEngine;

public class FloatingCashSprite : MonoBehaviour
{
    [Header("Patlama Ayarları")]
    [SerializeField] private float burstDuration = 0.35f;
    [SerializeField] private float burstSpeed = 3.5f;

    [Header("Hedefe Uçuş Ayarları")]
    [SerializeField] private float flyDuration = 0.55f;

    // Statik olmaktan çıkarıldı, artık sahne değişimlerinde UI yok olduğunda kilitlenmiyor
    private Transform _cachedTarget;
    private Camera _mainCamera;
    private int _storedCashValue = 0;

    /// <summary>
    /// cashReward: Bu uçan paranın hedefe vardığında ekleyeceği miktar
    /// </summary>
    public void Setup(Sprite sprite, Vector2 launchDirection, int cashReward = 0, float customScale = 1f, string sortingLayer = "Fx", int sortingOrder = 1000)
    {
        _storedCashValue = cashReward;

        SpriteRenderer sr = gameObject.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingLayerName = sortingLayer;
        sr.sortingOrder = sortingOrder;

        _mainCamera = Camera.main;

        if (_cachedTarget == null)
        {
            GameObject taggedObj = GameObject.FindWithTag("CashTarget");
            if (taggedObj != null)
            {
                _cachedTarget = taggedObj.transform;
            }
        }

        StartCoroutine(AnimateRoutine(sr, launchDirection, customScale));
    }

    // Eski tip çağrılar için overload (0 değer atar)
    public void Setup(Sprite sprite, Vector2 launchDirection, float customScale = 1f, string sortingLayer = "Fx", int sortingOrder = 1000)
    {
        Setup(sprite, launchDirection, 0, customScale, sortingLayer, sortingOrder);
    }

    private IEnumerator AnimateRoutine(SpriteRenderer sr, Vector2 launchDirection, float targetScale)
    {
        // 1. AŞAMA: DIŞA DOĞRU PATLAMA (BURST)
        float elapsed = 0f;
        Vector3 startScale = Vector3.one * (targetScale * 0.3f);
        Vector3 peakScale = Vector3.one * (targetScale * 1.3f);
        transform.localScale = startScale;

        float rotationSpeed = Random.Range(-320f, 320f);

        while (elapsed < burstDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / burstDuration;

            float currentSpeed = Mathf.Lerp(burstSpeed, 0.4f, t);
            transform.position += (Vector3)launchDirection * currentSpeed * Time.deltaTime;
            transform.Rotate(Vector3.forward * rotationSpeed * Time.deltaTime);
            transform.localScale = Vector3.Lerp(startScale, peakScale, t);

            yield return null;
        }

        // 2. AŞAMA: HEDEFE HIZLANARAK UÇUŞ (FLY TO TARGET)
        if (_cachedTarget != null)
        {
            elapsed = 0f;
            Vector3 flyStartPos = transform.position;
            Vector3 flyStartScale = transform.localScale;

            while (elapsed < flyDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / flyDuration;
                float curvedT = t * t; // Hızlanarak hedefe çekilme

                Vector3 targetWorldPos = GetTargetWorldPosition();

                transform.position = Vector3.Lerp(flyStartPos, targetWorldPos, curvedT);
                transform.Rotate(Vector3.forward * rotationSpeed * 1.5f * Time.deltaTime);
                transform.localScale = Vector3.Lerp(flyStartScale, Vector3.zero, curvedT);

                yield return null;
            }

            // HEDEFE ULAŞTIĞI AN PARA ARTIŞI TETİKLENİR
            if (_storedCashValue > 0 && GameManager.Instance != null)
            {
                GameManager.Instance.AddCashOnly(_storedCashValue);
            }
        }
        else
        {
            // Eğer hedef tag'i sahnede yoksa para kaybolmasın, hemen eklensin
            if (_storedCashValue > 0 && GameManager.Instance != null)
            {
                GameManager.Instance.AddCashOnly(_storedCashValue);
            }
        }

        Destroy(gameObject);
    }

    private Vector3 GetTargetWorldPosition()
    {
        if (_cachedTarget == null) return transform.position;

        if (_cachedTarget is RectTransform rect && _mainCamera != null)
        {
            Vector3 screenPoint = RectTransformUtility.WorldToScreenPoint(null, rect.position);
            Vector3 worldPos = _mainCamera.ScreenToWorldPoint(screenPoint);
            worldPos.z = transform.position.z;
            return worldPos;
        }

        return _cachedTarget.position;
    }
}