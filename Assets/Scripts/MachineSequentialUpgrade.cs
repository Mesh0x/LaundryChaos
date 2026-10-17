using System.Collections;
using UnityEngine;
using TMPro;

[RequireComponent(typeof(Collider2D))]
public class MachineSequentialUpgrade : MonoBehaviour
{
    [Header("Sıralı Yetenek Dataları (SkillData)")]
    [SerializeField] private SkillData capacitySkill;
    [SerializeField] private SkillData speedSkill;
    [SerializeField] private SkillData directToMachineSkill;

    [Header("Maliyet Ayarları")]
    [SerializeField] private int baseCost = 50;
    [SerializeField] private float costMultiplier = 1.4f;

    [Header("Görsel Vurgu (Outline Shader)")]
    [SerializeField] private SpriteRenderer targetRenderer;
    [SerializeField] private Color highlightColor = new Color(1f, 1f, 0.5f, 1f);
    [SerializeField] private float outlineWidth = 1.5f;

    [Header("Üst Bilgi Paneli (World Space UI)")]
    [SerializeField] private GameObject infoPanel;
    [SerializeField] private TextMeshPro infoText;

    private static readonly int OutlineSizeProp = Shader.PropertyToID("_OutlineSize");
    private static readonly int OutlineColorProp = Shader.PropertyToID("_OutlineColor");
    private MaterialPropertyBlock propBlock;
    private Coroutine flashCoroutine;

    private void Awake()
    {
        propBlock = new MaterialPropertyBlock();
    }

    private void Start()
    {
        if (targetRenderer == null)
            targetRenderer = GetComponent<SpriteRenderer>();

        if (infoPanel != null)
            infoPanel.SetActive(false);

        UpdateInfoUI();
    }

    // === SIRALI GELİŞTİRME MANTIĞI ===
    private SkillData GetCurrentTargetSkill()
    {
        if (UpgradeManager.Instance == null) return null;

        int capLvl = UpgradeManager.Instance.GetLevel(capacitySkill);
        int speedLvl = UpgradeManager.Instance.GetLevel(speedSkill);

        // 1. İkisi eşitse, önce Kapasiteyi geliştir.
        if (capLvl < capacitySkill.maxLevel && capLvl == speedLvl) 
            return capacitySkill;
        
        // 2. Kapasite öndeyse, Hızı ona eşitle.
        if (speedLvl < speedSkill.maxLevel && capLvl > speedLvl) 
            return speedSkill;
        
        // 3. İkisi de max ise, DirectToMachine (Otomatik Teslimat) yeteneğini ver.
        int directLvl = UpgradeManager.Instance.GetLevel(directToMachineSkill);
        if (capLvl == capacitySkill.maxLevel && speedLvl == speedSkill.maxLevel && directLvl == 0) 
            return directToMachineSkill;

        // Tümü maxlandıysa null döner
        return null; 
    }

    private void OnMouseEnter()
    {
        if (UnityEngine.EventSystems.EventSystem.current != null && 
            UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject()) 
            return;

        ShowHighlight(true);

        if (infoPanel != null)
        {
            UpdateInfoUI();
            infoPanel.SetActive(true);
        }
    }

    private void OnMouseExit()
    {
        ShowHighlight(false);

        if (infoPanel != null)
            infoPanel.SetActive(false);
    }

    private void OnMouseDown()
    {
        if (UnityEngine.EventSystems.EventSystem.current != null && 
            UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject()) 
            return;

        SkillData targetSkill = GetCurrentTargetSkill();
        if (targetSkill == null || UpgradeManager.Instance == null) return;

        bool success = UpgradeManager.Instance.TryUpgrade(targetSkill, baseCost, costMultiplier);

        if (success)
        {
            UpdateInfoUI();
            StartCoroutine(PunchScaleRoutine());
        }
        else
        {
            if (flashCoroutine != null) StopCoroutine(flashCoroutine);
            flashCoroutine = StartCoroutine(FlashRedRoutine());
        }
    }

    private void ShowHighlight(bool enable)
    {
        if (targetRenderer == null) return;

        targetRenderer.GetPropertyBlock(propBlock);
        propBlock.SetFloat(OutlineSizeProp, enable ? outlineWidth : 0f);
        propBlock.SetColor(OutlineColorProp, highlightColor);
        targetRenderer.SetPropertyBlock(propBlock);
    }

    private void UpdateInfoUI()
    {
        if (infoText == null || UpgradeManager.Instance == null) return;

        SkillData targetSkill = GetCurrentTargetSkill();

        if (targetSkill == null)
        {
            infoText.text = "<b>Makine</b>\n<color=yellow>TÜMÜ MAX!</color>";
        }
        else
        {
            int currentLevel = UpgradeManager.Instance.GetLevel(targetSkill);
            int cost = UpgradeManager.Instance.GetCost(targetSkill, baseCost, costMultiplier);
            
            // Direct To Machine tek seviyelik özel bir yetenekse seviye yazısını gizleyebiliriz
            if (targetSkill == directToMachineSkill)
            {
                infoText.text = $"<b>{targetSkill.skillName}</b>\n<color=yellow>Özel Yetenek</color>\n<color=green>${cost}</color>";
            }
            else
            {
                infoText.text = $"<b>{targetSkill.skillName}</b>\nLvl: {currentLevel}/{targetSkill.maxLevel}\n<color=green>${cost}</color>";
            }
        }
    }

    private IEnumerator FlashRedRoutine()
    {
        SkillData targetSkill = GetCurrentTargetSkill();
        if (infoText == null || targetSkill == null || UpgradeManager.Instance == null) yield break;

        int cost = UpgradeManager.Instance.GetCost(targetSkill, baseCost, costMultiplier);
        infoText.text = $"<b>{targetSkill.skillName}</b>\n<color=red>YETERSİZ!</color>\n<color=red>${cost}</color>";

        yield return new WaitForSeconds(0.6f);

        UpdateInfoUI();
        flashCoroutine = null;
    }

    private IEnumerator PunchScaleRoutine()
    {
        Vector3 startScale = transform.localScale;
        transform.localScale = startScale * 1.15f;
        yield return new WaitForSeconds(0.08f);
        transform.localScale = startScale;
    }
}