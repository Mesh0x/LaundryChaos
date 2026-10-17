using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(Collider2D))]
public class InteractableUpgrade : MonoBehaviour
{
    [Header("Görsel Vurgu (Outline Shader)")]
    [SerializeField] private SpriteRenderer targetRenderer;
    [SerializeField] private Color highlightColor = new Color(1f, 1f, 0.5f, 1f);
    [SerializeField] private float outlineWidth = 1.5f;

    private static readonly int OutlineSizeProp = Shader.PropertyToID("_OutlineSize");
    private static readonly int OutlineColorProp = Shader.PropertyToID("_OutlineColor");
    private MaterialPropertyBlock propBlock;

    private WashingMachine _machine;
    private Coroutine _punchCoroutine;
    private Vector3 _originalScale;

    private void Awake()
    {
        propBlock = new MaterialPropertyBlock();
        _machine = GetComponent<WashingMachine>();
        _originalScale = transform.localScale;
    }

    private void Start()
    {
        if (targetRenderer == null)
            targetRenderer = GetComponent<SpriteRenderer>();
    }

    private void OnMouseEnter()
    {
        // Skill paneli açıkken outline çıkmasın
        if (FindFirstObjectByType<GameManagerUI>() != null && FindFirstObjectByType<GameManagerUI>()._isSkillPanelOpen) 
            return;

        ShowHighlight(true);
    }

    private void OnMouseExit()
    {
        ShowHighlight(false);
    }

    private void OnMouseDown()
    {
        // Skill paneli açıksa tıklama geçersiz
        if (FindFirstObjectByType<GameManagerUI>() != null && FindFirstObjectByType<GameManagerUI>()._isSkillPanelOpen) 
            return;

        if (_machine == null)
            _machine = GetComponent<WashingMachine>();

        if (_machine == null) return;

        // 1. ÖNCELİK: Makine bozuksa tamir et
        if (_machine.IsBroken)
        {
            _machine.Repair();
            PlayPunchFeedback();
            return;
        }

        // 2. ÖNCELİK: Makinede çamaşır var ve yıkamıyorsa erken başlat
        if (_machine.TryManualStartWash())
        {
            PlayPunchFeedback();
            return;
        }

        // 3. Makine boşsa veya zaten yıkıyorsa sadece tıklama tepkisi ver
        PlayPunchFeedback();
    }

    private void PlayPunchFeedback()
    {
        if (_punchCoroutine != null) StopCoroutine(_punchCoroutine);
        _punchCoroutine = StartCoroutine(PunchScaleRoutine());
    }

    private void ShowHighlight(bool enable)
    {
        if (targetRenderer == null) return;

        targetRenderer.GetPropertyBlock(propBlock);
        propBlock.SetFloat(OutlineSizeProp, enable ? outlineWidth : 0f);
        propBlock.SetColor(OutlineColorProp, highlightColor);
        targetRenderer.SetPropertyBlock(propBlock);
    }

    private IEnumerator PunchScaleRoutine()
    {
        transform.localScale = _originalScale * 1.12f;
        yield return new WaitForSeconds(0.08f);
        transform.localScale = _originalScale;
        _punchCoroutine = null;
    }
}