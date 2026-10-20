using System.Collections;
using UnityEngine;

public class WallChute : MonoBehaviour
{
    public static WallChute Instance { get; private set; }

    [Header("Görsel & Efektler")]
    [Tooltip("Çamaşır deliğe girdiğinde patlayacak hava/duman efekti")]
    [SerializeField] private ParticleSystem chuteSuctionFX;
    [Tooltip("Delikten içeri emilme sesi")]
    [SerializeField] private AudioSource suctionSound;

    [Header("Hedef / Çıkış (Opsiyonel)")]
    [Tooltip("İleride 2. oda yapıldığında oraya fırlatılacak nokta (şimdi boş kalabilir)")]
    [SerializeField] private Transform exitLandingPoint;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }
    }

    /// <summary>
    /// Çamaşır tekil olarak duvardaki delikten içeri emildiğinde çağrılır
    /// </summary>
    public void SuckInItem(LaundryItemData item)
    {
        if (item == null) return;

        if (chuteSuctionFX != null) chuteSuctionFX.Play();
        if (suctionSound != null) suctionSound.Play();

        if (DryerRoomManager.Instance != null)
        {
            DryerRoomManager.Instance.ReceiveSingleLaundry(item);
        }
    }
}