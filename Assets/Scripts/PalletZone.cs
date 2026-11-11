using System.Collections.Generic;
using UnityEngine;

public class PalletZone : MonoBehaviour
{
    public static PalletZone Instance { get; private set; }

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
        else { Destroy(gameObject); return; }

        if (baseOriginPoint == null) baseOriginPoint = transform;
    }

    /// <summary>
    /// Boş olan en alt ve en soldaki slot indexini bulur.
    /// 0, 1 -> 1. Kat (yan yana)
    /// 2, 3 -> 2. Kat (üstlerine)
    /// 4, 5 -> 3. Kat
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
        return origin + new Vector3(col * xOffset, layer * yOffset, -layer * 0.05f); // Kat çıktıkça sprite öne gelsin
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