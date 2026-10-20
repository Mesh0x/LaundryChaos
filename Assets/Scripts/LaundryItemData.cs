using System;
using UnityEngine;

[Serializable]
public class LaundryItemData
{
    public string assetName;       // ScriptableObject asset adı (Örn: "Sock_White", "TShirt_Dirty")
    public int baseCashValue;      // Yıkanırken sahip olduğu nakit değeri
    public float washedDirtiness;  // Ne kadar kirli yıkandığı (kurutmada ekstra çarpan verir)
    public bool isGolden;          // Altın tişört frenzy'sinde mi yıkandı?

    // Runtime referansı (Inspector veya oyun içi doğrudan erişim için)
    [NonSerialized] public LaundryData cachedData;

    public LaundryItemData() { }

    public LaundryItemData(LaundryData data, int cashValue, float dirtiness, bool golden = false)
    {
        cachedData = data;
        assetName = data != null ? data.name : "UnknownLaundry";
        baseCashValue = cashValue;
        washedDirtiness = dirtiness;
        isGolden = golden;
    }

    /// <summary>
    /// Save dosyasından yüklenirken assetName üzerinden Resources veya Registry'den LaundryData'yı bağlar
    /// </summary>
    public void ResolveDataReference(LaundryData resolved)
    {
        cachedData = resolved;
    }
}