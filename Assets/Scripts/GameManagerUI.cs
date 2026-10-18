using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class GameManagerUI : MonoBehaviour
{
    [Header("UI Text References")]
    [SerializeField] private TextMeshProUGUI cashText;
    [SerializeField] private TextMeshProUGUI detergentText; 

    [Header("Character Purchase UI")]
    [SerializeField] private Button characterPurchaseButton;
    [SerializeField] private TextMeshProUGUI characterCostText; 
    private int _currentCharacterCost = 0;
    private Vector3 _charButtonOriginalPos;
    private Color _charButtonOriginalTextColor = Color.white;
    private Coroutine _charFeedbackCoroutine;

    [Header("Baby Purchase UI")]
    [SerializeField] private Button babyPurchaseButton;
    [SerializeField] private TextMeshProUGUI babyCostText;
    private int _currentBabyCost = 0;
    private Vector3 _babyButtonOriginalPos;
    private Color _babyButtonOriginalTextColor = Color.white;
    private Coroutine _babyFeedbackCoroutine;

    [Header("Girl Purchase UI")]
    [SerializeField] private Button girlPurchaseButton;
    [SerializeField] private TextMeshProUGUI girlCostText;
    private int _currentGirlCost = 0;
    private Vector3 _girlButtonOriginalPos;
    private Color _girlButtonOriginalTextColor = Color.white;
    private Coroutine _girlFeedbackCoroutine;

    [Header("Tiger Purchase UI")]
    [SerializeField] private Button tigerPurchaseButton;
    [SerializeField] private TextMeshProUGUI tigerCostText;
    private int _currentTigerCost = 0;
    private Vector3 _tigerButtonOriginalPos;
    private Color _tigerButtonOriginalTextColor = Color.white;
    private Coroutine _tigerFeedbackCoroutine;

    [Header("Basket Upgrade UI")]
    [SerializeField] private Button basketUpgradeButton;
    [SerializeField] private TextMeshProUGUI basketUpgradeCostText;
    private int _currentBasketUpgradeCost = 0;
    private Vector3 _basketButtonOriginalPos;
    private Color _basketButtonOriginalTextColor = Color.white;   
    private Coroutine _basketFeedbackCoroutine;

    [Header("Detergent Upgrade UI")]
    [SerializeField] private Button detergentUpgradeButton;
    [SerializeField] private TextMeshProUGUI detergentCostText;
    [SerializeField] private TextMeshProUGUI detergentLevelText; 
    private int _currentDetergentCost = 0;
    private Vector3 _detergentButtonOriginalPos;
    private Color _detergentButtonOriginalTextColor = Color.green;
    private Coroutine _detergentFeedbackCoroutine;

    [Header("Bot Upgrade UI")]
    [SerializeField] private Button botUpgradeButton;
    [SerializeField] private TextMeshProUGUI botCostText;
    private int _currentBotCost = 0;
    private Vector3 _botButtonOriginalPos;
    private Color _botButtonOriginalTextColor = Color.white;
    private Coroutine _botFeedbackCoroutine;

    [Header("Machine Purchase UI")]
    [SerializeField] private Button buyMachineButton;
    [SerializeField] private TextMeshProUGUI buyMachineCostText;
    [SerializeField] private GameObject machineLockOverlay; 
    [SerializeField] private int baseMachineCost = 1500;
    [SerializeField] private float machineCostMultiplier = 1.6f;
    private int _currentMachineCost = 0;
    private Coroutine _machineFeedbackCoroutine;
    private Vector3 _machineButtonOriginalPos;
    private Color _machineButtonOriginalTextColor = Color.white;

    public GameObject SkillBack;

    [Header("Skill Tree Toggle & Close Buttons")]
    [SerializeField] private Button skillTreeToggleButton;
    [SerializeField] private TextMeshProUGUI skillTreeToggleButtonText;
    [SerializeField] private Button skillTreeCloseButton; 
    [SerializeField] private string skillTreeOpenText = "Skills (S)";
    [SerializeField] private string skillTreeCloseText = "Close (S)";

    [Header("Stats UI References")]
    [SerializeField] private TextMeshProUGUI playTimeText;           
    [SerializeField] private TextMeshProUGUI totalCollectedText;     

    [Header("Level & XP UI References (Optional)")]
    [SerializeField] private TextMeshProUGUI levelText; 

    [Header("New Laundry Draw UI")]
    [SerializeField] private Button drawLaundryButton;
    [SerializeField] private TextMeshProUGUI drawLaundryButtonText;
    [SerializeField] private ThrowLaundry throwLaundry;
    [SerializeField] private int baseDrawCost = 100;
    [SerializeField] private float drawCostMultiplier = 1.3f;
    [SerializeField] private string saveKey = "LaundryUnlock_Count";

    [Header("Feedback (Sarsıntı ve Renk) Ayarları")]
    [SerializeField] private Color notEnoughColor = Color.red;
    [SerializeField] private Color successColor = new Color(0.2f, 1f, 0.2f, 1f);
    [SerializeField] private float shakeDuration = 0.4f;
    [SerializeField] private float shakeMagnitude = 8f;

    [Header("Swipe Panel Settings")]
    [SerializeField] private RectTransform shopSkillPanel;
    [SerializeField] private float openXPosition = 0f;
    [SerializeField] private float closedXPosition = 400f;
    [SerializeField] private float swipeSpeed = 10f;

    [Header("Skill Tree Panel Visibility")]
    [SerializeField] private GameObject skillTreePanel;
    
    [SerializeField] public bool _isSkillPanelOpen = false;

    private bool _isPanelOpen = true;
    private Coroutine _swipeCoroutine;

    private int _unlockCount = 0;
    private Vector3 _drawButtonOriginalPos;
    private Color _drawButtonOriginalTextColor = Color.green;
    private Coroutine _drawFeedbackCoroutine;

    private void Awake()
    {
        DisableButtonNavigation(characterPurchaseButton);
        DisableButtonNavigation(basketUpgradeButton);
        DisableButtonNavigation(detergentUpgradeButton);
        DisableButtonNavigation(drawLaundryButton);
        DisableButtonNavigation(botUpgradeButton);
        DisableButtonNavigation(tigerPurchaseButton);
        DisableButtonNavigation(babyPurchaseButton);
        DisableButtonNavigation(girlPurchaseButton);
        DisableButtonNavigation(buyMachineButton);
        DisableButtonNavigation(skillTreeToggleButton);
        DisableButtonNavigation(skillTreeCloseButton);
    }

    private void DisableButtonNavigation(Button btn)
    {
        if (btn == null) return;
        Navigation nav = btn.navigation;
        nav.mode = Navigation.Mode.None;
        btn.navigation = nav;
    }

    void Start()
    {
        if (GameManager.Instance != null)
        {
            UpdateCashUI(GameManager.Instance.CurrentCash);
            UpdateDetergentUI_Counter(GameManager.Instance.CurrentDetergent);
            UpdateTotalCollectedUI(GameManager.Instance.TotalLaundriesCollected);
        }

        if (characterPurchaseButton != null)
        {
            _charButtonOriginalPos = characterPurchaseButton.transform.localPosition;
            characterPurchaseButton.onClick.RemoveListener(OnCharacterPurchaseButtonClick);
            characterPurchaseButton.onClick.AddListener(OnCharacterPurchaseButtonClick);
        }
        if (characterCostText != null) _charButtonOriginalTextColor = characterCostText.color;

        if (tigerPurchaseButton != null)
        {
            _tigerButtonOriginalPos = tigerPurchaseButton.transform.localPosition;
            tigerPurchaseButton.onClick.RemoveListener(OnTigerPurchaseButtonClick);
            tigerPurchaseButton.onClick.AddListener(OnTigerPurchaseButtonClick);
        }
        if (tigerCostText != null) _tigerButtonOriginalTextColor = tigerCostText.color;

        if (babyPurchaseButton != null)
        {
            _babyButtonOriginalPos = babyPurchaseButton.transform.localPosition;
            babyPurchaseButton.onClick.RemoveListener(OnBabyPurchaseButtonClick);
            babyPurchaseButton.onClick.AddListener(OnBabyPurchaseButtonClick);
        }
        if (babyCostText != null) _babyButtonOriginalTextColor = babyCostText.color;

        if (girlPurchaseButton != null)
        {
            _girlButtonOriginalPos = girlPurchaseButton.transform.localPosition;
            girlPurchaseButton.onClick.RemoveListener(OnGirlPurchaseButtonClick);
            girlPurchaseButton.onClick.AddListener(OnGirlPurchaseButtonClick);
        }
        if (girlCostText != null) _girlButtonOriginalTextColor = girlCostText.color;

        if (basketUpgradeButton != null)
        {
            _basketButtonOriginalPos = basketUpgradeButton.transform.localPosition;
            basketUpgradeButton.onClick.RemoveListener(OnBasketUpgradeButtonClick);
            basketUpgradeButton.onClick.AddListener(OnBasketUpgradeButtonClick);
        }
        if (basketUpgradeCostText != null) _basketButtonOriginalTextColor = basketUpgradeCostText.color;

        if (detergentUpgradeButton != null)
        {
            _detergentButtonOriginalPos = detergentUpgradeButton.transform.localPosition;
            detergentUpgradeButton.onClick.RemoveListener(OnDetergentUpgradeButtonClick);
            detergentUpgradeButton.onClick.AddListener(OnDetergentUpgradeButtonClick);
        }
        if (detergentCostText != null) _detergentButtonOriginalTextColor = detergentCostText.color;

        if (botUpgradeButton != null)
        {
            _botButtonOriginalPos = botUpgradeButton.transform.localPosition;
            botUpgradeButton.onClick.RemoveListener(OnBotUpgradeButtonClick);
            botUpgradeButton.onClick.AddListener(OnBotUpgradeButtonClick);
        }
        if (botCostText != null) _botButtonOriginalTextColor = botCostText.color;

        if (buyMachineButton != null)
        {
            _machineButtonOriginalPos = buyMachineButton.transform.localPosition;
            buyMachineButton.onClick.RemoveListener(OnBuyMachineButtonClick);
            buyMachineButton.onClick.AddListener(OnBuyMachineButtonClick);
        }
        if (buyMachineCostText != null) _machineButtonOriginalTextColor = buyMachineCostText.color;

        if (drawLaundryButton != null)
        {
            _drawButtonOriginalPos = drawLaundryButton.transform.localPosition;
            drawLaundryButton.onClick.RemoveListener(OnDrawLaundryButtonClick);
            drawLaundryButton.onClick.AddListener(OnDrawLaundryButtonClick);
        }
        if (drawLaundryButtonText != null) _drawButtonOriginalTextColor = drawLaundryButtonText.color;

        if (throwLaundry == null)
            throwLaundry = FindFirstObjectByType<ThrowLaundry>();

        _unlockCount = PlayerPrefs.GetInt(saveKey, 0);

        ForceRefreshAllData();
        StartCoroutine(RefreshAllCostsNextFrameRoutine());

        if (shopSkillPanel != null)
        {
            Vector2 pos = shopSkillPanel.anchoredPosition;
            pos.x = openXPosition;
            shopSkillPanel.anchoredPosition = pos;
            _isPanelOpen = true;
        }

        if (skillTreeToggleButton != null)
        {
            skillTreeToggleButton.onClick.RemoveListener(SkillTreeController);
            skillTreeToggleButton.onClick.AddListener(SkillTreeController);
        }

        if (skillTreeCloseButton != null)
        {
            skillTreeCloseButton.onClick.RemoveListener(CloseSkillTree);
            skillTreeCloseButton.onClick.AddListener(CloseSkillTree);
        }

        _isSkillPanelOpen = false;
        if (SkillBack != null) SkillBack.SetActive(false);
        UpdateSkillTreeToggleButtonUI();
    }

    private void ForceRefreshAllData()
    {
        int charCost = CharacterManager.Instance != null 
            ? CharacterManager.Instance.GetCurrentCost("Worker") 
            : 150;
        UpdateCharacterCostUI(charCost);

        int tigerCost = CharacterManager.Instance != null 
            ? CharacterManager.Instance.GetCurrentCost("Tiger") 
            : 300;
        UpdateTigerCostUI(tigerCost);

        int babyCost = CharacterManager.Instance != null 
            ? CharacterManager.Instance.GetCurrentCost("Baby") 
            : 400;
        UpdateBabyCostUI(babyCost);

        int girlCost = CharacterManager.Instance != null 
            ? CharacterManager.Instance.GetCurrentCost("Girl") 
            : 600;
        UpdateGirlCostUI(girlCost);

        int basketCost = BasketManager.Instance != null 
            ? BasketManager.Instance.CurrentUpgradeCost 
            : PlayerPrefs.GetInt("BasketUpgrade_Cost", 60);
        int basketCap = BasketManager.Instance != null 
            ? BasketManager.Instance.BasketMaxCapacity 
            : PlayerPrefs.GetInt("BasketCapacity", 10);
        UpdateBasketUpgradeUI(basketCap, basketCost);

        int detLevel = DetergentManager.Instance != null 
            ? DetergentManager.Instance.CurrentLevel 
            : PlayerPrefs.GetInt("Detergent_Upgrade_Level", 0);
        int detCost = DetergentManager.Instance != null 
            ? DetergentManager.Instance.GetCurrentCost() 
            : Mathf.RoundToInt(60 * Mathf.Pow(1.32f, detLevel));
        UpdateDetergentUI(detLevel, detCost);

        if (BotManager.Instance != null)
        {
            BotManager.Instance.TriggerStateUpdate();
        }

        UpdateDrawLaundryUI();
        UpdateMachineShopUI();
    }

    private IEnumerator RefreshAllCostsNextFrameRoutine()
    {
        yield return null;
        ForceRefreshAllData();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.M)) ToggleShopPanel();
        if (Input.GetKeyDown(KeyCode.S)) SkillTreeController();
        if (Input.GetKeyDown(KeyCode.Escape) && _isSkillPanelOpen) CloseSkillTree();

        if (playTimeText != null && GameManager.Instance != null)
        {
            float time = GameManager.Instance.TotalPlayTime;
            int hours = (int)(time / 3600);
            int minutes = (int)((time % 3600) / 60);
            int seconds = (int)(time % 60);

            if (hours > 0) playTimeText.text = $"{hours:00}:{minutes:00}:{seconds:00}";
            else playTimeText.text = $"{minutes:00}:{seconds:00}";
        }
    }

    void OnEnable()
    {
        GameManager.OnCashChanged += UpdateCashUI;
        GameManager.OnDetergentChanged += UpdateDetergentUI_Counter; 
        GameManager.OnTotalCollectedChanged += UpdateTotalCollectedUI;
        LevelManager.OnXPChanged += UpdateXpUI;
        BasketManager.OnBasketUpgraded += UpdateBasketUpgradeUI;
        DetergentManager.OnDetergentUpgraded += UpdateDetergentUI;
        BotManager.OnBotUpgradeStateChanged += UpdateBotUI;
        CharacterManager.OnAnyCharacterCostChanged += HandleCharacterCostChanged;
        SkillTreeManager.OnSkillDataReady += UpdateMachineShopUI;
    }

    void OnDisable()
    {
        GameManager.OnCashChanged -= UpdateCashUI;
        GameManager.OnDetergentChanged -= UpdateDetergentUI_Counter;
        GameManager.OnTotalCollectedChanged -= UpdateTotalCollectedUI;
        LevelManager.OnXPChanged -= UpdateXpUI;
        BasketManager.OnBasketUpgraded -= UpdateBasketUpgradeUI;
        DetergentManager.OnDetergentUpgraded -= UpdateDetergentUI;
        BotManager.OnBotUpgradeStateChanged -= UpdateBotUI;
        CharacterManager.OnAnyCharacterCostChanged -= HandleCharacterCostChanged;
        SkillTreeManager.OnSkillDataReady -= UpdateMachineShopUI;
    }

    private void HandleCharacterCostChanged(string typeId, int newCost)
    {
        if (typeId == "Worker") UpdateCharacterCostUI(newCost);
        else if (typeId == "Tiger") UpdateTigerCostUI(newCost);
        else if (typeId == "Baby") UpdateBabyCostUI(newCost);
        else if (typeId == "Girl") UpdateGirlCostUI(newCost);
    }

    private void UpdateCashUI(int newCashAmount)
    {
        if (cashText != null) cashText.text = $"{newCashAmount}$";
    }

    private void UpdateDetergentUI_Counter(int newDetergentAmount)
    {
        if (detergentText != null) detergentText.text = $"{newDetergentAmount}";
    }

    private void UpdateTotalCollectedUI(int totalCount)
    {
        if (totalCollectedText != null) totalCollectedText.text = $"Collected: {totalCount}";
    }

    private void UpdateCharacterCostUI(int newCost)
    {
        _currentCharacterCost = newCost;
        if (characterCostText != null && _charFeedbackCoroutine == null)
        {
            characterCostText.color = _charButtonOriginalTextColor;
            characterCostText.text = $"${newCost}";
        }
    }

    private void UpdateTigerCostUI(int newCost)
    {
        _currentTigerCost = newCost;
        if (tigerCostText != null && _tigerFeedbackCoroutine == null)
        {
            tigerCostText.color = _tigerButtonOriginalTextColor;
            tigerCostText.text = $"${newCost}";
        }
    }

    private void UpdateBabyCostUI(int newCost)
    {
        _currentBabyCost = newCost;
        if (babyCostText != null && _babyFeedbackCoroutine == null)
        {
            babyCostText.color = _babyButtonOriginalTextColor;
            babyCostText.text = $"${newCost}";
        }
    }

    private void UpdateGirlCostUI(int newCost)
    {
        _currentGirlCost = newCost;
        if (girlCostText != null && _girlFeedbackCoroutine == null)
        {
            girlCostText.color = _girlButtonOriginalTextColor;
            girlCostText.text = $"${newCost}";
        }
    }

    private void UpdateXpUI(int totalXP)
    {
        if (levelText != null) levelText.text = $"XP: {totalXP}";
    }

    private void UpdateBasketUpgradeUI(int currentCapacity, int newCost)
    {
        _currentBasketUpgradeCost = newCost;
        if (basketUpgradeCostText != null && _basketFeedbackCoroutine == null)
        {
            basketUpgradeCostText.color = _basketButtonOriginalTextColor;
            basketUpgradeCostText.text = $"${newCost}";
        }
    }

    private void UpdateDetergentUI(int currentLevel, int nextCost)
    {
        _currentDetergentCost = nextCost;
        if (detergentCostText != null && _detergentFeedbackCoroutine == null)
        {
            detergentCostText.color = _detergentButtonOriginalTextColor;
            detergentCostText.text = $"${nextCost}";
        }
        if (detergentLevelText != null)
        {
            float bonusPct = currentLevel * 2.5f;
            detergentLevelText.text = bonusPct > 0 ? $"+%{bonusPct:F1} Wash" : "Lvl 0 (+%0)";
        }
    }

    private void UpdateBotUI(int cost, string displayText, bool interactable)
    {
        _currentBotCost = cost;
        if (botCostText != null && _botFeedbackCoroutine == null)
        {
            botCostText.color = _botButtonOriginalTextColor;
            botCostText.text = displayText;
        }

        if (botUpgradeButton != null)
        {
            botUpgradeButton.interactable = interactable;
        }
    }

    private void DeselectClickedButton()
    {
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    private int GetCurrentDrawCost()
    {
        return Mathf.RoundToInt(baseDrawCost * Mathf.Pow(drawCostMultiplier, _unlockCount));
    }

    private List<LaundryData> GetLockedLaundries()
    {
        List<LaundryData> lockedList = new List<LaundryData>();
        
        if (throwLaundry == null || throwLaundry.typeData == null || throwLaundry.typeData.laundryPool == null) 
            return lockedList;

        foreach (var data in throwLaundry.typeData.laundryPool)
        {
            if (data != null && !data.isUnlocked)
            {
                lockedList.Add(data);
            }
        }
        return lockedList;
    }

    private void UpdateDrawLaundryUI()
    {
        if (drawLaundryButtonText == null) return;

        List<LaundryData> lockedList = GetLockedLaundries();

        if (lockedList.Count == 0)
        {
            drawLaundryButtonText.color = Color.yellow;
            drawLaundryButtonText.text = "All Unlocked!";
            if (drawLaundryButton != null) drawLaundryButton.interactable = false;
        }
        else
        {
            drawLaundryButtonText.color = _drawButtonOriginalTextColor;
            drawLaundryButtonText.text = $"${GetCurrentDrawCost()}";
            if (drawLaundryButton != null) drawLaundryButton.interactable = true;
        }
    }

    public void UpdateMachineShopUI()
    {
        if (buyMachineButton == null || WashingMachineManager.Instance == null) return;

        int boughtCount = WashingMachineManager.Instance.BoughtMachineCount;
        int maxPossibleMachines = WashingMachineManager.Instance.AllMachines.Count;
        
        int allowedExtraFromSkillTree = 0;
        if (SkillTreeManager.Instance != null)
        {
            allowedExtraFromSkillTree = SkillTreeManager.Instance.GetLevelByEffectType(SkillData.SkillEffectType.SecondMachine);
        }

        int totalAllowedMachines = 1 + allowedExtraFromSkillTree;

        if (boughtCount >= maxPossibleMachines)
        {
            if (machineLockOverlay != null) machineLockOverlay.SetActive(false);
            buyMachineCostText.text = "MAXED";
            buyMachineButton.interactable = false;
        }
        else if (boughtCount >= totalAllowedMachines)
        {
            if (machineLockOverlay != null) machineLockOverlay.SetActive(true);
            buyMachineCostText.text = "LOCKED";
            buyMachineButton.interactable = false;
        }
        else
        {
            if (machineLockOverlay != null) machineLockOverlay.SetActive(false);
            _currentMachineCost = Mathf.RoundToInt(baseMachineCost * Mathf.Pow(machineCostMultiplier, boughtCount - 1));
            buyMachineCostText.text = $"${_currentMachineCost}";
            buyMachineButton.interactable = true;
        }
    }

    private IEnumerator DrawSuccessRoutine(string laundryName)
    {
        drawLaundryButtonText.color = successColor;
        drawLaundryButtonText.text = $"New!\n{laundryName}";
        yield return new WaitForSeconds(1.1f);
        _drawFeedbackCoroutine = null;
        UpdateDrawLaundryUI();
    }

    private IEnumerator ShowSuccessRoutine(TextMeshProUGUI textComp, Color origColor, string successTitle, Action onComplete)
    {
        if (textComp != null)
        {
            textComp.color = successColor;
            textComp.text = successTitle;
        }

        yield return new WaitForSeconds(0.85f); // 0.85s sonra eski rengine dönüp yeni fiyatı yazsın

        if (textComp != null)
        {
            textComp.color = origColor;
        }

        onComplete?.Invoke();
    }

    private IEnumerator ShakeAndFailRoutine(Button btn, TextMeshProUGUI textComp, Color origColor, int cost, Action onComplete)
    {
        if (textComp != null)
        {
            textComp.color = notEnoughColor;
            textComp.text = $"Need\n${cost}";
        }

        RectTransform rectTransform = btn != null ? btn.GetComponent<RectTransform>() : null;
        Vector2 startAnchoredPos = rectTransform != null ? rectTransform.anchoredPosition : Vector2.zero;

        float elapsed = 0f;
        while (elapsed < shakeDuration)
        {
            float xOffset = UnityEngine.Random.Range(-1f, 1f) * shakeMagnitude;
            float yOffset = UnityEngine.Random.Range(-1f, 1f) * shakeMagnitude;

            if (rectTransform != null)
            {
                rectTransform.anchoredPosition = startAnchoredPos + new Vector2(xOffset, yOffset);
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        if (rectTransform != null)
        {
            rectTransform.anchoredPosition = startAnchoredPos;
        }

        yield return new WaitForSeconds(0.3f);

        if (textComp != null)
        {
            textComp.color = origColor;
        }

        onComplete?.Invoke();
    }

    public void ToggleShopPanel()
    {
        if (shopSkillPanel == null) return;

        if (_swipeCoroutine != null) StopCoroutine(_swipeCoroutine);

        _isPanelOpen = !_isPanelOpen;
        float targetX = _isPanelOpen ? openXPosition : closedXPosition;
        _swipeCoroutine = StartCoroutine(SwipePanelRoutine(targetX));
    }

    private IEnumerator SwipePanelRoutine(float targetX)
    {
        Vector2 currentPos = shopSkillPanel.anchoredPosition;

        while (Mathf.Abs(currentPos.x - targetX) > 0.1f)
        {
            currentPos.x = Mathf.Lerp(currentPos.x, targetX, Time.deltaTime * swipeSpeed);
            shopSkillPanel.anchoredPosition = currentPos;
            yield return null;
        }

        currentPos.x = targetX;
        shopSkillPanel.anchoredPosition = currentPos;
    }

    public void SkillTreeController()
    {
        SetSkillTreeOpenState(!_isSkillPanelOpen);
    }

    public void CloseSkillTree()
    {
        SetSkillTreeOpenState(false);
    }

    public void OpenSkillTree()
    {
        SetSkillTreeOpenState(true);
    }

    private void SetSkillTreeOpenState(bool open)
    {
        _isSkillPanelOpen = open;

        if (SkillBack != null) SkillBack.SetActive(_isSkillPanelOpen);

        UpdateSkillTreeToggleButtonUI();

        if (!_isSkillPanelOpen && SkillTreeGraphTooltip1.Instance != null)
        {
            SkillTreeGraphTooltip1.Instance.Hide();
        }

        if (EnvironmentVisibilityController.Instance != null)
        {
            EnvironmentVisibilityController.Instance.SetEnvironmentVisible(!_isSkillPanelOpen);
        }
    }

    private void UpdateSkillTreeToggleButtonUI()
    {
        if (skillTreeToggleButtonText != null)
        {
            skillTreeToggleButtonText.text = _isSkillPanelOpen ? skillTreeCloseText : skillTreeOpenText;
        }
    }

    public void OnBuyMachineButtonClick()
    {
        DeselectClickedButton();
        if (GameManager.Instance == null || WashingMachineManager.Instance == null) return;

        if (GameManager.Instance.CurrentCash >= _currentMachineCost)
        {
            GameManager.Instance.SpendCash(_currentMachineCost);
            WashingMachineManager.Instance.BuyNextMachineSlot();
            
            if (_machineFeedbackCoroutine != null) StopCoroutine(_machineFeedbackCoroutine);
            _machineFeedbackCoroutine = StartCoroutine(ShowSuccessRoutine(buyMachineCostText, _machineButtonOriginalTextColor, "BOUGHT!", () => {
                _machineFeedbackCoroutine = null;
                UpdateMachineShopUI();
            }));
        }
        else
        {
            if (_machineFeedbackCoroutine != null) StopCoroutine(_machineFeedbackCoroutine);
            _machineFeedbackCoroutine = StartCoroutine(ShakeAndFailRoutine(buyMachineButton, buyMachineCostText, _machineButtonOriginalTextColor, _currentMachineCost, () => {
                _machineFeedbackCoroutine = null;
                UpdateMachineShopUI();
            }));
        }
    }

    public void OnBotUpgradeButtonClick()
    {
        DeselectClickedButton();
        if (GameManager.Instance == null || BotManager.Instance == null) return;
        if (!BotManager.Instance.IsUnlocked) return;

        if (GameManager.Instance.CurrentCash >= _currentBotCost)
        {
            BotManager.Instance.BuyUpgrade();

            if (_botFeedbackCoroutine != null) StopCoroutine(_botFeedbackCoroutine);
            _botFeedbackCoroutine = StartCoroutine(ShowSuccessRoutine(
                botCostText,
                _botButtonOriginalTextColor,
                "Upgraded!",
                () => {
                    _botFeedbackCoroutine = null;
                    if (BotManager.Instance != null) BotManager.Instance.TriggerStateUpdate();
                }));
        }
        else
        {
            if (_botFeedbackCoroutine != null) StopCoroutine(_botFeedbackCoroutine);
            _botFeedbackCoroutine = StartCoroutine(ShakeAndFailRoutine(
                botUpgradeButton,
                botCostText,
                _botButtonOriginalTextColor,
                _currentBotCost,
                () => {
                    _botFeedbackCoroutine = null;
                    if (BotManager.Instance != null) BotManager.Instance.TriggerStateUpdate();
                }));
        }
    }

    public void OnCharacterPurchaseButtonClick()
    {
        DeselectClickedButton();
        if (CharacterManager.Instance == null || GameManager.Instance == null) return;

        int cost = CharacterManager.Instance.GetCurrentCost("Worker");
        if (GameManager.Instance.CurrentCash >= cost)
        {
            CharacterManager.Instance.BuyCharacter("Worker");
            if (_charFeedbackCoroutine != null) StopCoroutine(_charFeedbackCoroutine);
            _charFeedbackCoroutine = StartCoroutine(ShowSuccessRoutine(characterCostText, _charButtonOriginalTextColor, "Hired!", () => { 
                _charFeedbackCoroutine = null; 
                UpdateCharacterCostUI(CharacterManager.Instance.GetCurrentCost("Worker"));
            }));
        }
        else
        {
            if (_charFeedbackCoroutine != null) StopCoroutine(_charFeedbackCoroutine);
            _charFeedbackCoroutine = StartCoroutine(ShakeAndFailRoutine(characterPurchaseButton, characterCostText, _charButtonOriginalTextColor, cost, () => { 
                _charFeedbackCoroutine = null; 
                UpdateCharacterCostUI(CharacterManager.Instance.GetCurrentCost("Worker"));
            }));
        }
    }

    public void OnTigerPurchaseButtonClick()
    {
        DeselectClickedButton();
        if (CharacterManager.Instance == null || GameManager.Instance == null) return;

        int cost = CharacterManager.Instance.GetCurrentCost("Tiger");
        if (GameManager.Instance.CurrentCash >= cost)
        {
            CharacterManager.Instance.BuyCharacter("Tiger");
            if (_tigerFeedbackCoroutine != null) StopCoroutine(_tigerFeedbackCoroutine);
            _tigerFeedbackCoroutine = StartCoroutine(ShowSuccessRoutine(tigerCostText, _tigerButtonOriginalTextColor, "Tiger!", () => { 
                _tigerFeedbackCoroutine = null; 
                UpdateTigerCostUI(CharacterManager.Instance.GetCurrentCost("Tiger"));
            }));
        }
        else
        {
            if (_tigerFeedbackCoroutine != null) StopCoroutine(_tigerFeedbackCoroutine);
            _tigerFeedbackCoroutine = StartCoroutine(ShakeAndFailRoutine(tigerPurchaseButton, tigerCostText, _tigerButtonOriginalTextColor, cost, () => { 
                _tigerFeedbackCoroutine = null; 
                UpdateTigerCostUI(CharacterManager.Instance.GetCurrentCost("Tiger"));
            }));
        }
    }

    public void OnBabyPurchaseButtonClick()
    {
        DeselectClickedButton();
        if (CharacterManager.Instance == null || GameManager.Instance == null) return;

        int cost = CharacterManager.Instance.GetCurrentCost("Baby");
        if (GameManager.Instance.CurrentCash >= cost)
        {
            CharacterManager.Instance.BuyCharacter("Baby");
            if (_babyFeedbackCoroutine != null) StopCoroutine(_babyFeedbackCoroutine);
            _babyFeedbackCoroutine = StartCoroutine(ShowSuccessRoutine(babyCostText, _babyButtonOriginalTextColor, "Baby!", () => { 
                _babyFeedbackCoroutine = null; 
                UpdateBabyCostUI(CharacterManager.Instance.GetCurrentCost("Baby"));
            }));
        }
        else
        {
            if (_babyFeedbackCoroutine != null) StopCoroutine(_babyFeedbackCoroutine);
            _babyFeedbackCoroutine = StartCoroutine(ShakeAndFailRoutine(babyPurchaseButton, babyCostText, _babyButtonOriginalTextColor, cost, () => { 
                _babyFeedbackCoroutine = null; 
                UpdateBabyCostUI(CharacterManager.Instance.GetCurrentCost("Baby"));
            }));
        }
    }

    public void OnGirlPurchaseButtonClick()
    {
        DeselectClickedButton();
        if (CharacterManager.Instance == null || GameManager.Instance == null) return;

        int cost = CharacterManager.Instance.GetCurrentCost("Girl");
        if (GameManager.Instance.CurrentCash >= cost)
        {
            CharacterManager.Instance.BuyCharacter("Girl");
            if (_girlFeedbackCoroutine != null) StopCoroutine(_girlFeedbackCoroutine);
            _girlFeedbackCoroutine = StartCoroutine(ShowSuccessRoutine(girlCostText, _girlButtonOriginalTextColor, "Girl!", () => { 
                _girlFeedbackCoroutine = null; 
                UpdateGirlCostUI(CharacterManager.Instance.GetCurrentCost("Girl"));
            }));
        }
        else
        {
            if (_girlFeedbackCoroutine != null) StopCoroutine(_girlFeedbackCoroutine);
            _girlFeedbackCoroutine = StartCoroutine(ShakeAndFailRoutine(girlPurchaseButton, girlCostText, _girlButtonOriginalTextColor, cost, () => { 
                _girlFeedbackCoroutine = null; 
                UpdateGirlCostUI(CharacterManager.Instance.GetCurrentCost("Girl"));
            }));
        }
    }

    public void OnBasketUpgradeButtonClick()
    {
        DeselectClickedButton();
        if (GameManager.Instance == null || BasketManager.Instance == null) return;

        if (GameManager.Instance.CurrentCash >= _currentBasketUpgradeCost)
        {
            BasketManager.Instance.BuyBasketCapacityUpgrade();

            if (_basketFeedbackCoroutine != null) StopCoroutine(_basketFeedbackCoroutine);
            _basketFeedbackCoroutine = StartCoroutine(ShowSuccessRoutine(
                basketUpgradeCostText, 
                _basketButtonOriginalTextColor, 
                "Upgraded!", 
                () => { 
                    _basketFeedbackCoroutine = null; 
                    if (BasketManager.Instance != null) 
                        UpdateBasketUpgradeUI(BasketManager.Instance.BasketMaxCapacity, BasketManager.Instance.CurrentUpgradeCost); 
                }));
        }
        else
        {
            if (_basketFeedbackCoroutine != null) StopCoroutine(_basketFeedbackCoroutine);
            _basketFeedbackCoroutine = StartCoroutine(ShakeAndFailRoutine(
                basketUpgradeButton, 
                basketUpgradeCostText, 
                _basketButtonOriginalTextColor, 
                _currentBasketUpgradeCost, 
                () => { 
                    _basketFeedbackCoroutine = null; 
                    if (BasketManager.Instance != null) 
                        UpdateBasketUpgradeUI(BasketManager.Instance.BasketMaxCapacity, BasketManager.Instance.CurrentUpgradeCost); 
                }));
        }
    }

    public void OnDetergentUpgradeButtonClick()
    {
        DeselectClickedButton();
        if (GameManager.Instance == null || DetergentManager.Instance == null) return;

        if (GameManager.Instance.CurrentCash >= _currentDetergentCost)
        {
            DetergentManager.Instance.BuyUpgrade();

            if (_detergentFeedbackCoroutine != null) StopCoroutine(_detergentFeedbackCoroutine);
            _detergentFeedbackCoroutine = StartCoroutine(ShowSuccessRoutine(
                detergentCostText, 
                _detergentButtonOriginalTextColor, 
                "Cleaner!", 
                () => { 
                    _detergentFeedbackCoroutine = null; 
                    if (DetergentManager.Instance != null) 
                        UpdateDetergentUI(DetergentManager.Instance.CurrentLevel, DetergentManager.Instance.GetCurrentCost()); 
                }));
        }
        else
        {
            if (_detergentFeedbackCoroutine != null) StopCoroutine(_detergentFeedbackCoroutine);
            _detergentFeedbackCoroutine = StartCoroutine(ShakeAndFailRoutine(
                detergentUpgradeButton, 
                detergentCostText, 
                _detergentButtonOriginalTextColor, 
                _currentDetergentCost, 
                () => { 
                    _detergentFeedbackCoroutine = null; 
                    if (DetergentManager.Instance != null) 
                        UpdateDetergentUI(DetergentManager.Instance.CurrentLevel, DetergentManager.Instance.GetCurrentCost()); 
                }));
        }
    }

    public void OnDrawLaundryButtonClick()
    {
        DeselectClickedButton();
        if (GameManager.Instance == null) return;

        List<LaundryData> lockedList = GetLockedLaundries();
        if (lockedList.Count == 0) return;

        int cost = GetCurrentDrawCost();

        if (GameManager.Instance.SpendCash(cost))
        {
            int randomIndex = UnityEngine.Random.Range(0, lockedList.Count);
            LaundryData drawnData = lockedList[randomIndex];
            
            drawnData.isUnlocked = true;

            _unlockCount++;
            PlayerPrefs.SetInt(saveKey, _unlockCount);
            PlayerPrefs.Save();

            Debug.Log($"<color=cyan>[MARKET]</color> Yeni Kıyafet Açıldı ve Kaydedildi: {drawnData.laundryName} / Dosya: {drawnData.name}");

            if (SkillTreeGraphBuilder1.Instance != null)
            {
                SkillTreeGraphBuilder1.Instance.RefreshAll();
            }

            if (_drawFeedbackCoroutine != null) StopCoroutine(_drawFeedbackCoroutine);
            _drawFeedbackCoroutine = StartCoroutine(DrawSuccessRoutine(drawnData.laundryName));
        }
        else
        {
            if (_drawFeedbackCoroutine != null) StopCoroutine(_drawFeedbackCoroutine);
            _drawFeedbackCoroutine = StartCoroutine(ShakeAndFailRoutine(
                drawLaundryButton, 
                drawLaundryButtonText, 
                _drawButtonOriginalTextColor, 
                cost, 
                () => { _drawFeedbackCoroutine = null; UpdateDrawLaundryUI(); }));
        }
    }

    [ContextMenu("Test: Çekiliş Fiyatını Sıfırla")]
    public void ResetDrawCountDebug()
    {
        _unlockCount = 0;
        PlayerPrefs.DeleteKey(saveKey);
        PlayerPrefs.Save();
        UpdateDrawLaundryUI();
        Debug.Log("<color=green>[UI]</color> Kıyafet çekiliş sayacı ve buton fiyatı $100'e sıfırlandı!");
    }
}