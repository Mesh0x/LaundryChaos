using UnityEngine;
using UnityEngine.UI;
#if !UNITY_WEBGL
using Discord.Sdk;
#endif

public class DiscordManager : MonoBehaviour
{
    [Header("Discord ayarları")]
    [SerializeField] private ulong uygulamaKimligi = 1560044288581181482UL;

    [Header("İsteğe bağlı arayüz")]
    [SerializeField] private Text durumYazisi;

#if !UNITY_WEBGL
    private Client discordIstemcisi;
#endif

    private void Start()
    {
#if UNITY_WEBGL
        DurumuYaz("WebGL sürümünde Discord devre dışı.");
        Debug.Log("[DISCORD DEBUG] WebGL platformu algılandı, Discord SDK devre dışı bırakıldı.");
        return;
#else
        Debug.Log($"[DISCORD DEBUG] Start çalıştı. Uygulama Kimliği: {uygulamaKimligi}");

        discordIstemcisi = new Client();
        Debug.Log($"[DISCORD DEBUG] Client oluşturuldu mu: {discordIstemcisi != null}");

        discordIstemcisi.SetApplicationId(uygulamaKimligi);
        Debug.Log("[DISCORD DEBUG] SetApplicationId çağrıldı.");

        discordIstemcisi.AddLogCallback(DiscordKaydiniYaz, LoggingSeverity.Verbose);
        discordIstemcisi.SetStatusChangedCallback(DiscordDurumuDegisti);
        Debug.Log("[DISCORD DEBUG] Log ve StatusChanged callback'leri bağlandı.");

        OyundaGorun();
#endif
    }

#if !UNITY_WEBGL
    private void DiscordDurumuDegisti(Client.Status durum, Client.Error hata, int hataKodu)
    {
        Debug.Log($"[DISCORD DEBUG] Durum değişti -> Durum: {durum} | Hata: {hata} | Kod: {hataKodu}");
        DurumuYaz($"Discord: {durum}");
    }

    private void OyundaGorun()
    {
        if (discordIstemcisi == null)
        {
            Debug.LogError("[DISCORD DEBUG] OyundaGorun çağrıldı ama discordIstemcisi null!");
            return;
        }

        var etkinlik = new Activity();
        etkinlik.SetType(ActivityTypes.Playing);
        etkinlik.SetApplicationId(uygulamaKimligi);

        Debug.Log("[DISCORD DEBUG] UpdateRichPresence gönderiliyor...");

        discordIstemcisi.UpdateRichPresence(etkinlik, sonuc =>
        {
            if (sonuc.Successful())
            {
                DurumuYaz("Discord oyun durumu gönderildi.");
                Debug.Log("<color=green>[DISCORD DEBUG] BAŞARILI: Discord oyun durumu gönderildi.</color>");
            }
            else
            {
                DurumuYaz("Discord oyun durumu gönderilemedi.");
                Debug.LogError($"[DISCORD DEBUG] BAŞARISIZ: Hata={sonuc.Error()} | Tip={sonuc.Type()} | DurumKodu={sonuc.Status()}");
            }
        });
    }

    private void DiscordKaydiniYaz(string ileti, LoggingSeverity seviye)
    {
        if (seviye == LoggingSeverity.Error)
            Debug.LogError($"[DISCORD SDK - {seviye}]: {ileti}");
        else if (seviye == LoggingSeverity.Warning)
            Debug.LogWarning($"[DISCORD SDK - {seviye}]: {ileti}");
        else
            Debug.Log($"[DISCORD SDK - {seviye}]: {ileti}");
    }

    private void OnApplicationQuit()
    {
        Debug.Log("[DISCORD DEBUG] OnApplicationQuit -> ClearRichPresence çağrılıyor.");
        if (discordIstemcisi != null)
            discordIstemcisi.ClearRichPresence();
    }
#endif

    private void DurumuYaz(string ileti)
    {
        if (durumYazisi != null)
            durumYazisi.text = ileti;
    }
}