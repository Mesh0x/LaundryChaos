using UnityEngine;

public class CursorMagnet : MonoBehaviour
{
    [Header("Temel Mıknatıs Ayarları")]
    [Tooltip("Seviye 1'deki taban çekim yarıçapı")]
    [SerializeField] private float baseRadius = 1.2f;
    [Tooltip("Her skill seviyesinde eklenecek ekstra menzil")]
    [SerializeField] private float radiusPerLevel = 0.2f;

    [Tooltip("Çamaşırların fareye doğru çekilme hızı")]
    [SerializeField] private float pullSpeed = 8f;

    private Camera _cam;

    private void Start()
    {
        _cam = Camera.main;
    }

    private void Update()
    {
        // Yetenek açık değilse veya menü açıksa çalışma
        if (!IsMagnetUnlocked()) return;
        if (FindFirstObjectByType<GameManagerUI>() != null && FindFirstObjectByType<GameManagerUI>()._isSkillPanelOpen) return;

        Vector3 mouseWorldPos = GetMouseWorldPosition();
        float currentRadius = GetCurrentMagnetRadius();

        // Menzildeki nesneleri tara
        Collider2D[] colliders = Physics2D.OverlapCircleAll(mouseWorldPos, currentRadius);

        for (int i = 0; i < colliders.Length; i++)
        {
            if (colliders[i] == null) continue;

            if (colliders[i].TryGetComponent<LaundryBomb>(out var laundry))
            {
                if (laundry.IsAvailableForBot)
                {
                    // Çamaşırı fareye doğru çek
                    laundry.transform.position = Vector3.MoveTowards(
                        laundry.transform.position, 
                        mouseWorldPos, 
                        pullSpeed * Time.deltaTime
                    );

                    // Yeterince yaklaştıysa toplama fonksiyonunu çalıştır
                    if (Vector3.Distance(laundry.transform.position, mouseWorldPos) < 0.35f)
                    {
                        laundry.CollectByBot();
                    }
                }
            }
        }
    }

    private bool IsMagnetUnlocked()
    {
        if (SkillTreeManager.Instance == null) return false;
        return SkillTreeManager.Instance.GetLevelByEffectType(SkillData.SkillEffectType.MagnetCursor) > 0;
    }

    private float GetCurrentMagnetRadius()
    {
        int level = SkillTreeManager.Instance != null 
            ? SkillTreeManager.Instance.GetLevelByEffectType(SkillData.SkillEffectType.MagnetCursor) 
            : 0;

        return baseRadius + ((level - 1) * radiusPerLevel);
    }

    private Vector3 GetMouseWorldPosition()
    {
        if (_cam == null) _cam = Camera.main;
        Vector3 mouseScreen = Input.mousePosition;
        mouseScreen.z = -_cam.transform.position.z;
        return _cam.ScreenToWorldPoint(mouseScreen);
    }

    private void OnDrawGizmosSelected()
    {
        if (_cam == null) _cam = Camera.main;
        if (_cam == null) return;

        Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.35f);
        Gizmos.DrawWireSphere(GetMouseWorldPosition(), baseRadius);
    }
}