using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;

public class UIHoverTooltip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Açıklama Ayarları")]
    [Tooltip("Fare butonun üzerindeyken gösterilecek kısa İngilizce metin")]
    [TextArea(1, 2)]
    [SerializeField] private string hoverDescription = "Automates laundry!";

    [Header("Hedef Text (Boşsa çocuktaki ilk TextMeshProUGUI'yi alır)")]
    [SerializeField] private TextMeshProUGUI targetText;

    private string _cachedOriginalText;
    private bool _isHovering = false;

    private void Awake()
    {
        if (targetText == null)
            targetText = GetComponentInChildren<TextMeshProUGUI>();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (targetText == null) return;

        _cachedOriginalText = targetText.text;
        targetText.text = hoverDescription;
        _isHovering = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        RestoreText();
    }

    private void OnDisable()
    {
        RestoreText();
    }

    private void RestoreText()
    {
        if (_isHovering && targetText != null)
        {
            targetText.text = _cachedOriginalText;
            _isHovering = false;
        }
    }
}