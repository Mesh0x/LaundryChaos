using UnityEngine;
using UnityEngine.UI;

[ExecuteAlways]
public sealed class SkillTreeGeneratedConnection1 : MonoBehaviour
{
    public SkillTreeGeneratedNode1 from;
    public SkillTreeGeneratedNode1 to;

    [Header("Görsel Bileşenler")]
    public Image image;         // Kilitli arkaplan çizgisi
    public Image fillImage;     // Dolan renkli çizgi

    [Header("Çizgi Ayarları")]
    public float thickness = 10f;
    public float fillSpeed = 4f;

    [Header("Renk Paleti")]
    public Color lockedColor = new Color(.25f, .25f, .25f, 0.85f);
    public Color completedColor = Color.white;

    private RectTransform _rect;
    private float _fill;

    private void Awake()
    {
        _rect = transform as RectTransform;
        if (image == null) image = GetComponent<Image>();
        if (image != null) image.raycastTarget = false;

        if (fillImage == null) fillImage = GetComponentInChildren<Image>(true);
        if (fillImage != null) fillImage.raycastTarget = false;
    }

    private void LateUpdate()
    {
        if (from == null || to == null || image == null || fillImage == null || _rect == null) return;

        // BOŞLUKLARI BİTİREN KESİN ÇÖZÜM:
        // Doğrudan merkezden merkeze bağla. Çizgi zaten en arkada olduğu için
        // node'un arkasında kalır ve hiçbir açıdan boşluk/kopukluk görünmez!
        Vector2 start = from.CenterInContent();
        Vector2 finish = to.CenterInContent();
        Vector2 lineDelta = finish - start;
        float lineLength = lineDelta.magnitude;

        if (lineLength < 1f)
        {
            image.enabled = false;
            fillImage.enabled = false;
            return;
        }

        image.enabled = true;
        fillImage.enabled = true;

        // Çizginin konumu, açısı ve net uzunluğu
        _rect.anchoredPosition = (start + finish) * 0.5f;
        _rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(lineDelta.y, lineDelta.x) * Mathf.Rad2Deg);
        _rect.sizeDelta = new Vector2(lineLength, thickness);

        // Dolum Animasyonu: 'from' node'u en az 1 level ise çizgi dolar
        bool fromUnlocked = SkillTreeGraphBuilder1.Instance != null && SkillTreeGraphBuilder1.Instance.GetLevel(from.Data) > 0;
        _fill = Mathf.MoveTowards(_fill, fromUnlocked ? 1f : 0f, Time.unscaledDeltaTime * fillSpeed);

        image.color = lockedColor;
        
        fillImage.type = Image.Type.Filled;
        fillImage.fillMethod = Image.FillMethod.Horizontal;
        fillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
        fillImage.fillAmount = _fill;
        fillImage.color = completedColor;
    }
}