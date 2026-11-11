using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class LaundryCatapult : MonoBehaviour
{
    [Header("Durum")]
    [SerializeField] private bool isUnlocked = false;

    [Header("Referanslar")]
    [SerializeField] private Transform launchPoint;
    [SerializeField] private AudioSource launchAudio;

    [Header("Sprite Animasyonu (İsteğe Bağlı)")]
    [SerializeField] private SpriteRenderer catapultRenderer;
    [SerializeField] private Sprite[] animFrames;
    [SerializeField] private float frameDelay = 0.05f;

    [Header("Atış Parametreleri")]
    [SerializeField] private float flightDuration = 0.5f;
    [SerializeField] private float arcHeight = 2.2f;

    [Header("Çakışma / Üst Üste Binme Önleme")]
    [Tooltip("İki çamaşırın üst üste binmemesi için aralarındaki minimum mesafe")]
    [SerializeField] private float minDistanceBetweenItems = 0.55f;

    [Header("Hedef Zemin Alanı (Fallback - Manager yoksa)")]
    [SerializeField] private Vector2 targetAreaMin = new Vector2(2f, -3f);
    [SerializeField] private Vector2 targetAreaMax = new Vector2(6f, 1f);

    private bool _isBusy = false;
    private WaitForSeconds _animFrameWait;
    private WaitForSeconds _cooldownWait;
    private CatapultManager _myManager;

    // Üst üste düşmeyi engelleyen son koordinat listesi
    private readonly List<Vector2> _recentDropPositions = new();
    private const int MAX_RECENT_POSITIONS = 16;

    public bool IsUnlocked => isUnlocked;
    public bool IsBusy => _isBusy;

    private void Awake()
    {
        if (launchPoint == null) launchPoint = transform;
        if (catapultRenderer == null) catapultRenderer = GetComponent<SpriteRenderer>();

        _animFrameWait = new WaitForSeconds(frameDelay);
        _cooldownWait = new WaitForSeconds(0.08f);
    }

    public void InitializeFromManager(CatapultManager manager)
    {
        _myManager = manager;
    }

    public void SetUnlocked(bool state)
    {
        isUnlocked = state;
        gameObject.SetActive(state);
    }

    public bool TryLaunch(LaundryItemData itemData)
    {
        if (!isUnlocked || _isBusy || itemData == null) return false;

        GameObject laundryObj = itemData.physicalObject;

        if (laundryObj == null && itemData.cachedData != null && itemData.cachedData.prefab != null)
        {
            if (LaundryPool.Instance != null)
            {
                laundryObj = LaundryPool.Instance.Spawn(itemData.cachedData.prefab, launchPoint.position);
            }
        }

        if (laundryObj == null && LaundryPool.Instance != null)
        {
            LaundryBomb anyLaundry = FindFirstObjectByType<LaundryBomb>();
            if (anyLaundry != null)
            {
                laundryObj = LaundryPool.Instance.Spawn(anyLaundry.gameObject, launchPoint.position);
            }
        }

        if (laundryObj == null)
        {
            return false;
        }

        StartCoroutine(LaunchRoutine(itemData, laundryObj));
        return true;
    }

    private IEnumerator LaunchRoutine(LaundryItemData itemData, GameObject laundryObj)
    {
        _isBusy = true;

        if (animFrames != null && animFrames.Length > 0 && catapultRenderer != null)
        {
            for (int i = 0; i < animFrames.Length; i++)
            {
                catapultRenderer.sprite = animFrames[i];
                yield return _animFrameWait;
            }
            catapultRenderer.sprite = animFrames[0];
        }

        ExecuteLaunch(itemData, laundryObj);

        yield return _cooldownWait;
        _isBusy = false;
    }

    private void ExecuteLaunch(LaundryItemData itemData, GameObject laundryObj)
    {
        if (launchAudio != null) launchAudio.Play();

        // Manager'dan çakışmayan temiz hedef koordinatı çek
        Vector3 targetPos = GetNonOverlappingLaunchTarget();

        laundryObj.transform.position = launchPoint.position;
        laundryObj.transform.rotation = Quaternion.identity;

        if (laundryObj.TryGetComponent<Rigidbody2D>(out var rb)) rb.bodyType = RigidbodyType2D.Kinematic;
        if (laundryObj.TryGetComponent<Collider2D>(out var col)) col.enabled = false;

        if (laundryObj.TryGetComponent<LaundryBomb>(out var bomb))
        {
            bomb.enabled = false; 
        }
        
        laundryObj.SetActive(true);

        StartCoroutine(ParabolicArcRoutine(laundryObj, launchPoint.position, targetPos, itemData));
    }

    /// <summary>
    /// Son atılan noktalara olan mesafeyi kontrol ederek üst üste binmeyen nokta üretir.
    /// </summary>
    private Vector3 GetNonOverlappingLaunchTarget()
    {
        float minSqrDist = minDistanceBetweenItems * minDistanceBetweenItems;
        Vector3 chosenTarget = Vector3.zero;

        // 12 deneme yaparak son atılanlara çok yakın olmayan boş bir koordinat seç
        for (int attempt = 0; attempt < 12; attempt++)
        {
            chosenTarget = GetRawLaunchTarget();

            bool isTooClose = false;
            for (int i = 0; i < _recentDropPositions.Count; i++)
            {
                if (((Vector2)chosenTarget - _recentDropPositions[i]).sqrMagnitude < minSqrDist)
                {
                    isTooClose = true;
                    break;
                }
            }

            if (!isTooClose) break;
        }

        _recentDropPositions.Add(chosenTarget);
        if (_recentDropPositions.Count > MAX_RECENT_POSITIONS)
        {
            _recentDropPositions.RemoveAt(0);
        }

        return chosenTarget;
    }

    private Vector3 GetRawLaunchTarget()
    {
        if (_myManager != null)
        {
            return _myManager.GetRandomTargetPosition();
        }

        return new Vector3(
            Random.Range(targetAreaMin.x, targetAreaMax.x),
            Random.Range(targetAreaMin.y, targetAreaMax.y),
            0f
        );
    }

    private IEnumerator ParabolicArcRoutine(GameObject obj, Vector3 start, Vector3 end, LaundryItemData data)
    {
        float elapsed = 0f;

        while (elapsed < flightDuration)
        {
            if (obj == null) yield break;

            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / flightDuration);

            Vector3 current = Vector3.Lerp(start, end, t);
            current.y += Mathf.Sin(t * Mathf.PI) * arcHeight;

            obj.transform.position = current;
            obj.transform.Rotate(0f, 0f, 360f * Time.deltaTime * 2f);

            yield return null;
        }

        if (obj != null)
        {
            obj.transform.position = end;
            obj.transform.rotation = Quaternion.identity;

            if (obj.TryGetComponent<Rigidbody2D>(out var rb)) rb.bodyType = RigidbodyType2D.Kinematic;
            if (obj.TryGetComponent<Collider2D>(out var col)) col.enabled = true;

            if (obj.TryGetComponent<LaundryBomb>(out var bomb))
            {
                bomb.enabled = true; 
                bomb.InitializeThrow(end, end, null, data.cachedData);
                bomb.ApplyExternalDirtiness(0f); 
                bomb.SetState(LaundryBomb.LaundryState.Wet);
            }
        }
    }

    private void OnDrawGizmos()
    {
        Vector3 origin = launchPoint != null ? launchPoint.position : transform.position;
        Gizmos.color = isUnlocked ? Color.green : Color.red;
        Gizmos.DrawWireSphere(origin, 0.3f);

        // Manager yoksa fallback alanını çiz
        if (_myManager == null)
        {
            Gizmos.color = Color.yellow;
            Vector3 areaCenter = new Vector3((targetAreaMin.x + targetAreaMax.x) * 0.5f, (targetAreaMin.y + targetAreaMax.y) * 0.5f, 0f);
            Vector3 areaSize = new Vector3(Mathf.Abs(targetAreaMax.x - targetAreaMin.x), Mathf.Abs(targetAreaMax.y - targetAreaMin.y), 0f);
            Gizmos.DrawWireCube(areaCenter, areaSize);

            Gizmos.color = new Color(0f, 0.8f, 1f, 0.6f);
            Gizmos.DrawLine(origin, areaCenter);
        }
    }
}