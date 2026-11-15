using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class SkillTreeGeneratedNode1 : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    [Header("Bu node'a elle atanacak skill")]
    public SkillData data;

    [Header("Eski Graph verisi kullanan node'lar için uyumluluk")]
    public SkillTreeGraphData1.Entry1 entry;
    public int copyIndex;

    [Header("Bağlantılar")]
    [Tooltip("Bu node'un bağlanacağı komşu node'lar. Her ilişki için çizgi objesi otomatik oluşturulur.")]
    public List<SkillTreeGeneratedNode1> connectedNodes = new List<SkillTreeGeneratedNode1>();

    [Header("UI Görselleri")]
    public Image frame;
    public Image icon;
    public Sprite lockedSprite;
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI levelText;

    [Header("Renk Paleti")]
    public Color lockedColor = new Color(0.35f, 0.35f, 0.35f, 0.95f);
    public Color availableColor = new Color(0.85f, 0.85f, 0.85f, 1f);
    public Color unlockedColor = Color.white;

    [Header("Hover ve Animasyon Ayarları")]
    public float hoverScale = 1.15f;
    public float scaleSpeed = 14f;

    private RectTransform _rect;
    private Vector3 _baseScale = Vector3.one;
    private bool _hovered;
    private Coroutine _punchCoroutine;
    private bool _wasUnlockedLastFrame = false;

    public SkillData Data => data != null ? data : entry != null ? entry.skill : null;

    private void Awake()
    {
        _rect = transform as RectTransform;

        if (transform.localScale.x > 0.05f && transform.localScale.y > 0.05f)
            _baseScale = transform.localScale;
        else
            _baseScale = Vector3.one;

        if (frame == null) frame = GetComponent<Image>();
    }

    private void OnEnable()
    {
        if (_punchCoroutine != null)
        {
            StopCoroutine(_punchCoroutine);
            _punchCoroutine = null;
        }
        transform.localScale = _baseScale;
        Refresh();
    }

    private void Start()
    {
        Refresh();
        if (SkillTreeGraphBuilder1.Instance != null && Data != null)
        {
            _wasUnlockedLastFrame = SkillTreeGraphBuilder1.Instance.GetLevel(Data) > 0;
        }
    }

    private void Update()
    {
        if (_punchCoroutine == null)
        {
            Vector3 target = _hovered ? _baseScale * hoverScale : _baseScale;
            transform.localScale = Vector3.Lerp(transform.localScale, target, Time.unscaledDeltaTime * scaleSpeed);
        }
    }

    public bool IsNodeAccessible()
    {
        if (Data == null || SkillTreeGraphBuilder1.Instance == null) return false;
        int currentLevel = SkillTreeGraphBuilder1.Instance.GetLevel(this);
        if (currentLevel > 0) return true;

        return SkillTreeGraphBuilder1.Instance.IsParentUnlocked(this) && Data.IsPrerequisiteMet();
    }

    public void Refresh()
    {
        if (Data == null || SkillTreeGraphBuilder1.Instance == null) return;
        SkillTreeGraphBuilder1 manager = SkillTreeGraphBuilder1.Instance;

        int currentLevel = manager.GetLevel(this);
        bool maxed = currentLevel >= Mathf.Max(1, Data.maxLevel);
        bool accessible = IsNodeAccessible();
        bool isUnlocked = currentLevel > 0;

        bool showLockSprite = !accessible && !maxed && lockedSprite != null;

        if (isUnlocked && !_wasUnlockedLastFrame && gameObject.activeInHierarchy)
        {
            TriggerPopEffect();
        }
        _wasUnlockedLastFrame = isUnlocked;

        if (frame != null)
        {
            frame.sprite = showLockSprite ? lockedSprite : Data.icon;

            if (isUnlocked)
                frame.color = unlockedColor;
            else if (accessible)
                frame.color = availableColor;
            else
                frame.color = lockedColor;

            frame.preserveAspect = true;
        }

        if (icon != null) { icon.sprite = null; icon.color = Color.white; }
        if (titleText != null) titleText.text = string.Empty;
        if (levelText != null) levelText.text = string.Empty;

        if (!accessible) _hovered = false;
    }

    public void TriggerPunchEffect()
    {
        if (_punchCoroutine != null) StopCoroutine(_punchCoroutine);
        _punchCoroutine = StartCoroutine(ColorFlashRoutine(new Color(1.4f, 1.4f, 1.4f, 1f), 0.18f));
    }

    public void TriggerPopEffect()
    {
        if (_punchCoroutine != null) StopCoroutine(_punchCoroutine);
        _punchCoroutine = StartCoroutine(ColorFlashRoutine(Color.white, 0.22f));
    }

    private IEnumerator ColorFlashRoutine(Color flashColor, float duration)
    {
        if (frame == null) yield break;

        Color originalColor = frame.color;
        float half = duration * 0.5f;
        float elapsed = 0f;

        while (elapsed < half)
        {
            elapsed += Time.unscaledDeltaTime;
            frame.color = Color.Lerp(originalColor, flashColor, elapsed / half);
            yield return null;
        }

        elapsed = 0f;
        while (elapsed < half)
        {
            elapsed += Time.unscaledDeltaTime;
            frame.color = Color.Lerp(flashColor, originalColor, elapsed / half);
            yield return null;
        }

        frame.color = originalColor;
        _punchCoroutine = null;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (SkillTreeGraphBuilder1.Instance == null) return;

        if (IsNodeAccessible())
        {
            _hovered = true;
            if (SkillTreeGraphTooltip1.Instance != null)
            {
                SkillTreeGraphTooltip1.Instance.Show(this);
            }
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        _hovered = false;
        if (SkillTreeGraphTooltip1.Instance != null)
        {
            SkillTreeGraphTooltip1.Instance.OnNodePointerExit(this);
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left && Data != null)
        {
            if (!IsNodeAccessible())
            {
                if (_punchCoroutine != null) StopCoroutine(_punchCoroutine);
                _punchCoroutine = StartCoroutine(ColorFlashRoutine(new Color(1f, 0.25f, 0.25f, 1f), 0.2f));
                return;
            }

            if (SkillTreeGraphTooltip1.Instance != null)
            {
                SkillTreeGraphTooltip1.Instance.Show(this);
            }
        }
    }

    public Vector2 CenterInContent() => _rect != null ? _rect.anchoredPosition : ((RectTransform)transform).anchoredPosition;

    public Vector2 EdgePointToward(Vector2 targetCenter, float padding)
    {
        RectTransform rect = _rect != null ? _rect : transform as RectTransform;
        Vector2 center = CenterInContent();
        Vector2 delta = targetCenter - center;
        if (rect == null || delta.sqrMagnitude < .0001f) return center;

        float halfWidth = rect.rect.width * Mathf.Abs(rect.localScale.x) * .5f;
        float halfHeight = rect.rect.height * Mathf.Abs(rect.localScale.y) * .5f;
        float tx = Mathf.Abs(delta.x) > .0001f ? halfWidth / Mathf.Abs(delta.x) : float.PositiveInfinity;
        float ty = Mathf.Abs(delta.y) > .0001f ? halfHeight / Mathf.Abs(delta.y) : float.PositiveInfinity;
        float edgeFraction = Mathf.Min(tx, ty);
        return center + delta * edgeFraction + delta.normalized * padding;
    }
}