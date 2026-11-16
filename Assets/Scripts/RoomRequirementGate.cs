using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using TMPro;

public class RoomRequirementGate : MonoBehaviour
{
    [Header("Gerekli Odalar (Hepsi Açık Olmalı)")]
    [Tooltip("Bu makinenin/butonun açılması için kilidi açılmış olması gereken odaları buraya sürükle")]
    [SerializeField] private List<RoomUnlockZone> requiredRooms = new List<RoomUnlockZone>();

    [Header("Otomatik UI & Kilit Kontrolü (Opsiyonel)")]
    [Tooltip("Bağlanırsa oda açılmadan buton otomatik interactable = false olur")]
    [SerializeField] private Button targetButton;
    [Tooltip("Bağlanırsa oda açılana kadar kilit görseli açık kalır, oda açılınca gizlenir")]
    [SerializeField] private GameObject lockOverlayObject;
    [Tooltip("Bağlanırsa kilitliyken üzerine eksik oda adını yazar")]
    [SerializeField] private TextMeshProUGUI statusText;
    [SerializeField] private string lockedFormat = "LOCKED ({0})";

    [Header("Oda Açıldığında Tetiklenecek Ekstra Olaylar")]
    public UnityEvent onRequirementsMet;
    public UnityEvent onRequirementsMissing;

    private bool _lastMetState;
    private bool _hasInitialized;

    public bool AreAllRoomsUnlocked
    {
        get
        {
            if (requiredRooms == null || requiredRooms.Count == 0) return true;

            for (int i = 0; i < requiredRooms.Count; i++)
            {
                RoomUnlockZone zone = requiredRooms[i];
                if (zone != null && !zone.IsUnlocked)
                    return false;
            }
            return true;
        }
    }

    private void Awake()
    {
        if (targetButton == null)
            targetButton = GetComponent<Button>();
    }

    private void OnEnable()
    {
        RoomUnlockZone.OnAnyRoomUnlocked += EvaluateAndApply;
        EvaluateAndApply();
    }

    private void OnDisable()
    {
        RoomUnlockZone.OnAnyRoomUnlocked -= EvaluateAndApply;
    }

    private void Start()
    {
        EvaluateAndApply();
    }

    public string GetFirstMissingRoomName()
    {
        if (requiredRooms == null) return string.Empty;

        for (int i = 0; i < requiredRooms.Count; i++)
        {
            RoomUnlockZone zone = requiredRooms[i];
            if (zone != null && !zone.IsUnlocked)
                return zone.RoomDisplayName;
        }
        return string.Empty;
    }

    public void EvaluateAndApply()
    {
        bool isMet = AreAllRoomsUnlocked;

        if (lockOverlayObject != null)
            lockOverlayObject.SetActive(!isMet);

        if (targetButton != null)
            targetButton.interactable = isMet;

        if (!isMet && statusText != null)
        {
            string missingName = GetFirstMissingRoomName();
            statusText.text = string.Format(lockedFormat, missingName);
        }

        if (!_hasInitialized || _lastMetState != isMet)
        {
            _hasInitialized = true;
            _lastMetState = isMet;

            if (isMet) onRequirementsMet?.Invoke();
            else onRequirementsMissing?.Invoke();
        }
    }
}