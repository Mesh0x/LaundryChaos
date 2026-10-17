using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CrowDropping : MonoBehaviour
{
    [Header("Düşüş Ayarları")]
    [SerializeField] private float fallSpeed = 8.5f;

    [Header("Kirlilik & Alan Ayarları")]
    [Tooltip("Pisliğin etki edeceği alan yarıçapı")]
    [SerializeField] private float splashRadius = 3.0f;

    [Tooltip("Pisliğin çamaşıra doğrudan katacağı taban deterjan puanı (1:1 sistem)")]
    [SerializeField] private float baseDirtinessPower = 3.0f;

    [Header("Yerde Kalma Ayarları")]
    [SerializeField] private float groundStayDuration = 5.0f;
    [SerializeField] private float fadeDuration = 0.8f;

    [Header("Juice")]
    [SerializeField] private Vector3 splatScale = new Vector3(1.35f, 0.7f, 1f);

    private float _targetGroundY;
    private bool _hasLanded = false;
    private SpriteRenderer _sr;

    private readonly HashSet<LaundryBomb> _affectedLaundries = new HashSet<LaundryBomb>();

    private void Awake()
    {
        _sr = GetComponent<SpriteRenderer>();

        // Inspector eski prefab değerlerini ezerse minimum değerleri garantiye al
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
        if (!_hasLanded)
        {
            transform.position += Vector3.down * (fallSpeed * Time.deltaTime);

            if (transform.position.y <= _targetGroundY)
            {
                Vector3 finalPos = transform.position;
                finalPos.y = _targetGroundY;
                transform.position = finalPos;

                _hasLanded = true;
                StartCoroutine(GroundSplatAndDecayRoutine());
            }
        }
    }

    private void CheckAndInfectNearbyLaundry()
    {
        // Skill Tree'den gelen ek bonus (Örn: Seviye başına +1 Deterjan gücü)
        float bonusPotency = SkillTreeManager.Instance != null 
            ? SkillTreeManager.Instance.GetTotalEffectValue(SkillData.SkillEffectType.CrowPoopPotency) 
            : 0f;

        float finalDirtToAdd = baseDirtinessPower + bonusPotency;

        LaundryBomb[] allBombs = FindObjectsByType<LaundryBomb>(FindObjectsSortMode.None);
        for (int i = 0; i < allBombs.Length; i++)
        {
            LaundryBomb bomb = allBombs[i];
            if (bomb == null) continue;
            if (_affectedLaundries.Contains(bomb)) continue;

            float dist = Vector2.Distance(transform.position, bomb.transform.position);
            if (dist <= splashRadius)
            {
                Debug.Log($"<color=magenta>[KARGA PİSLİĞİ]</color> Çamaşır kirlendi: {bomb.name} | Eklenen Değer: +{finalDirtToAdd:F1} Deterjan!");
                bomb.ApplyExternalDirtiness(finalDirtToAdd);
                _affectedLaundries.Add(bomb);
            }
        }
    }

    private IEnumerator GroundSplatAndDecayRoutine()
    {
        Vector3 initialScale = transform.localScale;
        transform.localScale = Vector3.Scale(initialScale, splatScale);

        CheckAndInfectNearbyLaundry();

        float timer = 0f;
        float checkInterval = 0.2f;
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
                float alpha = Mathf.Lerp(1f, 0f, elapsed / fadeDuration);
                _sr.color = new Color(initialColor.r, initialColor.g, initialColor.b, alpha);
            }
            yield return null;
        }

        Destroy(gameObject);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, splashRadius);
    }
}