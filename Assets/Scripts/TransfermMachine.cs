using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class WallTransferMachine : MonoBehaviour
{
    [Header("Cihaz Durumu")]
    [SerializeField] private bool isUnlocked = true;

    [Header("Referanslar")]
    [SerializeField] private Transform machineVisual;
    [SerializeField] private ModularPipeBulge intakePipeBulge;
    [SerializeField] private Transform smokeSpawnPoint;
    [SerializeField] private TextMeshPro countText;

    [Header("Oda Kilidi & Hedef Çıkış")]
    [SerializeField] private RoomUnlockZone targetRoomUnlock;
    [SerializeField] private Transform laundryDropPoint;

    [Header("Tekli İşleme Hızı & Ritim")]
    [SerializeField] private float baseItemProcessInterval = 0.14f;
    [SerializeField] private int baseMaxQueueLimit = 30;
    [SerializeField] private AudioSource tickOrThudSound;

    [Header("Mekanik Tepme (Recoil / Rumble)")]
    [SerializeField] private float kickbackAmount = 0.08f;
    [SerializeField] private float rumbleAmount = 0.02f;

    private static readonly WaitForSeconds LockedWait = new WaitForSeconds(0.4f);
    private static readonly WaitForSeconds RecoilHoldWait = new WaitForSeconds(0.025f);

    private readonly Queue<LaundryItemData> _queue = new();
    private bool _isProcessing = false;
    private bool _registered = false;
    private Vector3 _originalVisualPos;
    private Coroutine _recoilCoroutine;

    private WaitForSeconds _intervalWait;
    private float _intervalWaitValue = -1f;

    private int _lastDisplayedCount = -1;

    private ParticleSystem _burstSmokePS;
    private ParticleSystem _idleSteamPS;

    // Slottan enjekte edilen profil ve mancınık hedefi
    private TransferMachineProfile _currentProfile;
    private CatapultManager _assignedCatapultGroup;

    public Transform LaundryDropPoint => laundryDropPoint != null ? laundryDropPoint : transform;
    public int QueueCount => _queue.Count;
    public bool IsOperational => isUnlocked && (targetRoomUnlock == null || targetRoomUnlock.IsUnlocked);
    public TransferMachineProfile CurrentProfile => _currentProfile;

    private float EffectiveProcessInterval
    {
        get
        {
            int speedLevel = 0;
            if (SkillTreeManager.Instance != null)
            {
                speedLevel = SkillTreeManager.Instance.GetLevelByEffectType(SkillData.SkillEffectType.TransferMachineSpeed);
            }
            float reducedInterval = baseItemProcessInterval - (speedLevel * 0.011f);
            return Mathf.Max(0.03f, reducedInterval);
        }
    }

    private int EffectiveMaxQueue
    {
        get
        {
            int capLevel = 0;
            if (SkillTreeManager.Instance != null)
            {
                capLevel = SkillTreeManager.Instance.GetLevelByEffectType(SkillData.SkillEffectType.TransferMachineCapacity);
            }
            return baseMaxQueueLimit + (capLevel * 12);
        }
    }

    private void Awake()
    {
        if (machineVisual == null) machineVisual = transform;
        _originalVisualPos = machineVisual.localPosition;
        if (smokeSpawnPoint == null) smokeSpawnPoint = transform;
        if (laundryDropPoint == null) laundryDropPoint = transform;

        SetupProceduralVFX();
        UpdateDisplay();
    }

    private void OnEnable()
    {
        TryRegister();

        if (_queue.Count > 0 && !_isProcessing)
        {
            StartCoroutine(SingleItemProcessRoutine());
        }
    }

    private void Start()
    {
        TryRegister();
    }

    private void OnDisable()
    {
        if (_registered && TransferMachineManager.Instance != null)
        {
            TransferMachineManager.Instance.UnregisterMachine(this);
        }
        _registered = false;

        _isProcessing = false;
        _recoilCoroutine = null;
        if (machineVisual != null) machineVisual.localPosition = _originalVisualPos;
    }

    private void TryRegister()
    {
        if (_registered) return;
        if (TransferMachineManager.Instance == null) return;

        TransferMachineManager.Instance.RegisterMachine(this);
        _registered = true;
    }

    public void SetUnlocked(bool state)
    {
        isUnlocked = state;
        gameObject.SetActive(state);
    }

    public void ConfigureProfile(TransferMachineProfile profile, RoomUnlockZone roomUnlock, Transform dropPoint, CatapultManager directCatapult = null)
    {
        _currentProfile = profile;
        if (profile != null) baseItemProcessInterval = profile.customProcessInterval;
        if (roomUnlock != null) targetRoomUnlock = roomUnlock;
        if (dropPoint != null) laundryDropPoint = dropPoint;
        _assignedCatapultGroup = directCatapult;

        Debug.Log($"<color=cyan>[WallTransferMachine]</color> '{name}' yapılandırıldı. Profil: {(profile != null ? profile.name : "NULL")}, FeedCatapult: {(profile != null && profile.feedDirectlyToCatapult)}, Doğrudan Mancınık Grubu: {(directCatapult != null ? directCatapult.name : "Yok (Kanaldan aranacak)")}");
    }

    public void EnqueueSingleItem(LaundryItemData item)
    {
        if (item == null) return;

        if (_queue.Count < EffectiveMaxQueue)
        {
            _queue.Enqueue(item);
        }

        UpdateDisplay();

        if (intakePipeBulge != null) intakePipeBulge.TriggerBulge();

        if (!_isProcessing && isActiveAndEnabled)
        {
            StartCoroutine(SingleItemProcessRoutine());
        }
    }

    public void ReceiveFromWashers(List<LaundryItemData> items)
    {
        if (items == null || items.Count == 0) return;

        for (int i = 0; i < items.Count; i++)
        {
            if (_queue.Count < EffectiveMaxQueue)
            {
                _queue.Enqueue(items[i]);
            }
        }

        UpdateDisplay();

        if (intakePipeBulge != null) intakePipeBulge.TriggerBulge();

        if (!_isProcessing && isActiveAndEnabled)
        {
            StartCoroutine(SingleItemProcessRoutine());
        }
    }

    private WaitForSeconds GetIntervalWait()
    {
        float currentInterval = EffectiveProcessInterval;
        if (_intervalWait == null || !Mathf.Approximately(_intervalWaitValue, currentInterval))
        {
            _intervalWaitValue = currentInterval;
            _intervalWait = new WaitForSeconds(currentInterval);
        }
        return _intervalWait;
    }

    /// <summary>
    /// Mancınık yöneticisini çözer (Doğrudan atanmışsa onu alır, yoksa kanal adından bulur, o da yoksa sahnede arar)
    /// </summary>
    private CatapultManager ResolveTargetCatapult()
    {
        if (_assignedCatapultGroup != null) return _assignedCatapultGroup;

        string targetChannel = _currentProfile != null ? _currentProfile.targetCatapultChannel : "DryerRoom";
        
        CatapultManager fromChannel = CatapultManager.GetByChannel(targetChannel);
        if (fromChannel != null) return fromChannel;

        // Fallback: Sahnede bu kanala sahip yöneticiyi doğrudan tara
        var allManagers = FindObjectsByType<CatapultManager>(FindObjectsSortMode.None);
        for (int i = 0; i < allManagers.Length; i++)
        {
            if (allManagers[i].ChannelID == targetChannel)
            {
                _assignedCatapultGroup = allManagers[i];
                return _assignedCatapultGroup;
            }
        }

        return CatapultManager.Instance;
    }

   private IEnumerator SingleItemProcessRoutine()
    {
        _isProcessing = true;

        while (_queue.Count > 0)
        {
            if (targetRoomUnlock != null && !targetRoomUnlock.IsUnlocked)
            {
                if (_idleSteamPS != null && _idleSteamPS.isPlaying) _idleSteamPS.Stop();
                yield return LockedWait;
                continue;
            }

            if (_idleSteamPS != null && !_idleSteamPS.isPlaying) _idleSteamPS.Play();

            LaundryItemData singleItem = _queue.Dequeue();

            TriggerMechanicalRecoil();
            if (_burstSmokePS != null) _burstSmokePS.Play();

            // EMNİYET KONTROLÜ: Doğrudan mancınık atanmışsa VEYA profilde feedDirectlyToCatapult açıksa mancınık ara!
            CatapultManager targetCatapult = ResolveTargetCatapult();
            bool hasValidCatapultTarget = targetCatapult != null;
            bool profileWantsCatapult = (_currentProfile == null || _currentProfile.feedDirectlyToCatapult);

            if (hasValidCatapultTarget && (_assignedCatapultGroup != null || profileWantsCatapult))
            {
                bool launched = targetCatapult.EnqueueLaundryForLaunch(singleItem);
                if (!launched)
                {
                    Debug.LogWarning($"<color=orange>[WallTransferMachine]</color> '{name}' çamaşırı mancınık grubuna ({targetCatapult.ChannelID}) sundu ama mancınık kabul etmedi! Doğrudan çıkış noktasına bırakılıyor.");
                    DeliverDirectlyToDropPoint(singleItem);
                }
            }
            else
            {
                DeliverDirectlyToDropPoint(singleItem);
            }

            UpdateDisplay();
            yield return GetIntervalWait();
        }

        if (_idleSteamPS != null) _idleSteamPS.Stop();
        _isProcessing = false;
    }

    private void DeliverDirectlyToDropPoint(LaundryItemData itemData)
    {
        if (itemData == null) return;

        Vector3 spawnTarget = laundryDropPoint != null ? laundryDropPoint.position : transform.position;
        GameObject laundryObj = itemData.physicalObject;

        if (laundryObj == null && itemData.cachedData != null && itemData.cachedData.prefab != null && LaundryPool.Instance != null)
        {
            laundryObj = LaundryPool.Instance.Spawn(itemData.cachedData.prefab, spawnTarget);
        }

        if (laundryObj != null)
        {
            laundryObj.transform.position = spawnTarget;
            laundryObj.SetActive(true);

            if (laundryObj.TryGetComponent<LaundryBomb>(out var bomb))
            {
                bomb.InitializeThrow(spawnTarget, spawnTarget, null, itemData.cachedData);
                bomb.SetState(LaundryBomb.LaundryState.Wet);
            }
        }
    }

    private void TriggerMechanicalRecoil()
    {
        if (tickOrThudSound != null) tickOrThudSound.Play();
        if (_recoilCoroutine != null) StopCoroutine(_recoilCoroutine);
        _recoilCoroutine = StartCoroutine(RecoilRoutine());
    }

    private IEnumerator RecoilRoutine()
    {
        float kickY = _originalVisualPos.y - kickbackAmount;
        float kickX = _originalVisualPos.x + Random.Range(-rumbleAmount, rumbleAmount);
        machineVisual.localPosition = new Vector3(kickX, kickY, _originalVisualPos.z);
        yield return RecoilHoldWait;
        float elapsed = 0f;
        float duration = 0.08f;
        Vector3 fromPos = machineVisual.localPosition;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            machineVisual.localPosition = Vector3.Lerp(fromPos, _originalVisualPos, elapsed / duration);
            yield return null;
        }
        machineVisual.localPosition = _originalVisualPos;
        _recoilCoroutine = null;
    }

    private void UpdateDisplay()
    {
        int count = _queue.Count;
        if (count == _lastDisplayedCount) return;
        _lastDisplayedCount = count;

        if (countText != null) countText.text = count > 0 ? $"<color=#00E5FF>{count}</color>" : "";
    }

    #region Procedural Particle VFX
    private void SetupProceduralVFX()
    {
        Material smoothParticleMat = SharedParticleMaterial.Get();

        GameObject burstObj = new GameObject("VFX_TransferBurstSmoke");
        burstObj.transform.SetParent(smokeSpawnPoint, false);
        burstObj.transform.localPosition = Vector3.zero;
        burstObj.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        _burstSmokePS = burstObj.AddComponent<ParticleSystem>();
        _burstSmokePS.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystemRenderer burstRend = burstObj.GetComponent<ParticleSystemRenderer>();
        burstRend.sharedMaterial = smoothParticleMat;
        burstRend.sortingOrder = 500;
        var bMain = _burstSmokePS.main;
        bMain.playOnAwake = false; bMain.loop = false; bMain.duration = 0.2f;
        bMain.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.4f);
        bMain.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 4.0f);
        bMain.startSize = new ParticleSystem.MinMaxCurve(0.2f, 0.45f);
        bMain.startColor = new Color(0.95f, 0.95f, 0.98f, 0.8f);
        bMain.simulationSpace = ParticleSystemSimulationSpace.World;
        var bEmission = _burstSmokePS.emission; bEmission.enabled = true; bEmission.rateOverTime = 0f;
        bEmission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 6, 9) });
        var bShape = _burstSmokePS.shape; bShape.enabled = true; bShape.shapeType = ParticleSystemShapeType.Cone;
        bShape.angle = 15f; bShape.radius = 0.05f;
        var bSizeLife = _burstSmokePS.sizeOverLifetime; bSizeLife.enabled = true;
        AnimationCurve bCurve = new AnimationCurve(); bCurve.AddKey(0f, 0.4f); bCurve.AddKey(1f, 1.4f);
        bSizeLife.size = new ParticleSystem.MinMaxCurve(1f, bCurve);
        var bColorLife = _burstSmokePS.colorOverLifetime; bColorLife.enabled = true;
        Gradient bGrad = new Gradient();
        bGrad.SetKeys(new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.85f, 0.85f, 0.9f), 1f) },
                      new GradientAlphaKey[] { new GradientAlphaKey(0.8f, 0f), new GradientAlphaKey(0f, 1f) });
        bColorLife.color = bGrad;

        GameObject idleObj = new GameObject("VFX_TransferIdleSteam");
        idleObj.transform.SetParent(smokeSpawnPoint, false);
        idleObj.transform.localPosition = Vector3.zero;
        idleObj.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        _idleSteamPS = idleObj.AddComponent<ParticleSystem>();
        _idleSteamPS.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystemRenderer idleRend = idleObj.GetComponent<ParticleSystemRenderer>();
        idleRend.sharedMaterial = smoothParticleMat; idleRend.sortingOrder = 499;
        var iMain = _idleSteamPS.main;
        iMain.playOnAwake = false; iMain.loop = true; iMain.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.0f);
        iMain.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.0f);
        iMain.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.35f);
        iMain.startColor = new Color(0.9f, 0.92f, 0.95f, 0.25f);
        iMain.simulationSpace = ParticleSystemSimulationSpace.World;
        var iEmission = _idleSteamPS.emission; iEmission.enabled = true; iEmission.rateOverTime = 3f;
        var iShape = _idleSteamPS.shape; iShape.enabled = true; iShape.shapeType = ParticleSystemShapeType.Circle;
        iShape.radius = 0.05f;
        var iSizeLife = _idleSteamPS.sizeOverLifetime; iSizeLife.enabled = true;
        AnimationCurve iCurve = new AnimationCurve(); iCurve.AddKey(0f, 0.3f); iCurve.AddKey(1f, 1.3f);
        iSizeLife.size = new ParticleSystem.MinMaxCurve(1f, iCurve);
        var iColorLife = _idleSteamPS.colorOverLifetime; iColorLife.enabled = true;
        Gradient iGrad = new Gradient();
        iGrad.SetKeys(new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new GradientAlphaKey[] { new GradientAlphaKey(0.25f, 0f), new GradientAlphaKey(0f, 1f) });
        iColorLife.color = iGrad;
    }
    #endregion
}