using System;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class DryerRoomManager : MonoBehaviour
{
    public static DryerRoomManager Instance { get; private set; }

    [Header("Katalog Referansı")]
    [SerializeField] private LaundryData[] allLaundryDatabase;

    [Header("Depo Durumu (Runtime)")]
    [SerializeField] private List<LaundryItemData> storedWetLaundries = new List<LaundryItemData>();
    [SerializeField] private TextMeshProUGUI debugWetStorageText;

    private const string SAVE_KEY = "DryerRoom_WetLaundries_JSON";

    public int StoredCount => storedWetLaundries.Count;
    public IReadOnlyList<LaundryItemData> StoredLaundries => storedWetLaundries;

    [Serializable]
    private class SaveWrapper { public List<LaundryItemData> items = new List<LaundryItemData>(); }

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }

        LoadData();
        UpdateDisplay();
    }

    public void ReceiveSingleLaundry(LaundryItemData item)
    {
        if (item == null) return;

        item.cachedData = FindLaundryDataByName(item.assetName);
        storedWetLaundries.Add(item);

        UpdateDisplay();
        // CPU Katili Olan JsonUtility.ToJson & PlayerPrefs.SetString BURADAN KALDIRILDI.
    }

    public LaundryItemData PullNextLaundry()
    {
        if (storedWetLaundries.Count > 0)
        {
            LaundryItemData item = storedWetLaundries[0];
            storedWetLaundries.RemoveAt(0);

            UpdateDisplay();
            return item;
        }
        return null;
    }

    private LaundryData FindLaundryDataByName(string assetName)
    {
        if (allLaundryDatabase == null) return null;
        for (int i = 0; i < allLaundryDatabase.Length; i++)
        {
            if (allLaundryDatabase[i] != null && allLaundryDatabase[i].name == assetName)
                return allLaundryDatabase[i];
        }
        return null;
    }

    public void SaveDataToDisk()
    {
        SaveWrapper wrapper = new SaveWrapper { items = storedWetLaundries };
        PlayerPrefs.SetString(SAVE_KEY, JsonUtility.ToJson(wrapper));
        PlayerPrefs.Save();
    }

    public void LoadData()
    {
        if (PlayerPrefs.HasKey(SAVE_KEY))
        {
            string json = PlayerPrefs.GetString(SAVE_KEY);
            SaveWrapper wrapper = JsonUtility.FromJson<SaveWrapper>(json);
            if (wrapper != null && wrapper.items != null)
            {
                storedWetLaundries = wrapper.items;
                for (int i = 0; i < storedWetLaundries.Count; i++)
                {
                    storedWetLaundries[i].cachedData = FindLaundryDataByName(storedWetLaundries[i].assetName);
                }
            }
        }
    }

    private void OnApplicationQuit() { SaveDataToDisk(); }
    private void OnApplicationFocus(bool hasFocus) { if (!hasFocus) SaveDataToDisk(); }

    private void UpdateDisplay()
    {
        if (debugWetStorageText != null) debugWetStorageText.text = $"Dryer Storage: {storedWetLaundries.Count}";
    }
}