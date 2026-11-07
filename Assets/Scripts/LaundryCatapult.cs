using System.Collections;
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

    [Header("Hedef Zemin Alanı (World Space Bounds)")]
    [SerializeField] private Vector2 targetAreaMin = new Vector2(2f, -3f);
    [SerializeField] private Vector2 targetAreaMax = new Vector2(6f, 1f);

    private bool _isBusy = false;

    public bool IsUnlocked => isUnlocked;
    public bool IsBusy => _isBusy;

    private void Awake()
    {
        if (launchPoint == null) launchPoint = transform;
        if (catapultRenderer == null) catapultRenderer = GetComponent<SpriteRenderer>();
    }

    public void SetUnlocked(bool state)
    {
        isUnlocked = state;
        gameObject.SetActive(state);
    }

    public bool TryLaunch(LaundryItemData itemData)
    {
        if (!isUnlocked) { Debug.Log("<color=red>[CATAPULT]</color> Mancınık Kilitli!"); return false; }
        if (_isBusy) { Debug.Log("<color=red>[CATAPULT]</color> Mancınık Meşgul!"); return false; }
        if (itemData == null) return false;

        GameObject laundryObj = itemData.physicalObject;

        // Havuzdan veya veriden nesneyi güvenli bir şekilde çek
        if (laundryObj == null && itemData.cachedData != null && itemData.cachedData.prefab != null)
        {
            laundryObj = LaundryPool.Instance != null 
                ? LaundryPool.Instance.Spawn(itemData.cachedData.prefab, launchPoint.position) 
                : Instantiate(itemData.cachedData.prefab, launchPoint.position, Quaternion.identity);
        }

        if (laundryObj == null)
        {
            LaundryBomb anyLaundry = FindFirstObjectByType<LaundryBomb>();
            if (anyLaundry != null)
            {
                laundryObj = LaundryPool.Instance != null 
                    ? LaundryPool.Instance.Spawn(anyLaundry.gameObject, launchPoint.position) 
                    : Instantiate(anyLaundry.gameObject, launchPoint.position, Quaternion.identity);
            }
        }

        if (laundryObj == null)
        {
            Debug.LogError($"<color=red>[CATAPULT]</color> HATA: {itemData.assetName} fırlatılamadı, nesne oluşturulamadı!");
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
                yield return new WaitForSeconds(frameDelay);
            }
            catapultRenderer.sprite = animFrames[0];
        }

        // Anında fırlatmayı gerçekleştir
        ExecuteLaunch(itemData, laundryObj);

        yield return new WaitForSeconds(0.1f);
        _isBusy = false;
    }

    private void ExecuteLaunch(LaundryItemData itemData, GameObject laundryObj)
    {
        if (launchAudio != null) launchAudio.Play();

        Vector3 targetPos = new Vector3(
            Random.Range(targetAreaMin.x, targetAreaMax.x),
            Random.Range(targetAreaMin.y, targetAreaMax.y),
            0f
        );

        laundryObj.transform.position = launchPoint.position;
        laundryObj.transform.rotation = Quaternion.identity;

        if (laundryObj.TryGetComponent<Rigidbody2D>(out var rb)) rb.isKinematic = true;
        if (laundryObj.TryGetComponent<Collider2D>(out var col)) col.enabled = false;

        if (laundryObj.TryGetComponent<LaundryBomb>(out var bomb))
        {
            bomb.enabled = false; 
        }
        
        laundryObj.SetActive(true);

        StartCoroutine(ParabolicArcRoutine(laundryObj, launchPoint.position, targetPos, itemData));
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

            if (obj.TryGetComponent<Rigidbody2D>(out var rb)) rb.isKinematic = false;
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

        Gizmos.color = Color.yellow;
        Vector3 areaCenter = new Vector3((targetAreaMin.x + targetAreaMax.x) * 0.5f, (targetAreaMin.y + targetAreaMax.y) * 0.5f, 0f);
        Vector3 areaSize = new Vector3(Mathf.Abs(targetAreaMax.x - targetAreaMin.x), Mathf.Abs(targetAreaMax.y - targetAreaMin.y), 0f);
        Gizmos.DrawWireCube(areaCenter, areaSize);

        Gizmos.color = new Color(0f, 0.8f, 1f, 0.6f);
        Gizmos.DrawLine(origin, areaCenter);
    }
}