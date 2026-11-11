using UnityEngine;

[CreateAssetMenu(menuName = "Laundry/Transfer Machine Profile")]
public class TransferMachineProfile : ScriptableObject
{
    [Header("Oda ve Kimlik")]
    public string profileName = "Dryer Room Chute";
    public int targetRoomIndex = 1; // 0: Yıkama, 1: Kurutma, 2: Ütü vs.

    [Header("Hedef Yönlendirme")]
    [Tooltip("Bu transfer makinesinin bağlı olduğu mancınık grubuna çamaşır fırlatsın mı?")]
    public bool feedDirectlyToCatapult = true;

    [Tooltip("Hangi mancınık kanalına gidecek? (Örn: DryerRoom, IronRoom, Room3)")]
    public string targetCatapultChannel = "DryerRoom";

    [Header("Görsel & Ses İmzası")]
    public Color machineAccentColor = Color.cyan;
    public float customProcessInterval = 0.14f;
}