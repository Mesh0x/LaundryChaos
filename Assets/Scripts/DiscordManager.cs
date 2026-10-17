using UnityEngine;
using UnityEngine.UI;
using Discord.Sdk;

public class DiscordManager : MonoBehaviour
{
    [Header("Discord ayarları")]
    [SerializeField] private ulong uygulamaKimligi = 1560044288581181482UL;

    [Header("İsteğe bağlı arayüz")]
    [SerializeField] private Button discordGirisButonu;
    [SerializeField] private Text durumYazisi;

    private Client discordIstemcisi;
    private string dogrulamaKodu;

    private void Start()
    {
        discordIstemcisi = new Client();

        discordIstemcisi.AddLogCallback(DiscordKaydiniYaz, LoggingSeverity.Error);
        discordIstemcisi.SetStatusChangedCallback(DiscordDurumuDegisti);

        if (discordGirisButonu != null)
            discordGirisButonu.onClick.AddListener(DiscordaGirisYap);

        DurumuYaz("Discord bağlantısı için giriş bekleniyor.");

        // İstemci oluşturulduktan ve callback'ler bağlandıktan sonra çağrılmalı
        DiscordaGirisYap();
    }

    private void DiscordaGirisYap()
    {
        if (discordIstemcisi == null) return;

        var dogrulayici = discordIstemcisi.CreateAuthorizationCodeVerifier();
        dogrulamaKodu = dogrulayici.Verifier();

        var yetkilendirme = new AuthorizationArgs();
        yetkilendirme.SetClientId(uygulamaKimligi);
        yetkilendirme.SetScopes(Client.GetDefaultPresenceScopes());
        yetkilendirme.SetCodeChallenge(dogrulayici.Challenge());

        discordIstemcisi.Authorize(yetkilendirme, YetkilendirmeTamamlandi);
        DurumuYaz("Discord yetkilendirmesi bekleniyor.");
    }

    private void YetkilendirmeTamamlandi(
        ClientResult sonuc,
        string yetkilendirmeKodu,
        string yonlendirmeAdresi)
    {
        if (!sonuc.Successful())
        {
            DurumuYaz("Discord yetkilendirmesi başarısız oldu.");
            Debug.LogError($"Discord yetkilendirme hatası: {sonuc.Error()}");
            return;
        }

        ErisimBelgesiniAl(yetkilendirmeKodu, yonlendirmeAdresi);
    }

    private void ErisimBelgesiniAl(string yetkilendirmeKodu, string yonlendirmeAdresi)
    {
        discordIstemcisi.GetToken(
            uygulamaKimligi,
            yetkilendirmeKodu,
            dogrulamaKodu,
            yonlendirmeAdresi,
            (sonuc, erisimBelgesi, yenilemeBelgesi, belgeTuru, sonaErmeSuresi, kapsam) =>
            {
                if (!sonuc.Successful() || string.IsNullOrEmpty(erisimBelgesi))
                {
                    DurumuYaz("Discord giriş bilgisi alınamadı.");
                    Debug.LogError($"Discord giriş hatası: {sonuc.Error()}");
                    return;
                }

                DiscordaBaglan(erisimBelgesi);
            });
    }

    private void DiscordaBaglan(string erisimBelgesi)
    {
        discordIstemcisi.UpdateToken(
            AuthorizationTokenType.Bearer,
            erisimBelgesi,
            sonuc =>
            {
                if (!sonuc.Successful())
                {
                    DurumuYaz("Discord bağlantısı kurulamadı.");
                    Debug.LogError($"Discord bağlantı hatası: {sonuc.Error()}");
                    return;
                }

                discordIstemcisi.Connect();
            });
    }

    private void DiscordDurumuDegisti(
        Client.Status durum,
        Client.Error hata,
        int hataKodu)
    {
        DurumuYaz($"Discord: {durum}");

        if (hata != Client.Error.None)
        {
            Debug.LogError($"Discord hatası: {hata} — Kod: {hataKodu}");
            return;
        }

        if (durum == Client.Status.Ready)
            OyundaGorun();
    }

    private void OyundaGorun()
    {
        var etkinlik = new Activity();
        etkinlik.SetType(ActivityTypes.Playing);

        discordIstemcisi.UpdateRichPresence(etkinlik, sonuc =>
        {
            if (sonuc.Successful())
                Debug.Log("Discord oyun durumu gönderildi.");
            else
                Debug.LogError($"Discord oyun durumu gönderilemedi: {sonuc.Error()}");
        });
    }

    private void DiscordKaydiniYaz(string ileti, LoggingSeverity seviye)
    {
        Debug.Log($"Discord kaydı ({seviye}): {ileti}");
    }

    private void DurumuYaz(string ileti)
    {
        if (durumYazisi != null)
            durumYazisi.text = ileti;
    }

    private void OnDestroy()
    {
        if (discordGirisButonu != null)
            discordGirisButonu.onClick.RemoveListener(DiscordaGirisYap);
    }

    private void OnApplicationQuit()
    {
        if (discordIstemcisi != null)
            discordIstemcisi.ClearRichPresence();
    }
}