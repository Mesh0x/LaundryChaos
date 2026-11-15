using UnityEngine;
#if STEAMWORKS_NET
using Steamworks;
#endif

public static class QuestSteamBridge
{
    /*public static void UnlockAchievement(string achievementApiName)
    {
        if (string.IsNullOrWhiteSpace(achievementApiName)) return;

        string localKey = $"SteamAch_Unlocked_{achievementApiName}";
        if (PlayerPrefs.GetInt(localKey, 0) == 1) return;

        PlayerPrefs.SetInt(localKey, 1);
        PlayerPrefs.Save();

#if STEAMWORKS_NET
        if (SteamManager.Initialized)
        {
            SteamUserStats.GetAchievement(achievementApiName, out bool alreadyUnlocked);
            if (!alreadyUnlocked)
            {
                SteamUserStats.SetAchievement(achievementApiName);
                SteamUserStats.StoreStats();
                Debug.Log($"<color=green>[STEAM ACHIEVEMENT]</color> Açıldı: {achievementApiName}");
            }
        }
#else
        Debug.Log($"<color=cyan>[STEAM ACHIEVEMENT (Simülasyon)]</color> Tetiklendi: {achievementApiName}");
#endif
    }
    */
}