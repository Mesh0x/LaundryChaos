using System;
using System.Collections.Generic;
using UnityEngine;
using Unity.Services.Core;
using Unity.Services.Analytics;

public class UGSAnalyticsManager : MonoBehaviour
{
    public static UGSAnalyticsManager Instance { get; private set; }

    private async void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        try
        {
            await UnityServices.InitializeAsync();
            AnalyticsService.Instance.StartDataCollection();
            Debug.Log("<color=green>[UGS ANALYTICS]</color> Servis basariyla baslatildi.");
        }
        catch (Exception e)
        {
            Debug.LogError($"[UGS ANALYTICS] Baslatma hatasi: {e.Message}");
        }
    }

    private void Start()
    {
        InvokeRepeating(nameof(SendProgressReport), 180f, 180f);
    }

    private void OnApplicationQuit()
    {
        SendProgressReport();
    }

    public void SendProgressReport()
    {
        if (GameManager.Instance == null) return;

        bool isDirectUnlocked = false;
        if (SkillTreeManager.Instance != null)
        {
            isDirectUnlocked = SkillTreeManager.Instance.GetLevelByEffectType(SkillData.SkillEffectType.DirectToMachine) > 0;
        }

        float playMinutes = Mathf.Round((GameManager.Instance.TotalPlayTime / 60f) * 10f) / 10f;

        try
        {
            // Yeni UGS API: CustomEvent nesnesi olusturularak parametreler eklenir
            CustomEvent customEvent = new CustomEvent("demo_player_progress")
            {
                { "play_time_minutes", playMinutes },
                { "total_collected", GameManager.Instance.TotalLaundriesCollected },
                { "total_earned_cash", GameManager.Instance.TotalEarnedCash },
                { "direct_to_machine_unlocked", isDirectUnlocked }
            };

            AnalyticsService.Instance.RecordEvent(customEvent);
            AnalyticsService.Instance.Flush();

            Debug.Log($"<color=cyan>[ANALYTICS]</color> Rapor yollandi: {playMinutes} dk | {GameManager.Instance.TotalEarnedCash}$ | Direct: {isDirectUnlocked}");
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[ANALYTICS] Event gonderme hatasi: {e.Message}");
        }
    }
}