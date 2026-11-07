using System;
using UnityEngine;

[Serializable]
public class LaundryItemData
{
    public string assetName;
    public int baseCashValue;
    public float washedDirtiness;
    public bool isGolden;

    [NonSerialized] public LaundryData cachedData;

    // TOPLANAN GERÇEK NESNE (Fiziksel GameObject)
    [NonSerialized] public GameObject physicalObject;

    public LaundryItemData() { }

    public LaundryItemData(LaundryData data, int cashValue, float dirtiness, bool golden = false, GameObject physicalInstance = null)
    {
        cachedData = data;
        assetName = data != null ? data.name : "UnknownLaundry";
        baseCashValue = cashValue;
        washedDirtiness = dirtiness;
        isGolden = golden;
        physicalObject = physicalInstance;
    }

    public void ResolveDataReference(LaundryData resolved)
    {
        cachedData = resolved;
    }
}