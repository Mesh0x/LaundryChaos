using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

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
    private bool _isTimeSynced = false;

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
        // Oyun açılır açılmaz değil, sahne oturduktan 2 saniye sonra saati kontrol et
        yield return new WaitForSeconds(2.0f);

        string serverUrl = "https://worldtimeapi.org/api/ip";
        using (UnityWebRequest req = UnityWebRequest.Get(serverUrl))
        {
            req.timeout = 3;
            yield return req.SendWebRequest();

            DateTime nowUtc;
            if (req.result == UnityWebRequest.Result.Success)
            {
                nowUtc = ParseUtcFromJson(req.downloadHandler.text);
                _isTimeSynced = true;
            }
            else
            {
                nowUtc = DateTime.UtcNow;
            }

            ProcessOfflineEarnings(nowUtc);
        }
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

        // Hile Koruması: Cihaz saati geriye alınmışsa sayma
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

    /// <summary>
    /// Kedi sevildiğinde çağrılır: Biriken parayı sıfırlar ve miktarı döner.
    /// Para ekleme işi FloatingCashSprite'a bırakıldığı için burada kasaya doğrudan eklenmez.
    /// </summary>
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

    private DateTime ParseUtcFromJson(string json)
    {
        try
        {
            int index = json.IndexOf("\"utc_datetime\":\"", StringComparison.Ordinal);
            if (index != -1)
            {
                int start = index + 16;
                int end = json.IndexOf("\"", start, StringComparison.Ordinal);
                string dateStr = json.Substring(start, end - start);
                return DateTime.Parse(dateStr).ToUniversalTime();
            }
        }
        catch { }

        return DateTime.UtcNow;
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