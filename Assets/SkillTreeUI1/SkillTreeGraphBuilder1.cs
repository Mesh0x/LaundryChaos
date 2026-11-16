using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[DefaultExecutionOrder(-300)]
public sealed class SkillTreeGraphBuilder1 : MonoBehaviour
{
    public static SkillTreeGraphBuilder1 Instance { get; private set; }

    private const string LevelPrefix = "SkillTree_Level_";
    private const string LegacyNodePrefix = "SkillTree_Node_";
    private const string EffectPrefix = "Skill_Effect_";

    [Header("Elle Yerleştirilen UI")]
    [SerializeField] private RectTransform viewport;
    [SerializeField] private RectTransform content;
    [SerializeField] private Transform nodeRoot;

    [Header("Özel Çizgi Görseli (Custom Line Sprite)")]
    [Tooltip("Çizgiler için kullanmak istediğin özel Sprite'ı buraya sürükle")]
    [SerializeField] private Sprite customLineSprite;
    [SerializeField] private float lineThickness = 12f;

    private readonly List<SkillTreeGeneratedNode1> _nodes = new();
    private readonly List<SkillTreeGeneratedConnection1> _connections = new();
    private readonly Dictionary<string, int> _levelsById = new();
    private readonly Dictionary<string, SkillData> _dataById = new();
    
    // Canlı efekt değerleri önbelleği
    private readonly Dictionary<SkillData.SkillEffectType, float> _liveEffectValues = new();
    private static Sprite _whiteSprite;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        if (content == null) content = transform as RectTransform;
        if (viewport == null && content != null) viewport = content.parent as RectTransform;
        if (nodeRoot == null) nodeRoot = content;

