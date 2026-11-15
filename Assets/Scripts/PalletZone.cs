using System.Collections.Generic;
using UnityEngine;

public class PalletZone : MonoBehaviour
{
    public static PalletZone Instance { get; private set; }
    public static readonly List<PalletZone> AllPallets = new List<PalletZone>();

    [Header("Izgara / Slot Ayarları")]
    [Tooltip("Yan yana kaç kutu dizilecek")]
    [SerializeField] private int columns = 2;
    [Tooltip("Üst üste maksimum kaç kat çıkılacak")]
    [SerializeField] private int maxLayers = 3;
    [Tooltip("Kutular arası yatay mesafe")]
    [SerializeField] private float xOffset = 0.65f;
    [Tooltip("Kutular arası dikey kat mesafesi")]
    [SerializeField] private float yOffset = 0.55f;

    [Header("Başlangıç Noktası (İlk Kutu Yeri)")]
    [SerializeField] private Transform baseOriginPoint;

    // Paletteki aktif kutular (Slot indexi -> Kutu)
    private readonly Dictionary<int, PackedBox> _slottedBoxes = new Dictionary<int, PackedBox>();

    public int MaxCapacity => columns * maxLayers;
    public int CurrentCount => _slottedBoxes.Count;
    public bool IsFull => CurrentCount >= MaxCapacity;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        if (!AllPallets.Contains(this)) AllPallets.Add(this);

        if (baseOriginPoint == null) baseOriginPoint = transform;
    }

    private void OnDestroy()
    {
        AllPallets.Remove(this);
        if (Instance == this)
        {
            Instance = AllPallets.Count > 0 ? AllPallets[0] : null;
        }
    }

    /// <summary>
    /// Verilen dünya konumuna en yakın, aktif ve boş yeri olan paleti döndürür.
    /// </summary>
    public static PalletZone GetClosestAvailablePallet(Vector3 fromPosition)
    {
        PalletZone best = null;
        float bestSqr = float.MaxValue;

        for (int i = 0; i < AllPallets.Count; i++)
        {
            PalletZone p = AllPallets[i];
            if (p == null || !p.gameObject.activeInHierarchy || p.IsFull) continue;

            float sqr = ((Vector2)p.transform.position - (Vector2)fromPosition).sqrMagnitude;
            if (sqr < bestSqr)
            {
                bestSqr = sqr;
                best = p;
            }
        }

        return best;
    }

    /// <summary>
    /// Boş olan en alt ve en soldaki slot indexini bulur.
    /// </summary>
    public bool TryGetNextAvailableSlot(out int slotIndex, out Vector3 worldPos)
    {
        slotIndex = -1;
        worldPos = Vector3.zero;

        if (IsFull) return false;

        for (int i = 0; i < MaxCapacity; i++)
        {
            if (!_slottedBoxes.ContainsKey(i))
            {
                slotIndex = i;
                worldPos = CalculateSlotWorldPosition(i);
                return true;
            }
        }

        return false;
    }

    public void RegisterBoxToSlot(int slotIndex, PackedBox box)
    {
        if (!_slottedBoxes.ContainsKey(slotIndex))
        {
            _slottedBoxes.Add(slotIndex, box);
        }
    }

    public void ReleaseSlot(int slotIndex)
    {
        if (_slottedBoxes.ContainsKey(slotIndex))
        {
            _slottedBoxes.Remove(slotIndex);
        }
    }

    public Vector3 CalculateSlotWorldPosition(int slotIndex)
    {
        int layer = slotIndex / columns;     // Kat (Dikey)
        int col = slotIndex % columns;       // Sütun (Yatay)

        Vector3 origin = baseOriginPoint != null ? baseOriginPoint.position : transform.position;
        return origin + new Vector3(col * xOffset, layer * yOffset, -layer * 0.05f);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Vector3 origin = baseOriginPoint != null ? baseOriginPoint.position : transform.position;

        for (int i = 0; i < columns * maxLayers; i++)
        {
            int layer = i / columns;
            int col = i % columns;
            Vector3 pos = origin + new Vector3(col * xOffset, layer * yOffset, 0f);
            Gizmos.DrawWireCube(pos, new Vector3(0.5f, 0.45f, 0.1f));
        }
    }
}