using System.Runtime.InteropServices;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class ItchFeedbackSprite : MonoBehaviour
{
    [Header("Link Ayarları")]
    [SerializeField] private string itchGameUrl = "https://mesh0.itch.io/laundry-chaos#comments";

    [Header("Hover Efekti (Opsiyonel)")]
    [SerializeField] private float hoverScaleMultiplier = 1.08f;
    [SerializeField] private float scaleSpeed = 12f;

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")]
    private static extern void OpenNewTab(string url);
#endif

    private Vector3 _originalScale;
    private Vector3 _targetScale;
    private bool _isHovered = false;

    private void Start()
    {
        _originalScale = transform.localScale;
        _targetScale = _originalScale;
    }

    private void Update()
    {
        // Hafif hover animasyonu
        transform.localScale = Vector3.Lerp(transform.localScale, _targetScale, Time.deltaTime * scaleSpeed);
    }

    private void OnMouseEnter()
    {
        _isHovered = true;
        _targetScale = _originalScale * hoverScaleMultiplier;
    }

    private void OnMouseExit()
    {
        _isHovered = false;
        _targetScale = _originalScale;
    }

    private void OnMouseDown()
    {
        OpenFeedbackPage();
    }

    public void OpenFeedbackPage()
    {
        #if UNITY_WEBGL && !UNITY_EDITOR
            OpenNewTab(itchGameUrl);
        #else
            Application.OpenURL(itchGameUrl);
        #endif
    }
}