using UnityEngine;

[RequireComponent(typeof(SpriteRenderer), typeof(Collider2D))]
public class InteractableOutline : MonoBehaviour
{
    [Header("Materyal Değişimi")]
    [Tooltip("Outline.shader'ı kullanan oluşturduğun materyali buraya sürükle")]
    [SerializeField] private Material outlineMaterial;

    [Header("Outline Değerleri (Opsiyonel Override)")]
    [SerializeField] private Color outlineColor = new Color(1f, 1f, 0f, 1f);
    [Range(0.5f, 5f)]
    [SerializeField] private float outlineSize = 1.0f;

    private SpriteRenderer _sr;
    private Material _defaultMaterial;
    private static readonly int OutlineColorID = Shader.PropertyToID("_OutlineColor");
    private static readonly int OutlineSizeID = Shader.PropertyToID("_OutlineSize");

    private void Awake()
    {
        _sr = GetComponent<SpriteRenderer>();
        _defaultMaterial = _sr.sharedMaterial; // Orijinal sprite materyalini sakla
    }

    private void OnMouseEnter()
    {
        SetOutline(true);
    }

    private void OnMouseExit()
    {
        SetOutline(false);
    }

    public void SetOutline(bool active)
    {
        if (_sr == null || outlineMaterial == null) return;

        if (active)
        {
            // Inspector'dan atadığın materyale geç
            _sr.material = outlineMaterial;
            outlineMaterial.SetColor(OutlineColorID, outlineColor);
            outlineMaterial.SetFloat(OutlineSizeID, outlineSize);
        }
        else
        {
            // Orijinal varsayılan materyaline dön
            _sr.material = _defaultMaterial;
        }
    }
}