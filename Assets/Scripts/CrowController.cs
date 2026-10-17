using UnityEngine;

public class CrowController : MonoBehaviour
{
    [Header("Prefab & Doğma Noktası")]
    [SerializeField] private GameObject droppingPrefab;
    [SerializeField] private Transform dropPoint;

    [Header("Zemin Seviyesi Sınırları")]
    [SerializeField] private float minDropY = -3.8f;
    [SerializeField] private float maxDropY = -1.5f;

    [Header("Taban Pisleme Aralıkları (Yavaş Başlangıç)")]
    [SerializeField] private bool autoDrop = true;
    [Tooltip("Oyun başındaki taban minimum bekleme süresi")]
    [SerializeField] private float baseMinInterval = 12.0f;
    [Tooltip("Oyun başındaki taban maksimum bekleme süresi")]
    [SerializeField] private float baseMaxInterval = 20.0f;

    private float _timer;
    private float _currentInterval;

    private void Start()
    {
        ResetDropTimer();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.K))
        {
            DropPoop();
        }

        if (!autoDrop) return;

        _timer += Time.deltaTime;
        if (_timer >= _currentInterval)
        {
            DropPoop();
            ResetDropTimer();
        }
    }

    private void ResetDropTimer()
    {
        _timer = 0f;

        // Yetenek ağacından sıklık bonusunu çek
        float speedBonus = SkillTreeManager.Instance != null 
            ? SkillTreeManager.Instance.GetTotalEffectValue(SkillData.SkillEffectType.CrowPoopFrequency) 
            : 0f;

        // Yetenek yükseldikçe aralık kısalır
        float minInt = Mathf.Max(1.5f, baseMinInterval / (1f + speedBonus));
        float maxInt = Mathf.Max(3.0f, baseMaxInterval / (1f + speedBonus));

        _currentInterval = Random.Range(minInt, maxInt);
    }

    [ContextMenu("Force Drop (Test)")]
    public void DropPoop()
    {
        if (droppingPrefab == null) return;

        Vector3 spawnPos = dropPoint != null ? dropPoint.position : transform.position;
        GameObject poopObj = Instantiate(droppingPrefab, spawnPos, Quaternion.identity);

        float targetGroundY = Random.Range(minDropY, maxDropY);

        if (poopObj.TryGetComponent<CrowDropping>(out CrowDropping dropping))
        {
            dropping.Initialize(targetGroundY);
        }
    }
}