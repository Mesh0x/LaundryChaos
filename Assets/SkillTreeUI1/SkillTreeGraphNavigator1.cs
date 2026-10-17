using UnityEngine;
using UnityEngine.EventSystems;

public sealed class SkillTreeGraphNavigator1 : MonoBehaviour, IPointerDownHandler, IDragHandler, IEndDragHandler
{
    public RectTransform viewport;
    public RectTransform content;
    public float desktopSensitivity = 1f;
    public float mobileSensitivity = 1f;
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
        if (viewport == null || content == null) return;
        Vector2 limit = Vector2.Max(Vector2.zero, (content.rect.size - viewport.rect.size) * .5f);
        Vector2 p = content.anchoredPosition;
        p.x = Mathf.Clamp(p.x, -limit.x, limit.x);
        p.y = Mathf.Clamp(p.y, -limit.y, limit.y);
        content.anchoredPosition = p;
    }
}
