using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class BoilerController : MonoBehaviour
{
    public static BoilerController Instance { get; private set; }

    [Header("Ekonomi & Masraf")]
    [SerializeField] private int gasCostPerSecond = 35;
    [SerializeField] private float drySpeedMultiplier = 2.2f;

    [Header("Floating Text (Pool Entegrasyonu)")]
    [SerializeField] private GameObject floatingPopupPrefab;
    [SerializeField] private Transform popupSpawnPoint;

    [Header("Juice / Tıklama Squish")]
    [SerializeField] private Transform visualTransform;
    [SerializeField] private float squishScaleX = 1.2f;
    [SerializeField] private float squishScaleY = 0.82f;
    [SerializeField] private float squishDuration = 0.16f;

    [Header("Referanslar & Göstergeler")]
    [SerializeField] private List<HeaterRadiator> radiators = new();
    [SerializeField] private SpriteRenderer boilerRenderer;
    [SerializeField] private Sprite boilerOffSprite;
    [SerializeField] private Sprite boilerOnSprite;
    [SerializeField] private GameObject activeIndicatorLight;
    [SerializeField] private AudioSource boilerAudio;

    private bool _isBoilerOn = false;
    private float _costTimer = 0f;
    private Vector3 _originalScale = Vector3.one;
    private Coroutine _squishCoroutine;

    public bool IsBoilerActive => _isBoilerOn;
    public float CurrentDryMultiplier => _isBoilerOn ? drySpeedMultiplier : 1.0f;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }

        if (visualTransform == null) visualTransform = transform;
        _originalScale = visualTransform.localScale;

        if (popupSpawnPoint == null) popupSpawnPoint = transform;

        if (radiators.Count == 0)
        {
            radiators.AddRange(FindObjectsByType<HeaterRadiator>(FindObjectsSortMode.None));
        }

        UpdateVisuals();
    }

    private void Update()
    {
        if (!_isBoilerOn) return;

        _costTimer += Time.deltaTime;
        if (_costTimer >= 1.0f)
        {
            _costTimer = 0f;
            ConsumeGasExpense();
        }
    }

    private void ConsumeGasExpense()
    {
        if (GameManager.Instance == null) return;

        if (GameManager.Instance.SpendCash(gasCostPerSecond))
        {
            // Performans dostu: Havuzdan spawn alarak anlık -$35 pop-up'ı üret
            SpawnExpensePopup($"-${gasCostPerSecond}");
        }
        else
        {
            // Para bittiğinde otomatik kapat
            ToggleBoiler(false);
        }
    }

    private void SpawnExpensePopup(string text)
    {
        if (floatingPopupPrefab == null) return;

        Vector3 spawnPos = popupSpawnPoint.position + new Vector3(Random.Range(-0.15f, 0.15f), 0.3f, 0f);
        GameObject popupObj = LaundryPool.Instance != null
            ? LaundryPool.Instance.Spawn(floatingPopupPrefab, spawnPos)
            : Instantiate(floatingPopupPrefab, spawnPos, Quaternion.identity);

        if (popupObj.TryGetComponent<FloatingText>(out var ft))
        {
            ft.Setup(text, new Color(1f, 0.3f, 0.3f, 1f)); // Kırmızı masraf rengi
        }
    }

    private void OnMouseDown()
    {
        TriggerSquish();
        ToggleBoiler(!_isBoilerOn);
    }

    public void ToggleBoiler(bool state)
    {
        if (state && GameManager.Instance != null && GameManager.Instance.CurrentCash < gasCostPerSecond)
        {
            return;
        }

        _isBoilerOn = state;
        _costTimer = 0f;

        for (int i = 0; i < radiators.Count; i++)
        {
            if (radiators[i] != null) radiators[i].SetHeaterActive(_isBoilerOn);
        }

        if (boilerAudio != null)
        {
            if (_isBoilerOn) boilerAudio.Play();
            else boilerAudio.Stop();
        }

        UpdateVisuals();
    }

    private void TriggerSquish()
    {
        if (_squishCoroutine != null) StopCoroutine(_squishCoroutine);
        _squishCoroutine = StartCoroutine(SquishRoutine());
    }

    private IEnumerator SquishRoutine()
    {
        Vector3 squished = new Vector3(_originalScale.x * squishScaleX, _originalScale.y * squishScaleY, _originalScale.z);
        visualTransform.localScale = squished;

        float elapsed = 0f;
        while (elapsed < squishDuration)
        {
            elapsed += Time.deltaTime;
            visualTransform.localScale = Vector3.Lerp(squished, _originalScale, elapsed / squishDuration);
            yield return null;
        }

        visualTransform.localScale = _originalScale;
        _squishCoroutine = null;
    }

    private void UpdateVisuals()
    {
        if (boilerRenderer != null)
        {
            if (_isBoilerOn && boilerOnSprite != null) boilerRenderer.sprite = boilerOnSprite;
            else if (!_isBoilerOn && boilerOffSprite != null) boilerRenderer.sprite = boilerOffSprite;
        }

        if (activeIndicatorLight != null)
        {
            activeIndicatorLight.SetActive(_isBoilerOn);
        }
    }
}