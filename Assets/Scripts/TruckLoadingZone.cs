using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class TruckLoadingZone : MonoBehaviour
{
    [Header("Kargo Aracı Ana Kontrolörü")]
    [SerializeField] private CargoTruck cargoTruck;

    [Header("Yükleme Ayarları")]
    [SerializeField] private int requiredBoxCount = 4;

    private readonly List<PackedBox> _loadedBoxes = new List<PackedBox>();
    private int _totalValue = 0;

    public int RequiredBoxCount => requiredBoxCount;
    public int LoadedBoxCount => _loadedBoxes.Count;
    public int TotalValue => _totalValue;
    public bool IsFull => _loadedBoxes.Count >= requiredBoxCount;

    private void Awake()
    {
        if (cargoTruck == null) cargoTruck = GetComponentInParent<CargoTruck>();
    }

    public void ReceiveBox(PackedBox box)
    {
        if (box == null) return;

        if (cargoTruck != null && !cargoTruck.IsReadyForLoading)
        {
            return;
        }

        if (IsFull) return;

        _loadedBoxes.Add(box);
        _totalValue += box.FinalValue;

        // Kutu kasanın içinde görünmesin ve fizik/çarpışma yapmasın
        HideBox(box);

        if (cargoTruck != null)
        {
            cargoTruck.OnBoxLoaded(box.FinalValue);
        }

        if (IsFull && cargoTruck != null)
        {
            cargoTruck.Depart();
        }
    }

    private void HideBox(PackedBox box)
    {
        // Kamyonla birlikte hareket etsin diye parent yap (sefer sonunda silinecek)
        box.transform.SetParent(transform);
        box.transform.position = transform.position;

        // Fizik tamamen kapansın
        Rigidbody2D rb = box.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.simulated = false;
        }

        // Çarpışma kapansın
        Collider2D[] colliders = box.GetComponentsInChildren<Collider2D>(true);
        for (int i = 0; i < colliders.Length; i++)
            colliders[i].enabled = false;

        // Görüntü kapansın (obje aktif kalıyor, böylece kutunun kendi scriptleri bozulmaz)
        Renderer[] renderers = box.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
            renderers[i].enabled = false;
    }

    public void ClearLoadedBoxes()
    {
        for (int i = 0; i < _loadedBoxes.Count; i++)
        {
            if (_loadedBoxes[i] != null)
            {
                Destroy(_loadedBoxes[i].gameObject);
            }
        }
        _loadedBoxes.Clear();
        _totalValue = 0;
    }
}