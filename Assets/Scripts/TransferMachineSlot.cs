using UnityEngine;

public class TransferMachineSlot : MonoBehaviour
{
    [Header("Slot Profili")]
    [SerializeField] private TransferMachineProfile profile;

    [Header("Hedef Mancınık Grubu (Opsiyonel Direkt Atama)")]
    [Tooltip("Boş bırakılırsa profilin targetCatapultChannel isminden otomatik bulur. İstersen buraya o odanın CatapultManager'ını sürükleyebilirsin.")]
    [SerializeField] private CatapultManager targetCatapultGroup;

    [Header("Hedef Çıkış / Düşüş Noktası")]
    [SerializeField] private Transform customDropPoint;
    [SerializeField] private RoomUnlockZone requiredRoomUnlock;

    private WallTransferMachine _instantiatedMachine;

    public bool IsOccupied => _instantiatedMachine != null;
    public TransferMachineProfile Profile => profile;

    public void SpawnMachine(GameObject prefab, bool dropWithParachute = false)
    {
        if (prefab == null || _instantiatedMachine != null) return;

        bool originalPrefabState = prefab.activeSelf;
        prefab.SetActive(false);

        GameObject newObj = Instantiate(prefab, transform.position, transform.rotation, transform);
        prefab.SetActive(originalPrefabState);

        if (newObj.TryGetComponent<WallTransferMachine>(out var machine))
        {
            _instantiatedMachine = machine;

            Transform dropTarget = customDropPoint != null ? customDropPoint : transform;
            
            // Makine uyanmadan önce slotun ve profilin tüm verilerini enjekte et
            machine.ConfigureProfile(profile, requiredRoomUnlock, dropTarget, targetCatapultGroup);
            machine.SetUnlocked(true);
            newObj.SetActive(true);

            if (TransferMachineManager.Instance != null)
            {
                TransferMachineManager.Instance.RegisterMachine(machine);
            }

            if (dropWithParachute)
            {
                ParachuteDropHelper.DropFromSky(newObj, transform.position);
            }
        }
        else
        {
            newObj.SetActive(true);
        }
    }
}