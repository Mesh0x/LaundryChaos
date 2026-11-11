using UnityEngine;

public class DryerTargetZone : MonoBehaviour
{
    public static DryerTargetZone Instance { get; private set; }

    [Header("Teslimat Noktası")]
    [Tooltip("Çamaşırların kuruduktan sonra uçacağı hedef nokta")]
    [SerializeField] private Transform targetPoint;

    [Header("Ödül & Çarpan")]
    [SerializeField] private int baseRewardMultiplier = 2;

    [Header("Transfer Makinesi Entegrasyonu")]
    [Tooltip("Eğer açıksa kuruyan çamaşırlar doğrudan yok olmak yerine 2. Odanın transfer makinesine aktarılır.")]
    [SerializeField] private bool forwardToTransferMachine = true;
    [Tooltip("2. Odaya bakan transfer makinesinin slot profili oda indeksi (Varsayılan: 1)")]
    [SerializeField] private int dryerRoomTransferIndex = 1;

    [Header("Doğrudan Referans (Opsiyonel)")]
    [Tooltip("Boş bırakılırsa sistem 2. odaya ait olan transfer makinesini otomatik bulur")]
    [SerializeField] private WallTransferMachine targetTransferMachine;

    private float _nextMachineSearchTime = 0f;

    public Transform TargetPoint => targetPoint != null ? targetPoint : transform;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }

        if (targetPoint == null) targetPoint = transform;
    }

    /// <summary>
    /// Kuruyan çamaşır rüzgarla buraya ulaştığında tetiklenir.
    /// </summary>
    public void OnLaundryDelivered(int cashValue, GameObject laundryObj, LaundryData laundryData = null)
    {
        // 1. Eğer transfer makinesine aktarma açıksa makineyi bul ve çamaşırı makineye teslim et
        if (forwardToTransferMachine)
        {
            WallTransferMachine machine = GetDryerTransferMachine();

            if (machine != null && machine.gameObject.activeInHierarchy && machine.IsOperational)
            {
                // Çamaşır verisini LaundryItemData yapısına uygun kur
                LaundryItemData itemData = new LaundryItemData(
                    laundryData,
                    cashValue,
                    0f,          // washedDirtiness: Kuruduğu için 0
                    false,
                    null         // physicalObject: Makine kendi çıkış noktasından yeniden alacak
                );

                // Sahnedeki görsel çamaşırı havuza geri ver (makine içine çekildi)
                DespawnLaundryObject(laundryObj);

                // Transfer makinesinin kuyruğuna gönder
                machine.EnqueueSingleItem(itemData);

                if (SoundManager.Instance != null)
                {
                    SoundManager.Instance.PlayMachineLoadSound();
                }
                return;
            }
        }

        // 2. Fallback: Transfer makinesi henüz alınmadıysa veya kapalıysa doğrudan nakit ver
        CompleteInstantCashOut(cashValue, laundryObj);
    }

    private void CompleteInstantCashOut(int cashValue, GameObject laundryObj)
    {
        int finalCash = cashValue * baseRewardMultiplier;

        if (GameManager.Instance != null)
        {
            GameManager.Instance.AddCashOnly(finalCash);
            GameManager.Instance.RegisterCollectedLaundry();
        }

        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.PlayCashSound();
        }

        DespawnLaundryObject(laundryObj);
    }

    private void DespawnLaundryObject(GameObject obj)
    {
        if (obj == null) return;

        if (LaundryPool.Instance != null && LaundryPool.Instance.IsPooled(obj))
        {
            LaundryPool.Instance.Despawn(obj);
        }
        else
        {
            Destroy(obj);
        }
    }

    private WallTransferMachine GetDryerTransferMachine()
    {
        if (targetTransferMachine != null && targetTransferMachine.gameObject.activeInHierarchy)
        {
            return targetTransferMachine;
        }

        if (Time.time < _nextMachineSearchTime) return null;
        _nextMachineSearchTime = Time.time + 1.5f;

        // Sahnedeki makinelerden oda indeksi 1 (Dryer Room) olanı bul
        WallTransferMachine[] all = Object.FindObjectsByType<WallTransferMachine>(FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null && all[i].CurrentProfile != null && all[i].CurrentProfile.targetRoomIndex == dryerRoomTransferIndex)
            {
                targetTransferMachine = all[i];
                return targetTransferMachine;
            }
        }

        return null;
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.green;
        Vector3 p = targetPoint != null ? targetPoint.position : transform.position;
        Gizmos.DrawWireSphere(p, 0.5f);

        if (targetTransferMachine != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(p, targetTransferMachine.transform.position);
        }
    }
}