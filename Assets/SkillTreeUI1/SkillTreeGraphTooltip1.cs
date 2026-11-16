using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class SkillTreeGraphTooltip1 : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public static SkillTreeGraphTooltip1 Instance { get; private set; }

    [Header("UI Paneli")]
    public GameObject container;
    public Vector2 offset = new Vector2(8f, 8f);

    [Header("Metin Alanları")]
    public TextMeshProUGUI title;
    public TextMeshProUGUI description;
    public TextMeshProUGUI level;
    public TextMeshProUGUI cost;

    [Header("Skill İkonu")]
    public Image skillIcon;

    [Header("Yükseltme / Satın Alma Butonu")]
    public Button upgradeButton;
    public TextMeshProUGUI upgradeButtonText;

    private RectTransform _rect;
    private RectTransform _canvasRect;
    private Canvas _canvas;
    private SkillTreeGeneratedNode1 _current;

    private bool _isPointerOverTooltip = false;
    private Coroutine _hideDelayCoroutine;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        if (container == null) container = gameObject;
        _rect = container.transform as RectTransform;
        _canvas = GetComponentInParent<Canvas>();
        _canvasRect = _canvas != null ? _canvas.transform as RectTransform : null;

        BindButtonListener();
        Hide();
    }

    private void OnEnable()
    {
        LocalizationManager.OnLanguageChanged += HandleLanguageChanged;
    }

    private void OnDisable()
    {
        LocalizationManager.OnLanguageChanged -= HandleLanguageChanged;
    }

    private void HandleLanguageChanged()
    {
        if (container != null && container.activeInHierarchy && _current != null)
        {
            UpdateContent();
        }
    }

    private void BindButtonListener()
    {
        if (upgradeButton != null)
        {
            upgradeButton.onClick.RemoveListener(OnUpgradeButtonClicked);
            upgradeButton.onClick.AddListener(OnUpgradeButtonClicked);
        }
    }

    private void OnDestroy() 
    { 
        if (Instance == this) Instance = null; 
    }

    public void Show(SkillTreeGeneratedNode1 node)
    {
        if (node == null || node.Data == null || SkillTreeGraphBuilder1.Instance == null || container == null) return;

        if (!node.IsNodeAccessible())
        {
            Hide();
            return;
        }

        if (_hideDelayCoroutine != null)
        {
            StopCoroutine(_hideDelayCoroutine);
            _hideDelayCoroutine = null;
        }

        _current = node;

        BindButtonListener();
        UpdateContent();

        container.SetActive(true);
        Position(node);
    }

    public void UpdateContent()
    {
        if (_current == null || _current.Data == null || SkillTreeGraphBuilder1.Instance == null) return;

        SkillData data = _current.Data;
        SkillTreeGraphBuilder1 manager = SkillTreeGraphBuilder1.Instance;
        int currentLevel = manager.GetLevel(data);
        int maxLevel = Mathf.Max(1, data.maxLevel);

        if (title != null) title.text = data.LocalizedName;
        if (description != null) description.text = data.LocalizedDescription;
        if (level != null) level.text = Loc.Format("code_skilltreegraphtooltip1", currentLevel, maxLevel);

        if (skillIcon != null)
        {
            if (data.icon != null)
            {
                skillIcon.sprite = data.icon;
                skillIcon.gameObject.SetActive(true);
            }
            else
            {
                skillIcon.gameObject.SetActive(false);
            }
        }

        bool isMax = currentLevel >= maxLevel;
        bool canUnlock = manager.CanUnlock(_current);
        bool isLocked = !isMax && !canUnlock; 

        int price = manager.GetNextCost(_current);
        bool canAfford = GameManager.Instance != null && GameManager.Instance.CurrentDetergent >= price;

        if (isMax)
        {
            if (cost != null) cost.text = Loc.Get("code_skilltreegraphtooltip1_2");
            SetButton(false, Loc.Get("code_gamemanagerui_9"));
        }
        else if (isLocked)
        {
            if (data.IsLaundrySpecificSkill() && data.targetLaundry != null && !data.targetLaundry.isUnlocked)
            {
                string localizedLaundry = GetLocalizedLaundryName(data.targetLaundry);
                if (cost != null) cost.text = Loc.Format("code_skilltreegraphtooltip1_3", localizedLaundry);
            }
            else
            {
                if (cost != null) cost.text = Loc.Get("code_skilltreegraphtooltip1_4");
            }
            SetButton(false, Loc.Get("code_gamemanagerui_10"));
        }
        else
        {
            if (cost != null)
            {
                string colorHex = canAfford ? "#00FFFF" : "#FF4444";
                cost.text = $"<color={colorHex}>{price}</color>";
            }
            SetButton(canAfford, canAfford ? Loc.Get("ui_text_tmp") : Loc.Get("code_gamemanagerui_10"));
        }
    }

    private static string GetLocalizedLaundryName(LaundryData laundry)
    {
        if (laundry == null) return string.Empty;
        string clean = Regex.Replace(laundry.name.Trim().ToLowerInvariant(), @"[^a-z0-9]+", "_").Trim('_');
        if (clean.Length > 32) clean = clean.Substring(0, 32).TrimEnd('_');
        string key = $"so_laundrydata_{clean}_laundryname";
        string translated = Loc.Get(key);
        return translated == key ? laundry.laundryName : translated;
    }

    private void SetButton(bool interactable, string btnText)
    {
        if (upgradeButton != null) upgradeButton.interactable = interactable;
        if (upgradeButtonText != null) upgradeButtonText.text = btnText;
    }

    public void OnUpgradeButtonClicked()
    {
        if (_current == null || SkillTreeGraphBuilder1.Instance == null) return;

        bool success = SkillTreeGraphBuilder1.Instance.TryUnlock(_current);

        if (success)
        {
            _current.TriggerPunchEffect();
            UpdateContent();
        }
    }

    public void OnNodePointerExit(SkillTreeGeneratedNode1 node)
    {
        if (_current != node) return;
        if (_hideDelayCoroutine != null) StopCoroutine(_hideDelayCoroutine);
        _hideDelayCoroutine = StartCoroutine(DelayedHideRoutine());
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        _isPointerOverTooltip = true;
        if (_hideDelayCoroutine != null)
        {
            StopCoroutine(_hideDelayCoroutine);
            _hideDelayCoroutine = null;
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        _isPointerOverTooltip = false;
        if (_hideDelayCoroutine != null) StopCoroutine(_hideDelayCoroutine);
        _hideDelayCoroutine = StartCoroutine(DelayedHideRoutine());
    }

    private System.Collections.IEnumerator DelayedHideRoutine()
    {
        yield return new WaitForSecondsRealtime(0.25f);
        if (!_isPointerOverTooltip)
        {
            Hide();
        }
        _hideDelayCoroutine = null;
    }

    public void Hide(SkillTreeGeneratedNode1 requester = null)
    {
        if (requester != null && _current != requester) return;
        _current = null;
        _isPointerOverTooltip = false;
        if (container != null) container.SetActive(false);
    }

    private void Position(SkillTreeGeneratedNode1 node)
    {
        if (_rect == null || node == null) return;
        RectTransform nodeRect = node.transform as RectTransform;
        if (nodeRect == null) return;

        if (_canvas == null)
        {
            _canvas = GetComponentInParent<Canvas>();
            if (_canvas != null) _canvas = _canvas.rootCanvas;
        }

        _canvasRect = _canvas != null ? _canvas.transform as RectTransform : null;

        _rect.SetAsLastSibling();
        _rect.pivot = new Vector2(1f, 1f);

        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(_rect);

        _rect.position = nodeRect.position;

        Vector3 localPos = _rect.localPosition;
        localPos.x -= offset.x;
        localPos.y -= offset.y;
        localPos.z = 0f;
        _rect.localPosition = localPos;

        if (_canvasRect != null)
        {
            Vector3[] tooltipCorners = new Vector3[4];
            _rect.GetWorldCorners(tooltipCorners);
            Vector3[] canvasCorners = new Vector3[4];
            _canvasRect.GetWorldCorners(canvasCorners);

            if (tooltipCorners[0].x < canvasCorners[0].x)
            {
                float diff = canvasCorners[0].x - tooltipCorners[0].x;
                _rect.position += new Vector3(diff + 10f, 0f, 0f);
            }

            if (tooltipCorners[0].y < canvasCorners[0].y)
            {
                float diff = canvasCorners[0].y - tooltipCorners[0].y;
                _rect.position += new Vector3(0f, diff + 10f, 0f);
            }
        }
    }
}