        FindManualObjects();
        EnsureConnectionVisuals1(false);
        LoadAllLevels();
        RecalculateEffectTotals(true);
        RefreshAll();
        ConfigureNavigator();
    }

    private void OnEnable()
    {
        UINewLaundryButton.OnLaundryUnlocked += HandleLaundryUnlocked;
        IronManager.OnIronPurchased += HandleExternalUnlockChanged;
        CargoTruckManager.OnTruckPurchased += HandleExternalUnlockChanged;
        PackagingManager.OnPackagingPurchased += HandleExternalUnlockChanged;
        FanManager.OnFanPurchased += HandleExternalUnlockChanged;
        RoomUnlockZone.OnAnyRoomUnlocked += HandleExternalUnlockChanged;
    }

    private void OnDisable()
    {
        UINewLaundryButton.OnLaundryUnlocked -= HandleLaundryUnlocked;
        IronManager.OnIronPurchased -= HandleExternalUnlockChanged;
        CargoTruckManager.OnTruckPurchased -= HandleExternalUnlockChanged;
        PackagingManager.OnPackagingPurchased -= HandleExternalUnlockChanged;
        FanManager.OnFanPurchased -= HandleExternalUnlockChanged;
        RoomUnlockZone.OnAnyRoomUnlocked -= HandleExternalUnlockChanged;
    }

    private void HandleLaundryUnlocked(LaundryData unlockedData)
    {
        RefreshAll();
    }

    private void HandleExternalUnlockChanged()
    {
        RecalculateEffectTotals(false);
        RefreshAll();
    }

    private void Start()
    {
        RecalculateEffectTotals(true);
        RefreshAll();

        if (WashingMachineManager.Instance != null)
        {
            WashingMachineManager.Instance.RefreshAllMachineDisplays();
        }
        
        if (SkillTreeManager.Instance != null)
        {
            SkillTreeManager.Instance.TriggerDataReady();
        }
    }

    public void FindManualObjects()
    {
        _nodes.Clear();
        _connections.Clear();

        if (nodeRoot == null) return;

        foreach (SkillTreeGeneratedNode1 node in nodeRoot.GetComponentsInChildren<SkillTreeGeneratedNode1>(true))
        {
            if (node != null && node.Data != null)
            {
                _nodes.Add(node);
            }
        }

        foreach (SkillTreeGeneratedConnection1 connection in nodeRoot.GetComponentsInChildren<SkillTreeGeneratedConnection1>(true))
        {
            if (connection != null)
            {
                _connections.Add(connection);
            }
        }
    }

    private string GetResolvedSkillID(SkillData data)
    {
        if (data == null) return string.Empty;
        if (!string.IsNullOrWhiteSpace(data.skillID)) return data.skillID;
        return data.effectType.ToString();
    }

    private void LoadAllLevels()
    {
        _levelsById.Clear();
        _dataById.Clear();

        foreach (SkillTreeGeneratedNode1 node in _nodes)
        {
            SkillData data = node.Data;
            if (data == null) continue;

            string id = GetResolvedSkillID(data);
            if (_dataById.ContainsKey(id)) continue;

            string key = LevelPrefix + id;
            int level = PlayerPrefs.GetInt(key, 0);

            string legacyKey = LegacyNodePrefix + node.gameObject.name;
            if (level == 0 && PlayerPrefs.HasKey(legacyKey))
            {
                level = PlayerPrefs.GetInt(legacyKey, 0);
                PlayerPrefs.SetInt(key, level);
            }

            level = Mathf.Clamp(level, 0, Mathf.Max(1, data.maxLevel));
            _levelsById[id] = level;
            _dataById[id] = data;
        }
    }

    private void ConfigureNavigator()
    {
        if (viewport == null || content == null) return;
        SkillTreeGraphNavigator1 navigator = viewport.GetComponent<SkillTreeGraphNavigator1>();
        if (navigator == null) navigator = viewport.gameObject.AddComponent<SkillTreeGraphNavigator1>();
        navigator.viewport = viewport;
        navigator.content = content;
    }

    [ContextMenu("Build / Refresh Graph Visuals")]
    public void BuildGraph()
    {
        FindManualObjects();
        EnsureConnectionVisuals1(!Application.isPlaying);
        LoadAllLevels();
        RecalculateEffectTotals(true);
        RefreshAll();
    }

    public void RefreshConnectionVisuals1() => BuildGraph();

    private void EnsureConnectionVisuals1(bool regenerateGeneratedLines)
    {
        if (regenerateGeneratedLines)
        {
            RemoveGeneratedConnectionVisuals1();
            FindManualObjects();
        }

        var handledPairs = new HashSet<string>(StringComparer.Ordinal);
        foreach (SkillTreeGeneratedConnection1 existing in _connections)
        {
            if (existing == null || existing.from == null || existing.to == null) continue;
            handledPairs.Add(GetPairKey1(existing.from, existing.to));
        }

        foreach (SkillTreeGeneratedNode1 node in _nodes)
        {
            if (node.connectedNodes == null) continue;
            foreach (SkillTreeGeneratedNode1 neighbor in node.connectedNodes)
            {
                if (neighbor == null || neighbor == node) continue;
                string pairKey = GetPairKey1(node, neighbor);
                if (!handledPairs.Add(pairKey)) continue;

                SkillTreeGeneratedConnection1 connection = CreateConnectionVisual1(node, neighbor);
                if (connection != null) _connections.Add(connection);
            }
        }
    }

    private static string GetPairKey1(SkillTreeGeneratedNode1 a, SkillTreeGeneratedNode1 b)
    {
        int first = a.GetInstanceID();
        int second = b.GetInstanceID();
        return first < second ? first + "_" + second : second + "_" + first;
    }

    private SkillTreeGeneratedConnection1 CreateConnectionVisual1(SkillTreeGeneratedNode1 from, SkillTreeGeneratedNode1 to)
    {
        if (content == null || from == null || to == null) return null;

        GameObject lineObject = new GameObject(
            "AutoLink_" + from.name + "_to_" + to.name + "_UI1",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(SkillTreeGeneratedConnection1));

        RectTransform lineRect = (RectTransform)lineObject.transform;
        lineRect.SetParent(content, false);
        lineRect.anchorMin = lineRect.anchorMax = new Vector2(.5f, .5f);
        lineRect.pivot = new Vector2(.5f, .5f);
        lineRect.SetAsFirstSibling();

        Sprite activeSprite = customLineSprite != null ? customLineSprite : GetWhiteSprite1();

        Image track = lineObject.GetComponent<Image>();
        track.sprite = activeSprite;
        track.raycastTarget = false;
        track.color = new Color(.25f, .25f, .25f, .85f);

        GameObject fillObject = new GameObject("ProgressFill_UI1", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        RectTransform fillRect = (RectTransform)fillObject.transform;
        fillRect.SetParent(lineObject.transform, false);
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;

        Image fill = fillObject.GetComponent<Image>();
        fill.sprite = activeSprite;
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = (int)Image.OriginHorizontal.Left;
        fill.fillAmount = 0f;
        fill.color = Color.white;
        fill.raycastTarget = false;

        SkillTreeGeneratedConnection1 connection = lineObject.GetComponent<SkillTreeGeneratedConnection1>();
        connection.from = from;
        connection.to = to;
        connection.image = track;
        connection.fillImage = fill;
        connection.thickness = lineThickness;
        return connection;
    }

    private static Sprite GetWhiteSprite1()
    {
        if (_whiteSprite == null)
            _whiteSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 1f, 1f), new Vector2(.5f, .5f), 1f);
        return _whiteSprite;
    }

    private void RemoveGeneratedConnectionVisuals1()
    {
        if (nodeRoot == null) return;
        SkillTreeGeneratedConnection1[] all = nodeRoot.GetComponentsInChildren<SkillTreeGeneratedConnection1>(true);
        foreach (SkillTreeGeneratedConnection1 connection in all)
        {
            if (connection == null) continue;
#if UNITY_EDITOR
            if (!Application.isPlaying) UnityEditor.Undo.DestroyObjectImmediate(connection.gameObject);
            else Destroy(connection.gameObject);
#else
            Destroy(connection.gameObject);
#endif
        }
    }

    public int GetLevel(SkillData data)
    {
        if (data == null) return 0;
        string id = GetResolvedSkillID(data);
        return _levelsById.TryGetValue(id, out int level) ? level : 0;
    }

    public int GetLevelByEffectType(SkillData.SkillEffectType effectType)
    {
        foreach (KeyValuePair<string, SkillData> pair in _dataById)
        {
            if (pair.Value != null && pair.Value.effectType == effectType)
            {
                return GetLevel(pair.Value);
            }
        }

        foreach (SkillTreeGeneratedNode1 node in _nodes)
        {
            if (node != null && node.Data != null && node.Data.effectType == effectType)
            {
                return GetLevel(node.Data);
            }
        }

        return 0;
    }

    public int GetLevel(SkillTreeGeneratedNode1 node) => node != null ? GetLevel(node.Data) : 0;

    public bool CanUnlock(SkillData data)
    {
        if (data == null) return false;
        foreach (SkillTreeGeneratedNode1 node in _nodes)
        {
            if (node != null && node.Data == data && CanUnlock(node)) return true;
        }
        return false;
    }

    public bool TryUnlock(SkillData data)
    {
        if (data == null) return false;
        foreach (SkillTreeGeneratedNode1 node in _nodes)
        {
            if (node != null && node.Data == data && CanUnlock(node))
            {
                return TryUnlock(node);
            }
        }
        return false;
    }

    public bool CanUnlock(SkillTreeGeneratedNode1 node)
    {
        if (node == null || node.Data == null) return false;

        // Oda, makine, kamyon, ütü ve kıyafet ön koşullarını kontrol et
        if (!node.Data.IsPrerequisiteMet())
            return false;

        int currentLevel = GetLevel(node);
        int maxLvl = Mathf.Max(1, node.Data.maxLevel);
        if (currentLevel >= maxLvl) return false;

        return IsParentUnlocked(node);
    }

    public bool IsParentUnlocked(SkillTreeGeneratedNode1 node)
    {
        if (node == null) return false;
        if (!node.Data.IsPrerequisiteMet()) return false;
        if (GetLevel(node) > 0) return true;

        bool hasIncomingConnection = false;

        foreach (SkillTreeGeneratedConnection1 connection in _connections)
        {
            if (connection == null || connection.from == null || connection.to == null) continue;
            if (connection.to != node) continue;
            
            hasIncomingConnection = true;
            if (GetLevel(connection.from) > 0) return true;
        }

        if (!hasIncomingConnection)
        {
            foreach (SkillTreeGeneratedNode1 potentialParent in _nodes)
            {
                if (potentialParent == null || potentialParent == node || potentialParent.connectedNodes == null) continue;
                if (potentialParent.connectedNodes.Contains(node))
                {
                    hasIncomingConnection = true;
                    if (GetLevel(potentialParent) > 0) return true;
                }
            }
        }

        return !hasIncomingConnection;
    }

    public int GetNextCost(SkillTreeGeneratedNode1 node)
    {
        if (node == null || node.Data == null) return 0;
        SkillData data = node.Data;

        if (data.freeUnlockInEditor) return 0;

        int level = GetLevel(data);
        if (level >= Mathf.Max(1, data.maxLevel)) return 0;

        if (data.costs != null && level < data.costs.Length)
            return Mathf.Max(0, data.costs[level]);

        return data.baseCost > 0 ? data.baseCost : 50;
    }

    public bool TryUnlock(SkillTreeGeneratedNode1 node)
    {
        if (!CanUnlock(node)) return false;

        SkillData data = node.Data;
        int cost = GetNextCost(node);
        
        bool isFree = data.freeUnlockInEditor || cost <= 0;

        if (!isFree && GameManager.Instance != null)
        {
            if (!GameManager.Instance.SpendDetergent(cost))
                return false;
        }

        string id = GetResolvedSkillID(data);
        int newLevel = GetLevel(data) + 1;
        _levelsById[id] = newLevel;
        _dataById[id] = data;
        PlayerPrefs.SetInt(LevelPrefix + id, newLevel);

        RecalculateEffectTotals(true);
        RefreshAll();
        
        if (SoundManager.Instance != null) SoundManager.Instance.PlayUpgradeSound();
        if (WashingMachineManager.Instance != null)
        {
            WashingMachineManager.Instance.RefreshAllMachineDisplays();
        }

        if (data != null && data.effectType == SkillData.SkillEffectType.CrowCount && CrowManager.Instance != null)
        {
            CrowManager.Instance.UpdateCrowCount();
        }

        if (SkillTreeGraphTooltip1.Instance != null)
        {
            SkillTreeGraphTooltip1.Instance.Show(node);
        }
// Toplam Skill Açma Sayısını 1 arttırır
QuestManager.Instance?.NotifyProgress(QuestObjectiveType.UnlockAnySkillCount, 1);
// Özel bir skill'se onu haberdar et
QuestManager.Instance?.NotifySpecificSkillUnlocked(data.effectType);
        return true;
    }

    public float GetTotalCalculatedEffectValue(SkillData.SkillEffectType effectType)
    {
        if (_liveEffectValues.TryGetValue(effectType, out float val))
        {
            return val;
        }
        return PlayerPrefs.GetFloat(EffectPrefix + effectType + "_Float", PlayerPrefs.GetInt(EffectPrefix + effectType, 0));
    }

    private void RecalculateEffectTotals(bool save)
    {
        _liveEffectValues.Clear();

        foreach (KeyValuePair<string, int> pair in _levelsById)
        {
            if (pair.Value <= 0 || !_dataById.TryGetValue(pair.Key, out SkillData data) || data == null) continue;

            float effectValue = data.CalculateTotalValue(pair.Value);

            _liveEffectValues.TryGetValue(data.effectType, out float current);
            _liveEffectValues[data.effectType] = current + effectValue;
        }

        foreach (SkillData.SkillEffectType type in Enum.GetValues(typeof(SkillData.SkillEffectType)))
        {
            _liveEffectValues.TryGetValue(type, out float totalVal);
            
            string baseKey = EffectPrefix + type;
            PlayerPrefs.SetFloat(baseKey + "_Float", totalVal);
            PlayerPrefs.SetInt(baseKey, Mathf.RoundToInt(totalVal));
        }

        if (save) PlayerPrefs.Save();

        if (SkillTreeManager.Instance != null)
        {
            SkillTreeManager.Instance.TriggerDataReady();
        }
    }

    public float GetLaundryIncomeBonus(LaundryData laundry)
    {
        if (laundry == null || !laundry.isUnlocked) return 0f;

        float totalBonus = 0f;

        foreach (SkillTreeGeneratedNode1 node in _nodes)
        {
            if (node != null && node.Data != null && GetLevel(node) > 0)
            {
                SkillData skill = node.Data;
                bool directMatch = (skill.targetLaundry == laundry);
                bool enumMatch = IsSkillMatchingLaundry(skill.effectType, laundry.name);

                if (directMatch || enumMatch)
                {
                    totalBonus += skill.CalculateTotalValue(GetLevel(node));
                }
            }
        }
        return totalBonus;
    }

    private bool IsSkillMatchingLaundry(SkillData.SkillEffectType effectType, string laundryName)
    {
        string lower = laundryName.ToLower();
        return effectType switch
        {
            SkillData.SkillEffectType.SockIncomeMultiplier      => lower.Contains("sock") || lower.Contains("corap"),
            SkillData.SkillEffectType.TShirtIncomeMultiplier    => lower.Contains("tshirt") || lower.Contains("tisort"),
            SkillData.SkillEffectType.HatIncomeMultiplier       => lower.Contains("hat") || lower.Contains("sapka"),
            SkillData.SkillEffectType.PantIncomeMultiplier      => lower.Contains("pant"),
            SkillData.SkillEffectType.PillowIncomeMultiplier    => lower.Contains("pillow") || lower.Contains("yastik"),
            SkillData.SkillEffectType.BriefIncomeMultiplier     => lower.Contains("brief") || lower.Contains("boxer"),
            SkillData.SkillEffectType.ShortIncomeMultiplier     => lower.Contains("short") || lower.Contains("sort"),
            SkillData.SkillEffectType.SkirtGirlIncomeMultiplier => lower.Contains("skirt") || lower.Contains("etek"),
            SkillData.SkillEffectType.TigerPostIncomeMultiplier => lower.Contains("tiger") || lower.Contains("post") || lower.Contains("pelt"),
            _ => false
        };
    }

    public void RefreshAll()
    {
        foreach (SkillTreeGeneratedNode1 node in _nodes)
            if (node != null) node.Refresh();
    }

    [ContextMenu("Reset Skill Tree Graph Data 1")]
    public void ResetGraphData()
    {
        FindManualObjects();

        foreach (SkillTreeGeneratedNode1 node in _nodes)
        {
            SkillData data = node.Data;
            if (data == null) continue;

            string id = GetResolvedSkillID(data);
            if (!string.IsNullOrWhiteSpace(id))
            {
                PlayerPrefs.DeleteKey(LevelPrefix + id);
                for (int c = 0; c < 50; c++) PlayerPrefs.DeleteKey(LevelPrefix + id + "_Node_" + c);
                _levelsById[id] = 0;
            }

            PlayerPrefs.DeleteKey(LegacyNodePrefix + node.gameObject.name);
        }

        foreach (SkillData.SkillEffectType type in Enum.GetValues(typeof(SkillData.SkillEffectType)))
        {
            PlayerPrefs.DeleteKey(EffectPrefix + type);
            PlayerPrefs.DeleteKey(EffectPrefix + type + "_Float");
        }

        PlayerPrefs.Save();
        RecalculateEffectTotals(true);
        RefreshAll();

        if (WashingMachineManager.Instance != null)
        {
            WashingMachineManager.Instance.RefreshAllMachineDisplays();
        }

        Debug.Log("<color=green>[SKILL TREE]</color> TÜM yetenek kayıtları sıfırlandı!");
    }
}