using System;
using System.Collections;
using UnityEngine;

public class CatTipJar : MonoBehaviour
{
    public static CatTipJar Instance { get; private set; }

    [Header("Bahşiş Ayarları")]
    [Tooltip("Her 1 gerçek saatte birikecek bahşiş miktarı (Örn: 60$)")]
    [SerializeField] private int tipPerHour = 60;

    [Tooltip("Kutunun maksimum biriktirebileceği saat sınırı (Örn: 8 saat = maks 480$)")]
    [SerializeField] private int maxStoredHours = 8;

    private const string LastSaveTimeKey = "CatTip_LastSaveTimeUtc";
    private const string StoredTipKey = "CatTip_StoredAmount";

    private int _currentStoredTip = 0;

    public int CurrentStoredTip => _currentStoredTip;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }

        _currentStoredTip = PlayerPrefs.GetInt(StoredTipKey, 0);
    }

    private void Start()
    {
        StartCoroutine(SyncRealTimeAndCalculateRoutine());
    }

    private IEnumerator SyncRealTimeAndCalculateRoutine()
    {
        // İnternet API'sini beklemeden doğrudan cihazın yerel saatini kullan (Offline & Hızlı)
        yield return new WaitForSeconds(1.0f);
        ProcessOfflineEarnings(DateTime.UtcNow);
    }

    private void ProcessOfflineEarnings(DateTime currentUtc)
    {
        string lastSavedStr = PlayerPrefs.GetString(LastSaveTimeKey, string.Empty);
        DateTime lastSavedUtc;

        if (string.IsNullOrEmpty(lastSavedStr) || !long.TryParse(lastSavedStr, out long ticks))
        {
            lastSavedUtc = currentUtc;
            SaveData(currentUtc);
            return;
        }

        lastSavedUtc = new DateTime(ticks, DateTimeKind.Utc);

        if (currentUtc < lastSavedUtc)
        {
            currentUtc = lastSavedUtc;
        }

        TimeSpan elapsed = currentUtc - lastSavedUtc;
        double elapsedHours = elapsed.TotalHours;

        if (elapsedHours > maxStoredHours)
        {
            elapsedHours = maxStoredHours;
        }

        if (elapsedHours >= 1.0)
        {
            int gainedHours = Mathf.FloorToInt((float)elapsedHours);
            int newTip = gainedHours * tipPerHour;

            _currentStoredTip = Mathf.Min(_currentStoredTip + newTip, maxStoredHours * tipPerHour);

            currentUtc = lastSavedUtc.AddHours(gainedHours);
            SaveData(currentUtc);
        }
    }

    public int ClaimStoredTip()
    {
        if (_currentStoredTip <= 0) return 0;

        int reward = _currentStoredTip;
        _currentStoredTip = 0;

        SaveData(DateTime.UtcNow);
        return reward;
    }

    private void SaveData(DateTime utcTime)
    {
        PlayerPrefs.SetInt(StoredTipKey, _currentStoredTip);
        PlayerPrefs.SetString(LastSaveTimeKey, utcTime.Ticks.ToString());
        PlayerPrefs.Save();
    }

    [ContextMenu("Bahşişi Sıfırla (Test)")]
    public void ResetTip()
    {
        _currentStoredTip = 0;
        PlayerPrefs.DeleteKey(StoredTipKey);
        PlayerPrefs.DeleteKey(LastSaveTimeKey);
        PlayerPrefs.Save();
    }
}