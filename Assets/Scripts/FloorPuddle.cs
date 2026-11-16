using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class FloorPuddle : MonoBehaviour
{
    public enum PuddleType
    {
        Mud,      // Çamur lekesi (Çamaşırlardan)
        Oil,      // Motor yağı (Uçaktan)
        Poop,     // Karga pisliği
        Gum       // Sakız
    }

    [Header("Leke Ayarları")]
    [SerializeField] private PuddleType puddleType = PuddleType.Mud;
    [SerializeField] private float maxDirtHealth = 1.0f; // Tek darbede silinir
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Header("Ödül & Temizlik")]
    [SerializeField] private int detergentReward = 2;

    // Görev sisteminde "yerleri temizle" görevinin enum karşılığı.
    // Senin QuestObjectiveType enum'unda adı farklıysa SADECE burayı değiştir.
    private const QuestObjectiveType CleanQuestType = QuestObjectiveType.CleanFloor;

    private float _currentHealth;
    private bool _isCleaned = false;
    private Vector3 _originalScale;

    public float CurrentHealth => _currentHealth;
    public float MaxHealth => maxDirtHealth;

    private void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        _originalScale = transform.localScale;
        _currentHealth = maxDirtHealth;
    }

    private void OnEnable()
    {
        FloorDirtManager.RegisterPuddle(this);
    }

    private void OnDisable()
    {
        FloorDirtManager.UnregisterPuddle(this);
    }

    public void Setup(PuddleType type, float health, int rewardDetergent)
    {
        puddleType = type;
        maxDirtHealth = Mathf.Max(0.5f, health);
        _currentHealth = maxDirtHealth;
        detergentReward = rewardDetergent;
    }

    public void CleanTick(float cleanPower)
    {
        if (_isCleaned) return;

        _currentHealth = Mathf.Max(0f, _currentHealth - cleanPower);

        float ratio = Mathf.Clamp01(_currentHealth / maxDirtHealth);
        transform.localScale = _originalScale * Mathf.Lerp(0.35f, 1f, ratio);

        if (spriteRenderer != null)
        {
            Color c = spriteRenderer.color;
            c.a = Mathf.Lerp(0.2f, 1f, ratio);
            spriteRenderer.color = c;
        }

        // Kirlilik barı silerken de güncellensin
        if (FloorDirtManager.Instance != null)
        {
            FloorDirtManager.Instance.NotifyPuddleHealthChanged();
        }

        if (_currentHealth <= 0f)
        {
            CleanCompletely();
        }
    }

    private void CleanCompletely()
    {
        if (_isCleaned) return;
        _isCleaned = true;

        float detergentMultiplier = 1f;
        if (SkillTreeManager.Instance != null)
        {
            detergentMultiplier += SkillTreeManager.Instance.GetTotalEffectValue(SkillData.SkillEffectType.DetergentPerDirtiness);
        }
        else if (SkillTreeGraphBuilder1.Instance != null)
        {
            detergentMultiplier += SkillTreeGraphBuilder1.Instance.GetTotalCalculatedEffectValue(SkillData.SkillEffectType.DetergentPerDirtiness);
        }

        int finalDetergent = Mathf.RoundToInt(detergentReward * detergentMultiplier);

        if (GameManager.Instance != null && finalDetergent > 0)
        {
            GameManager.Instance.AddDetergent(finalDetergent);
        }

        // Görev sistemine bildir: 1 leke temizlendi
        if (QuestManager.Instance != null)
        {
            QuestManager.Instance.NotifyProgress(CleanQuestType, 1);
        }

        StartCoroutine(PopAndDestroyRoutine());
    }

    private IEnumerator PopAndDestroyRoutine()
    {
        float elapsed = 0f;
        float duration = 0.12f;
        Vector3 startScale = transform.localScale;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            transform.localScale = Vector3.Lerp(startScale, Vector3.zero, elapsed / duration);
            yield return null;
        }

        Destroy(gameObject);
    }
}