using UnityEngine;
using UnityEngine.UI;

[DefaultExecutionOrder(-100)]
public class CustomCursorController : MonoBehaviour
{
    public static CustomCursorController Instance { get; private set; }

    [Header("Görsel Ayarlar")]
    [SerializeField] private Image cursorImage;
    [SerializeField] private Sprite normalCursorSprite;
    [SerializeField] private Sprite clickCursorSprite; // Opsiyonel (tıklama anında değişecek görsel)

    [Header("Juice & Hissiyat")]
    [SerializeField] private float defaultScale = 1.0f;
    [SerializeField] private float clickSquashScale = 0.82f;
    [SerializeField] private float hoverScale = 1.15f;
    [SerializeField] private float smoothFollowSpeed = 0f; // 0 = anında yapışır, >0 = hafif yumuşak takip

    private RectTransform _rectTransform;
    private Canvas _parentCanvas;
    private Camera _uiCamera;
    private bool _isHoveringInteractive = false;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        _rectTransform = GetComponent<RectTransform>();
        _parentCanvas = GetComponentInParent<Canvas>();

        if (cursorImage == null) cursorImage = GetComponent<Image>();
        if (cursorImage != null)
        {
            cursorImage.raycastTarget = false; // İmlecin kendi tıklamaları engellememesi şart
            if (normalCursorSprite != null) cursorImage.sprite = normalCursorSprite;
        }

        // Sistem imlecini gizle
        Cursor.visible = false;
    }

    private void Start()
    {
        if (_parentCanvas != null && _parentCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
        {
            _uiCamera = _parentCanvas.worldCamera != null ? _parentCanvas.worldCamera : Camera.main;
        }
    }

    private void Update()
    {
        UpdatePosition();
        HandleScaleAndVisuals();
    }

    private void UpdatePosition()
    {
        Vector2 mousePos = Input.mousePosition;

        if (_parentCanvas != null && _parentCanvas.renderMode == RenderMode.ScreenSpaceOverlay)
        {
            _rectTransform.position = mousePos;
        }
        else
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _parentCanvas.transform as RectTransform,
                mousePos,
                _uiCamera,
                out Vector2 localPoint
            );

            if (smoothFollowSpeed > 0f)
            {
                _rectTransform.anchoredPosition = Vector2.Lerp(_rectTransform.anchoredPosition, localPoint, Time.unscaledDeltaTime * smoothFollowSpeed);
            }
            else
            {
                _rectTransform.anchoredPosition = localPoint;
            }
        }
    }

    private void HandleScaleAndVisuals()
    {
        bool isMouseDown = Input.GetMouseButton(0);

        // Tıklama görseli desteği
        if (cursorImage != null && clickCursorSprite != null)
        {
            cursorImage.sprite = isMouseDown ? clickCursorSprite : normalCursorSprite;
        }

        // Hedef boyut hesabı
        float target = defaultScale;
        if (isMouseDown)
        {
            target = clickSquashScale; // Basılma efekti
        }
        else if (_isHoveringInteractive)
        {
            target = hoverScale; // Etkileşimde büyüme
        }

        Vector3 targetScaleVector = Vector3.one * target;
        _rectTransform.localScale = Vector3.Lerp(_rectTransform.localScale, targetScaleVector, Time.unscaledDeltaTime * 20f);
    }

    public void SetHoverState(bool isHovering)
    {
        _isHoveringInteractive = isHovering;
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (hasFocus) Cursor.visible = false;
    }
}