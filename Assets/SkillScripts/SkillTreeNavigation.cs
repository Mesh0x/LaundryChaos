using UnityEngine;
using UnityEngine.EventSystems;

public class SkillTreeNavigator : MonoBehaviour,
    IPointerDownHandler,
    IDragHandler,
    IEndDragHandler
{
    [Header("Content")]
    [SerializeField] private RectTransform content;

    [Header("Pan Hassasiyeti")]
    [SerializeField] private float desktopPanSensitivity = 1f;
    [SerializeField] private float mobilePanSensitivity = 0.35f;

    [Header("Kaydırma Sınırları")]
    [SerializeField] private Vector2 minPosition = new Vector2(-1000f, -1000f);
    [SerializeField] private Vector2 maxPosition = new Vector2(1000f, 1000f);

    private Vector2 lastMousePosition;
    private bool isPanning;

    public void OnPointerDown(PointerEventData eventData)
    {
        // Masaüstünde orta tık veya sol tık, mobilde ise doğrudan tek parmak dokunuşu
        bool isMobileTouch = Application.isMobilePlatform || Input.touchSupported;
        
        if (!isMobileTouch && eventData.button != PointerEventData.InputButton.Middle && eventData.button != PointerEventData.InputButton.Left)
            return;

        isPanning = true;
        lastMousePosition = eventData.position;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!isPanning || content == null)
            return;

        Vector2 delta = eventData.position - lastMousePosition;

        // Mobil DPI ve ekran ölçekleme faktörü
        float sensitivity = desktopPanSensitivity;

        if (Application.isMobilePlatform || Input.touchSupported)
        {
            // Ekran çözünürlüğüne oranla normalize et (yüksek çözünürlüklü ekranlarda uçmasını önler)
            float screenFactor = 1080f / Mathf.Max(Screen.width, Screen.height);
            sensitivity = mobilePanSensitivity * screenFactor;
        }

        Vector2 newPosition = content.anchoredPosition + (delta * sensitivity);

        // Sınırlandırma (Clamp)
        newPosition.x = Mathf.Clamp(newPosition.x, minPosition.x, maxPosition.x);
        newPosition.y = Mathf.Clamp(newPosition.y, minPosition.y, maxPosition.y);

        content.anchoredPosition = newPosition;

        lastMousePosition = eventData.position;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        isPanning = false;
    }
}
