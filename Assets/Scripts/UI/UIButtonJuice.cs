using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

[DisallowMultipleComponent]
public class UIButtonJuice : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    [Header("Ölçek Ayarları")]
    [Tooltip("Üzerine gelince büyüme oranı (1.08f = %8 büyüme)")]
    [SerializeField] private float hoverScale = 1.08f;
    [Tooltip("Tıklanma anında basılma oranı (0.94f = %6 küçülme)")]
    [SerializeField] private float clickScale = 0.94f;
    [Tooltip("Geçiş yumuşaklığı")]
    [SerializeField] private float transitionSpeed = 16f;

    [Header("Opsiyonel Ses (SoundManager Entegrasyonu)")]
    [SerializeField] private bool playHoverSound = false;

    private Vector3 _originalScale;
    private Vector3 _targetScale;
    private bool _isHovered = false;
    private bool _isPressed = false;

    private void Awake()
    {
        _originalScale = transform.localScale;
        if (_originalScale.sqrMagnitude < 0.001f)
            _originalScale = Vector3.one;

        _targetScale = _originalScale;
    }

    private void OnEnable()
    {
        // Panel açılıp kapandığında boyut bozuk kalmasın
        transform.localScale = _originalScale;
        _targetScale = _originalScale;
        _isHovered = false;
        _isPressed = false;
    }

    private void Update()
    {
        // UnscaledDeltaTime sayesinde menüde Time.timeScale = 0 olsa bile akıcı çalışır
        transform.localScale = Vector3.Lerp(transform.localScale, _targetScale, Time.unscaledDeltaTime * transitionSpeed);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        _isHovered = true;
        if (!_isPressed)
        {
            _targetScale = _originalScale * hoverScale;
        }

        if (playHoverSound && SoundManager.Instance != null)
        {
            // Eğer SoundManager'da hover sesin varsa açabilirsin:
            // SoundManager.Instance.PlayHoverSound();
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        _isHovered = false;
        _isPressed = false;
        _targetScale = _originalScale;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;
        _isPressed = true;
        _targetScale = _originalScale * clickScale;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;
        _isPressed = false;
        _targetScale = _isHovered ? (_originalScale * hoverScale) : _originalScale;
    }
}