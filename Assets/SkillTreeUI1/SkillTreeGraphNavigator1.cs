using UnityEngine;
using UnityEngine.EventSystems;

public sealed class SkillTreeGraphNavigator1 : MonoBehaviour, IPointerDownHandler, IDragHandler, IEndDragHandler
{
    public RectTransform viewport;
    public RectTransform content;
    public float desktopSensitivity = 1f;
    public float mobileSensitivity = 1f;

    [Header("Gezinme Sınırı Ayarları")]
    [Tooltip("İşaretlenirse aşağıdaki manuel X ve Y sınırları kullanılır.")]
    public bool useCustomLimits = true;

    [Tooltip("Content objesinin gidebileceği minimum X (Sol) ve maksimum X (Sağ) anchoredPosition sınırları")]
    public Vector2 xLimits = new Vector2(-1500f, 1500f);

    [Tooltip("Content objesinin gidebileceği minimum Y (Aşağı) ve maksimum Y (Yukarı) anchoredPosition sınırları")]
    public Vector2 yLimits = new Vector2(-1000f, 1000f);

    [Header("Editör Gizmo Görseli")]
    public bool showGizmos = true;
    public Color gizmoColor = new Color(0.2f, 0.85f, 1f, 0.75f);

    private Vector2 _last;
    private bool _panning;
    private bool _mobile;

    private void Awake()
    {
        if (viewport == null) viewport = transform as RectTransform;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        _mobile = Application.isMobilePlatform;
        if (!_mobile && eventData.button != PointerEventData.InputButton.Middle) return;
        if (content == null) return;
        _panning = true;
        _last = eventData.position;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!_panning || content == null) return;
        content.anchoredPosition += (eventData.position - _last) * (_mobile ? mobileSensitivity : desktopSensitivity);
        _last = eventData.position;
        Clamp();
    }

    public void OnEndDrag(PointerEventData eventData) => _panning = false;

    private void Clamp()
    {
        if (content == null) return;

        Vector2 p = content.anchoredPosition;

        if (useCustomLimits)
        {
            // Senin belirlediğin elle girilen sınırlar
            p.x = Mathf.Clamp(p.x, xLimits.x, xLimits.y);
            p.y = Mathf.Clamp(p.y, yLimits.x, yLimits.y);
        }
        else
        {
            // Eski otomatik viewport/content farkı hesabı
            if (viewport == null) return;
            Vector2 limit = Vector2.Max(Vector2.zero, (content.rect.size - viewport.rect.size) * .5f);
            p.x = Mathf.Clamp(p.x, -limit.x, limit.x);
            p.y = Mathf.Clamp(p.y, -limit.y, limit.y);
        }

        content.anchoredPosition = p;
    }

    private void OnDrawGizmosSelected()
    {
        if (!showGizmos) return;

        RectTransform targetTr = viewport != null ? viewport : transform as RectTransform;
        if (targetTr == null) return;

        Gizmos.color = gizmoColor;

        if (useCustomLimits)
        {
            // Manuel sınırların kapsadığı dikdörtgen alanı Scene ekranında çizer
            Vector3 center = targetTr.TransformPoint(new Vector3((xLimits.x + xLimits.y) * 0.5f, (yLimits.x + yLimits.y) * 0.5f, 0f));
            Vector3 size = new Vector3(Mathf.Abs(xLimits.y - xLimits.x), Mathf.Abs(yLimits.y - yLimits.x), 0f);

            // Canvas ölçeğini hesaba katarak doğru dünya boyutunda kutu çizer
            Matrix4x4 prevMatrix = Gizmos.matrix;
            Gizmos.matrix = targetTr.localToWorldMatrix;
            Gizmos.DrawWireCube(new Vector3((xLimits.x + xLimits.y) * 0.5f, (yLimits.x + yLimits.y) * 0.5f, 0f), size);
            Gizmos.matrix = prevMatrix;
        }
        else if (content != null && viewport != null)
        {
            Vector2 limit = Vector2.Max(Vector2.zero, (content.rect.size - viewport.rect.size) * .5f);
            Matrix4x4 prevMatrix = Gizmos.matrix;
            Gizmos.matrix = targetTr.localToWorldMatrix;
            Gizmos.DrawWireCube(Vector3.zero, new Vector3(limit.x * 2f, limit.y * 2f, 0f));
            Gizmos.matrix = prevMatrix;
        }
    }
}