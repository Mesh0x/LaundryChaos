using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class IroningZone : MonoBehaviour
{
    public static IroningZone Instance { get; private set; }

    [Header("Masa Sınırları (Çalışma Alanı)")]
    [SerializeField] private Vector2 tableCenter;
    [SerializeField] private Vector2 tableSize = new Vector2(3.5f, 1.8f);

    [Header("Ütü Yuvaları (Dinlenme Hattı)")]
    [SerializeField] private Transform restAnchorPoint;
    [SerializeField] private float slotSpacing = 0.65f;
    [SerializeField] private int maxSlots = 5;

    [Header("Otomasyon Ayarları")]
    [Tooltip("Boş bırakılırsa (Nothing ise) tüm katmanları tarar")]
    [SerializeField] private LayerMask laundryLayer;
    [SerializeField] private Transform ironedDeliverTarget;
    [SerializeField] private AudioSource ironSizzleAudio;
    [Tooltip("Ütülenen çamaşır bu süre boyunca tekrar hedef alınmaz (sn)")]
    [SerializeField] private float ironedCooldown = 4f;

    private readonly List<IronTool> _registeredIrons = new();
    private readonly Dictionary<LaundryBomb, IronTool> _reservations = new();
    private readonly Dictionary<LaundryBomb, float> _ironedUntil = new();
    private readonly List<LaundryBomb> _cleanupBuffer = new();
    private readonly Collider2D[] _overlapBuffer = new Collider2D[60];
    private ContactFilter2D _filter;

    public Transform DeliverTarget => ironedDeliverTarget != null ? ironedDeliverTarget : transform;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }

        if (tableCenter == Vector2.zero) tableCenter = transform.position;
        if (restAnchorPoint == null) restAnchorPoint = transform;

        _filter = new ContactFilter2D();

        if (laundryLayer.value == 0)
        {
            _filter.useLayerMask = false;
        }
        else
        {
            _filter.SetLayerMask(laundryLayer);
            _filter.useLayerMask = true;
        }
        _filter.useTriggers = true;
    }

    public int RegisterIron(IronTool iron)
    {
        if (!_registeredIrons.Contains(iron)) _registeredIrons.Add(iron);
        return _registeredIrons.IndexOf(iron);
    }

    public void UnregisterIron(IronTool iron)
    {
        _registeredIrons.Remove(iron);

        _cleanupBuffer.Clear();
        foreach (var kv in _reservations)
        {
            if (kv.Value == iron) _cleanupBuffer.Add(kv.Key);
        }
        for (int i = 0; i < _cleanupBuffer.Count; i++) _reservations.Remove(_cleanupBuffer[i]);
    }

    public Vector3 GetRestSlotPosition(int slotIndex)
    {
        Vector3 basePos = restAnchorPoint != null ? restAnchorPoint.position : (Vector3)tableCenter;
        return basePos + new Vector3(slotIndex * slotSpacing, 0f, 0f);
    }

    public Vector3 ClampToTable(Vector3 targetPos)
    {
        float minX = tableCenter.x - (tableSize.x * 0.5f);
        float maxX = tableCenter.x + (tableSize.x * 0.5f);
        float minY = tableCenter.y - (tableSize.y * 0.5f);
        float maxY = tableCenter.y + (tableSize.y * 0.5f);

        return new Vector3(
            Mathf.Clamp(targetPos.x, minX, maxX),
            Mathf.Clamp(targetPos.y, minY, maxY),
            targetPos.z
        );
    }

    public LaundryBomb RequestTargetLaundry(Vector3 requesterPos, IronTool requester)
    {
        CleanupStaleEntries();

        int count = Physics2D.OverlapBox(tableCenter, tableSize, 0f, _filter, _overlapBuffer);
        if (count == 0) return null;

        LaundryBomb bestCandidate = null;
        float closestDistSqr = float.MaxValue;

        for (int i = 0; i < count; i++)
        {
            Collider2D hitCol = _overlapBuffer[i];
            if (hitCol == null) continue;

            if (hitCol.TryGetComponent<LaundryBomb>(out var laundry))
            {
                if (IsLaundryValidForIroning(laundry, requester))
                {
                    float distSqr = ((Vector2)laundry.transform.position - (Vector2)requesterPos).sqrMagnitude;
                    if (distSqr < closestDistSqr)
                    {
                        closestDistSqr = distSqr;
                        bestCandidate = laundry;
                    }
                }
            }
        }

        if (bestCandidate != null)
        {
            _reservations[bestCandidate] = requester;
        }

        return bestCandidate;
    }

    public void ReleaseReservation(LaundryBomb laundry, IronTool requester)
    {
        if (laundry == null) return;

        if (_reservations.TryGetValue(laundry, out var owner) && owner == requester)
        {
            _reservations.Remove(laundry);
        }
    }

    public bool IsLaundryValidForIroning(LaundryBomb laundry, IronTool requester)
    {
        if (laundry == null || !laundry.gameObject.activeInHierarchy) return false;

        if (_reservations.TryGetValue(laundry, out var owner) && owner != null && owner != requester)
            return false;

        if (_ironedUntil.TryGetValue(laundry, out float until) && Time.time < until)
            return false;

        return true;
    }

    public void OnLaundryIroned(LaundryBomb laundry)
    {
        if (laundry == null) return;

        _reservations.Remove(laundry);
        _ironedUntil[laundry] = Time.time + ironedCooldown;

        if (ironSizzleAudio != null) ironSizzleAudio.Play();

        // 1. ÖNCELİK: Konveyör taşıma bandı varsa çamaşırı bandın tünel girişine fırlat
        if (ConveyorBeltMachine.Instance != null)
        {
            Vector3 entryPos = ConveyorBeltMachine.Instance.EntryPoint.position;
            laundry.FlyToDryerTarget(entryPos);
            StartCoroutine(FeedConveyorWhenArrived(laundry, entryPos));
        }
        // 2. Fallback: Konveyör yoksa doğrudan eski teslimat noktasına
        else if (IronedDeliveryZone.Instance != null)
        {
            laundry.FlyToDryerTarget(IronedDeliveryZone.Instance.GetDeliveryPosition());
        }
        else if (ironedDeliverTarget != null)
        {
            laundry.FlyToDryerTarget(ironedDeliverTarget.position);
        }
    }

    private IEnumerator FeedConveyorWhenArrived(LaundryBomb laundry, Vector3 target)
    {
        while (laundry != null && ((Vector2)laundry.transform.position - (Vector2)target).sqrMagnitude > 0.2f)
        {
            yield return null;
        }

        if (laundry != null && ConveyorBeltMachine.Instance != null)
        {
            ConveyorBeltMachine.Instance.ReceiveLaundryFromIron(laundry);
        }
    }

    private void CleanupStaleEntries()
    {
        _cleanupBuffer.Clear();
        foreach (var kv in _reservations)
        {
            if (kv.Key == null || kv.Value == null) _cleanupBuffer.Add(kv.Key);
        }
        for (int i = 0; i < _cleanupBuffer.Count; i++) _reservations.Remove(_cleanupBuffer[i]);

        _cleanupBuffer.Clear();
        foreach (var kv in _ironedUntil)
        {
            if (kv.Key == null || Time.time >= kv.Value) _cleanupBuffer.Add(kv.Key);
        }
        for (int i = 0; i < _cleanupBuffer.Count; i++) _ironedUntil.Remove(_cleanupBuffer[i]);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.5f, 0.1f, 0.75f);
        Vector3 center = tableCenter != Vector2.zero ? (Vector3)tableCenter : transform.position;
        Gizmos.DrawWireCube(center, new Vector3(tableSize.x, tableSize.y, 0.1f));

        Gizmos.color = Color.cyan;
        Vector3 startAnchor = restAnchorPoint != null ? restAnchorPoint.position : center;
        for (int i = 0; i < maxSlots; i++)
        {
            Gizmos.DrawWireSphere(startAnchor + new Vector3(i * slotSpacing, 0f, 0f), 0.18f);
        }
    }
}