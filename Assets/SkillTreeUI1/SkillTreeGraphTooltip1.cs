using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class SkillTreeGraphTooltip1 : MonoBehaviour
{
    public static SkillTreeGraphTooltip1 Instance { get; private set; }
    public GameObject container;
    public TextMeshProUGUI title;
    public TextMeshProUGUI description;
    public TextMeshProUGUI level;
    public TextMeshProUGUI cost;
    public Vector2 offset = new Vector2(8f, 8f);

    private RectTransform _rect;
    private RectTransform _canvasRect;
    private Canvas _canvas;
    private SkillTreeGeneratedNode1 _current;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        if (container == null) container = gameObject;
        _rect = container.transform as RectTransform;
        _canvas = GetComponentInParent<Canvas>();
        _canvasRect = _canvas != null ? _canvas.transform as RectTransform : null;
        Hide();
    }

    private void OnDestroy() 
    { 
        if (Instance == this) Instance = null; 
    }

    public void Show(SkillTreeGeneratedNode1 node)
    {
        if (node == null || node.Data == null || SkillTreeGraphBuilder1.Instance == null || container == null) return;
        _current = node;
        SkillData data = node.Data;
        SkillTreeGraphBuilder1 manager = SkillTreeGraphBuilder1.Instance;
        int currentLevel = manager.GetLevel(data);
        int maxLevel = Mathf.Max(1, data.maxLevel);

        if (title != null) title.text = data.skillName;
        if (description != null) description.text = data.description;
        if (level != null) level.text = $"Level {currentLevel}/{maxLevel}";
        
        if (cost != null)
        {
            // 1. Durum: Max Seviye
            if (currentLevel >= maxLevel)
            {
                cost.text = "<color=#00FF66>MAX LEVEL</color>";
            }
            // 2. Durum: Kıyafet Dükkanda Henüz Açılmamış!
            else if (data.IsLaundrySpecificSkill() && !data.IsPrerequisiteMet())
            {
                string laundryName = data.targetLaundry != null ? data.targetLaundry.laundryName : "Clothing";
                cost.text = $"<color=#FF3333>Locked: Unlock {laundryName} First!</color>";
            }
            // 3. Durum: Satın Alınabilir Normal Fiyat (Deterjan Para Birimi)
            else
            {
                int price = manager.GetNextCost(node);
                bool affordable = GameManager.Instance != null && GameManager.Instance.CurrentDetergent >= price;
                cost.text = $"Cost: <color={(affordable ? "#00FFFF" : "#FF4444")}>{price} Detergent</color>";
            }
        }

        container.SetActive(true);
        Position(node);
    }

    public void Hide(SkillTreeGeneratedNode1 requester = null)
    {
        if (requester != null && _current != requester) return;
        _current = null;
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