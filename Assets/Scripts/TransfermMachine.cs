using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class WallTransferMachine : MonoBehaviour
{
    public static WallTransferMachine Instance { get; private set; }

    [Header("Referanslar")]
    [SerializeField] private Transform machineVisual;
    [SerializeField] private ModularPipeBulge intakePipeBulge;
    [SerializeField] private Transform smokeSpawnPoint;
    [SerializeField] private TextMeshPro countText;

    [Header("Oda Kilidi & Hedef Çıkış")]
    [SerializeField] private RoomUnlockZone targetRoomUnlock;
    [SerializeField] private Transform laundryDropPoint;

    [Header("Tekli İşleme Hızı & Ritim")]
    [SerializeField] private float itemProcessInterval = 0.14f;
    [SerializeField] private AudioSource tickOrThudSound;

    [Header("Mekanik Tepme (Recoil / Rumble)")]
    [SerializeField] private float kickbackAmount = 0.08f;
    [SerializeField] private float rumbleAmount = 0.02f;

    private readonly List<LaundryItemData> _queue = new();
    private bool _isProcessing = false;
    private Vector3 _originalVisualPos;
    private Coroutine _recoilCoroutine;

    private ParticleSystem _burstSmokePS;
    private ParticleSystem _idleSteamPS;

    public Transform LaundryDropPoint => laundryDropPoint != null ? laundryDropPoint : transform;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }

        if (machineVisual == null) machineVisual = transform;
        _originalVisualPos = machineVisual.localPosition;
        if (smokeSpawnPoint == null) smokeSpawnPoint = transform;
        if (laundryDropPoint == null) laundryDropPoint = transform;

        SetupProceduralVFX();
        UpdateDisplay();
        Debug.Log("<color=cyan>[TRANSFER]</color> Sistem uyandı ve hazır.");
    }

    public void ReceiveFromWashers(List<LaundryItemData> items)
    {
        if (items == null || items.Count == 0) return;
        
        Debug.Log($"<color=cyan>[TRANSFER]</color> Yıkamadan {items.Count} adet çamaşır geldi!");
        _queue.AddRange(items);
        UpdateDisplay();

        if (intakePipeBulge != null) intakePipeBulge.TriggerBulge();

        if (!_isProcessing)
        {
            Debug.Log("<color=cyan>[TRANSFER]</color> İşlem motoru başlatılıyor...");
            StartCoroutine(SingleItemProcessRoutine());
        }
    }

  private IEnumerator SingleItemProcessRoutine()
    {
        _isProcessing = true;

        while (_queue.Count > 0)
        {
            if (targetRoomUnlock != null && !targetRoomUnlock.IsUnlocked)
            {
                Debug.LogWarning("<color=cyan>[TRANSFER]</color> Kurutma Odası KİLİTLİ! Çamaşırlar boruda bekliyor...");
                if (_idleSteamPS != null && _idleSteamPS.isPlaying) _idleSteamPS.Stop();
                yield return new WaitForSeconds(0.4f);
                continue;
            }

            if (_idleSteamPS != null && !_idleSteamPS.isPlaying) _idleSteamPS.Play();

            LaundryItemData singleItem = _queue[0];
            _queue.RemoveAt(0);
            
            Debug.Log($"<color=cyan>[TRANSFER]</color> Duvardan {singleItem.assetName} basılıyor. Kuyrukta kalan: {_queue.Count}");

            TriggerMechanicalRecoil();
            if (_burstSmokePS != null) _burstSmokePS.Play();

            // --- KESİN ÇÖZÜM: DOĞRUDAN MANCINIĞA VEYA MANAGER'A BAĞLANTI ---
            if (CatapultManager.Instance != null)
            {
                Debug.Log($"<color=cyan>[TRANSFER]</color> Çamaşır CatapultManager'a paslanıyor...");
                CatapultManager.Instance.EnqueueLaundryForLaunch(singleItem);
            }
            else
            {
                // Eğer sahnede CatapultManager scripti unutulduysa sahnede açık olan ilk mancınığı bul ve direkt fırlat!
                LaundryCatapult fallbackCatapult = FindFirstObjectByType<LaundryCatapult>();
                if (fallbackCatapult != null && fallbackCatapult.IsUnlocked)
                {
                    Debug.LogWarning($"<color=yellow>[TRANSFER]</color> CatapultManager bulunamadı! Çamaşır direkt fallback mancınığa atıldı.");
                    fallbackCatapult.TryLaunch(singleItem);
                }
                else if (DryerRoomManager.Instance != null)
                {
                    Debug.LogWarning($"<color=cyan>[TRANSFER]</color> Mancınık bulunamadı! Çamaşır DryerRoom'a aktarılıyor.");
                    DryerRoomManager.Instance.ReceiveSingleLaundry(singleItem);
                }
            }

            UpdateDisplay();
            yield return new WaitForSeconds(itemProcessInterval);
        }

        Debug.Log("<color=cyan>[TRANSFER]</color> Kuyruk bitti, makine durdu.");
        if (_idleSteamPS != null) _idleSteamPS.Stop();
        _isProcessing = false;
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
        yield return new WaitForSeconds(0.025f);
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
        if (countText != null) countText.text = _queue.Count > 0 ? $"<color=#00E5FF>{_queue.Count}</color>" : "";
    }

    #region Procedural Particle VFX
    private void SetupProceduralVFX()
    {
        Material smoothParticleMat = CreateSmoothParticleMaterial();
        GameObject burstObj = new GameObject("VFX_TransferBurstSmoke");
        burstObj.transform.SetParent(smokeSpawnPoint, false);
        burstObj.transform.localPosition = Vector3.zero;
        burstObj.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        _burstSmokePS = burstObj.AddComponent<ParticleSystem>();
        _burstSmokePS.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystemRenderer burstRend = burstObj.GetComponent<ParticleSystemRenderer>();
        burstRend.material = smoothParticleMat;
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
        idleRend.material = smoothParticleMat; idleRend.sortingOrder = 499;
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
    private Material CreateSmoothParticleMaterial()
    {
        int res = 32;
        Texture2D tex = new Texture2D(res, res, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear; tex.wrapMode = TextureWrapMode.Clamp;
        Vector2 center = new Vector2((res - 1) * 0.5f, (res - 1) * 0.5f);
        float maxDist = (res - 1) * 0.5f;
        for (int y = 0; y < res; y++) {
            for (int x = 0; x < res; x++) {
                float dist = Vector2.Distance(new Vector2(x, y), center);
                float alpha = Mathf.SmoothStep(1f, 0f, Mathf.Clamp01(dist / maxDist));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        tex.Apply();
        Material mat = new Material(Shader.Find("Sprites/Default")); mat.mainTexture = tex; return mat;
    }
    #endregion
}