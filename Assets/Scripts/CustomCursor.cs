using UnityEngine;
using UnityEngine.UI;

public class CustomCursorUI : MonoBehaviour
{
    [Tooltip("İmleç sprite'ını tutan UI Image bileşeni")]
    [SerializeField] private Image cursorImage;

    [Tooltip("Tıklama noktasının sprite üzerindeki ofseti (Piksel cinsinden, örn: sol üst uç için)")]
    [SerializeField] private Vector2 hotSpotOffset = Vector2.zero;

    private RectTransform _rectTransform;
    private Canvas _parentCanvas;

    private void Awake()
    {
        _rectTransform = GetComponent<RectTransform>();
        _parentCanvas = GetComponentInParent<Canvas>();

        // Gerçek sistem imlecini tamamen gizle
        Cursor.visible = false;
    }

    private void Update()
    {
        // Fare ekran dışına çıkarsa objeyi gizle, içerdeyse göster
        bool isInsideScreen = Input.mousePosition.x >= 0 && Input.mousePosition.x <= Screen.width &&
                              Input.mousePosition.y >= 0 && Input.mousePosition.y <= Screen.height;

        if (cursorImage != null && cursorImage.enabled != isInsideScreen)
        {
            cursorImage.enabled = isInsideScreen;
        }

        // Fare pozisyonunu Canvas koordinatlarına dönüştür
        if (_parentCanvas != null && _parentCanvas.renderMode == RenderMode.ScreenSpaceOverlay)
        {
            _rectTransform.position = Input.mousePosition + (Vector3)hotSpotOffset;
        }
        else
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _parentCanvas.transform as RectTransform,
                Input.mousePosition,
                _parentCanvas.worldCamera,
                out Vector2 localPoint
            );
            _rectTransform.localPosition = localPoint + hotSpotOffset;
        }
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        // Kullanıcı tarayıcı sekmesine geri döndüğünde imlecin gizliliğini koru
        if (hasFocus)
        {
            Cursor.visible = false;
        }
    }
}