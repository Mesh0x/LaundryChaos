using UnityEngine;

public class CursorMagnet : MonoBehaviour
{
    [Header("Mıknatıs Ayarları")]
    [SerializeField] private float baseRadius = 1.2f;
    [SerializeField] private float radiusPerLevel = 0.2f;
    [SerializeField] private float pullSpeed = 8f;
    [SerializeField] private LayerMask laundryLayer;

    private Camera _cam;
    private readonly Collider2D[] _colliderBuffer = new Collider2D[32];

    private void Start()
    {
        _cam = Camera.main;
    }

    private void Update()
    {
        if (!IsMagnetUnlocked()) return;
        if (FindFirstObjectByType<GameManagerUI>() != null && FindFirstObjectByType<GameManagerUI>()._isSkillPanelOpen) return;

        Vector3 mouseWorldPos = GetMouseWorldPosition();
        float currentRadius = GetCurrentMagnetRadius();

        int hitCount = Physics2D.OverlapCircleNonAlloc(mouseWorldPos, currentRadius, _colliderBuffer, laundryLayer);

        for (int i = 0; i < hitCount; i++)
        {
            Collider2D col = _colliderBuffer[i];
            if (col == null) continue;

            if (col.TryGetComponent<LaundryBomb>(out var laundry))
            {
                if (laundry.IsAvailableForBot)
                {
                    laundry.transform.position = Vector3.MoveTowards(
                        laundry.transform.position, 
                        mouseWorldPos, 
                        pullSpeed * Time.deltaTime
                    );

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
        return SkillTreeManager.Instance != null && 
               SkillTreeManager.Instance.GetLevelByEffectType(SkillData.SkillEffectType.MagnetCursor) > 0;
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
}