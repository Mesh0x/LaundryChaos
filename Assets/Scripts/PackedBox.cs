using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class PackedBox : MonoBehaviour
{
    [Header("Düşüş & Kayma Hızları")]
    [SerializeField] private float dropSpeed = 8f;
    [SerializeField] private float slideSpeed = 4f;
    [SerializeField] private float returnToPalletSpeed = 12f;

    [Header("Hedef Yükleme Katmanı (Araba)")]
    [SerializeField] private LayerMask truckZoneLayer;

    private int _finalValue = 10;
    private int _currentSlotIndex = -1;
    private bool _isLandedOnPallet = false;
    private bool _isDragging = false;
    private bool _isReturning = false;

    private Camera _mainCam;
    private Vector3 _dragOffset;
    private Vector3 _originalPalletPos;
    private Collider2D _col;

    public int FinalValue => _finalValue;
    public bool IsLandedOnPallet => _isLandedOnPallet;
    public int CurrentSlotIndex => _currentSlotIndex;

    private void Awake()
    {
        _mainCam = Camera.main;
        _col = GetComponent<Collider2D>();
    }

    public void LaunchToPallet(int cashValue, int ironQuality, Vector3 dropPos, Vector3 exitPos, int targetSlotIndex, Vector3 slotFinalPos)
    {
        float multiplier = 1f + (ironQuality * 0.35f);
        _finalValue = Mathf.RoundToInt(cashValue * multiplier);
        _currentSlotIndex = targetSlotIndex;
        _originalPalletPos = slotFinalPos;

        StartCoroutine(BoxJourneyToPalletRoutine(dropPos, exitPos, slotFinalPos));
    }

    private IEnumerator BoxJourneyToPalletRoutine(Vector3 dropPos, Vector3 exitPos, Vector3 slotFinalPos)
    {
        // 1. Pres haznesinden yatay banda iniş
        while (((Vector2)transform.position - (Vector2)dropPos).sqrMagnitude > 0.005f)
        {
            transform.position = Vector3.MoveTowards(transform.position, dropPos, dropSpeed * Time.deltaTime);
            yield return null;
        }
        transform.position = dropPos;

        // 2. Yatay bant üstünden çıkışa kayış
        while (((Vector2)transform.position - (Vector2)exitPos).sqrMagnitude > 0.005f)
        {
            transform.position = Vector3.MoveTowards(transform.position, exitPos, slideSpeed * Time.deltaTime);
            yield return null;
        }
        transform.position = exitPos;

        // 3. Çıkış noktasından paletteki slotuna yay çizerek oturma
        float elapsed = 0f;
        float dur = 0.25f;
        Vector3 startHop = transform.position;
        while (elapsed < dur)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / dur;
            Vector3 linear = Vector3.Lerp(startHop, slotFinalPos, t);
            float arc = Mathf.Sin(t * Mathf.PI) * 0.35f;
            transform.position = new Vector3(linear.x, linear.y + arc, linear.z);
            yield return null;
        }

        transform.position = slotFinalPos;
        _originalPalletPos = slotFinalPos;
        _isLandedOnPallet = true;

        if (PalletZone.Instance != null && _currentSlotIndex != -1)
        {
            PalletZone.Instance.RegisterBoxToSlot(_currentSlotIndex, this);
        }
    }

    // --- MOUSE İLE TUTUP SÜRÜKLEME MEKANİĞİ ---

    private void OnMouseDown()
    {
        if (!_isLandedOnPallet || _isReturning) return;

        _isDragging = true;
        Vector3 mouseWorld = _mainCam.ScreenToWorldPoint(Input.mousePosition);
        _dragOffset = transform.position - new Vector3(mouseWorld.x, mouseWorld.y, 0f);

        // Tutulduğunu belli etmek için hafif öne al ve büyüt
        transform.position = new Vector3(transform.position.x, transform.position.y, -2f);
        transform.localScale = Vector3.one * 1.12f;
    }

    private void OnMouseDrag()
    {
        if (!_isDragging) return;

        Vector3 mouseWorld = _mainCam.ScreenToWorldPoint(Input.mousePosition);
        transform.position = new Vector3(mouseWorld.x + _dragOffset.x, mouseWorld.y + _dragOffset.y, -2f);
    }

   private void OnMouseUp()
    {
        if (!_isDragging) return;
        _isDragging = false;
        transform.localScale = Vector3.one;

        // Bırakılan alanda TruckLoadingZone var mı?
        Collider2D hit = Physics2D.OverlapPoint(transform.position, truckZoneLayer);

        if (hit != null)
        {
            TruckLoadingZone truckZone = hit.GetComponent<TruckLoadingZone>();
            if (truckZone != null && !truckZone.IsFull)
            {
                truckZone.ReceiveBox(this);
                return;
            }
        }

        // Kamyon kasasına denk gelmediyse palete geri dön
        StartCoroutine(ReturnToPalletRoutine());
    }

    private IEnumerator ReturnToPalletRoutine()
    {
        _isReturning = true;

        Vector3 startPos = transform.position;
        float elapsed = 0f;
        float dur = 0.22f;

        // Orijinal paletteki slotuna yay çizerek yumuşak dönüş
        while (elapsed < dur)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / dur;
            Vector3 linear = Vector3.Lerp(startPos, _originalPalletPos, t);
            float arc = Mathf.Sin(t * Mathf.PI) * 0.4f;
            transform.position = new Vector3(linear.x, linear.y + arc, _originalPalletPos.z);
            yield return null;
        }

        transform.position = _originalPalletPos;
        _isReturning = false;
    }

    public void LoadBoxIntoTruck(GameObject truckObj)
    {
        // Palet slotunu kalıcı olarak boşalt (makine yeni kutu basabilir)
        if (PalletZone.Instance != null && _currentSlotIndex != -1)
        {
            PalletZone.Instance.ReleaseSlot(_currentSlotIndex);
            _currentSlotIndex = -1;
        }

        // Varsa kamyon yükleme bileşenine kendini bildir
        if (truckObj.TryGetComponent<TruckLoadingZone>(out var truckZone))
        {
            truckZone.ReceiveBox(this);
        }
        else
        {
            // Basit araba objesi durumunda doğrudan para ver ve yok et
            if (GameManager.Instance != null)
            {
                GameManager.Instance.AddCashOnly(_finalValue);
            }
            Destroy(gameObject);
        }
    }
}