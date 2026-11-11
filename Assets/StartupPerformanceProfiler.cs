using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Profiling;

public class ComprehensiveBenchmarkProfiler : MonoBehaviour
{
    [Header("Süre Ayarları (Saniye)")]
    [SerializeField] private float interimReportTime = 60f; // 1. Dakika Ara Raporu
    [SerializeField] private float totalTestDuration = 120f; // 2. Dakika Final Raporu
    [SerializeField] private float spikeThresholdMs = 33.3f; // 30 FPS altı takılmalar

    [Header("Ekran Göstergesi (F3 ile aç/kapa)")]
    [SerializeField] private bool showOnScreenUI = true;

    // Profiler Dahili Alt Sistem Sayaçları
    private Recorder _mainThreadRecorder;
    private Recorder _renderThreadRecorder;
    private Recorder _physics2DRecorder;
    private Recorder _gcCollectRecorder;
    private Recorder _scriptsUpdateRecorder;
    private Recorder _uiTextMeshProRecorder;

    private struct FrameSnapshot
    {
        public float timeStamp;
        public float durationMs;
        public long gcAllocBytes;
        public float physicsMs;
        public float scriptsMs;
        public float uiMs;
        public int laundryCount;
        public int puddleCount;
    }

    private readonly List<FrameSnapshot> _recordedFrames = new List<FrameSnapshot>(7500);

    private float _elapsedTime = 0f;
    private bool _testRunning = true;
    private long _lastRecordedMemory = 0;
    private long _totalAllocatedBytes = 0;

    private float _minFps = float.MaxValue;
    private float _maxFps = 0f;
    private float _worstFrameTimeMs = 0f;
    private int _spikeCount = 0;

    private bool _interimReportDone = false;
    private string _latestReportText = "Test devam ediyor... (60. saniyede ilk rapor ekrana ve konsola gelecek)";
    private Vector2 _scrollPos = Vector2.zero;

    private void Awake()
    {
        DontDestroyOnLoad(gameObject);
        _lastRecordedMemory = GC.GetTotalMemory(false);

        // Unity'nin C++ çekirdeğindeki dahili sampler'lara doğrudan kanca at
        _mainThreadRecorder = Recorder.Get("Main Thread");
        _renderThreadRecorder = Recorder.Get("Render Thread");
        _physics2DRecorder = Recorder.Get("Physics2D.Update");
        _gcCollectRecorder = Recorder.Get("GC.Collect");
        _scriptsUpdateRecorder = Recorder.Get("UpdateBehaviour");
        _uiTextMeshProRecorder = Recorder.Get("TextMeshPro.GenerateTextMesh");
    }

    private void Start()
    {
        StartCoroutine(BenchmarkRoutine());
    }

    private IEnumerator BenchmarkRoutine()
    {
        while (_elapsedTime < totalTestDuration)
        {
            float frameStart = Time.realtimeSinceStartup;
            yield return null;

            float frameDelta = (Time.realtimeSinceStartup - frameStart) * 1000f;
            _elapsedTime += Time.unscaledDeltaTime;

            // Garbage Collection (Yönetilen Heap Artışı)
            long currentMemory = GC.GetTotalMemory(false);
            long frameAlloc = Math.Max(0, currentMemory - _lastRecordedMemory);
            _lastRecordedMemory = currentMemory;
            _totalAllocatedBytes += frameAlloc;

            // FPS ve Donma Hesabı
            float currentFps = 1000f / Mathf.Max(0.001f, frameDelta);
            if (_elapsedTime > 0.5f)
            {
                if (currentFps < _minFps) _minFps = currentFps;
                if (currentFps > _maxFps) _maxFps = currentFps;
            }

            if (frameDelta > _worstFrameTimeMs) _worstFrameTimeMs = frameDelta;
            if (frameDelta >= spikeThresholdMs) _spikeCount++;

            // Alt Sistem Süreleri (ms)
            float physicsTime = GetRecorderMs(_physics2DRecorder);
            float scriptsTime = GetRecorderMs(_scriptsUpdateRecorder);
            float uiTime = GetRecorderMs(_uiTextMeshProRecorder);

            int dirtyCount = LaundryBot.AllDirtyLaundries != null ? LaundryBot.AllDirtyLaundries.Count : 0;
            int puddleCount = LaundryBot.AllPuddles != null ? LaundryBot.AllPuddles.Count : 0;

            _recordedFrames.Add(new FrameSnapshot
            {
                timeStamp = _elapsedTime,
                durationMs = frameDelta,
                gcAllocBytes = frameAlloc,
                physicsMs = physicsTime,
                scriptsMs = scriptsTime,
                uiMs = uiTime,
                laundryCount = dirtyCount,
                puddleCount = puddleCount
            });

            // 1. DAKİKA ARA RAPORU (60s)
            if (!_interimReportDone && _elapsedTime >= interimReportTime)
            {
                _interimReportDone = true;
                GenerateReport("1. DAKİKA ARA RAPORU (0 - 60s)", 0f, interimReportTime);
            }
        }

        _testRunning = false;
        // 2. DAKİKA FİNAL RAPORU (120s)
        GenerateReport("2. DAKİKA FİNAL RAPORU (0 - 120s)", 0f, totalTestDuration);
    }

    private float GetRecorderMs(Recorder recorder)
    {
        if (recorder != null && recorder.isValid && recorder.enabled)
        {
            return recorder.elapsedNanoseconds / 1000000f;
        }
        return 0f;
    }

    private void GenerateReport(string title, float fromSec, float toSec)
    {
        List<FrameSnapshot> slice = _recordedFrames.FindAll(f => f.timeStamp >= fromSec && f.timeStamp <= toSec);
        if (slice.Count == 0) return;

        float totalMs = 0f;
        long totalAlloc = 0;
        float totalPhysics = 0f;
        float totalScripts = 0f;
        float totalUI = 0f;

        FrameSnapshot peak = default;

        for (int i = 0; i < slice.Count; i++)
        {
            FrameSnapshot f = slice[i];
            totalMs += f.durationMs;
            totalAlloc += f.gcAllocBytes;
            totalPhysics += f.physicsMs;
            totalScripts += f.scriptsMs;
            totalUI += f.uiMs;

            if (f.durationMs > peak.durationMs)
            {
                peak = f;
            }
        }

        float avgDuration = totalMs / slice.Count;
        float avgFps = 1000f / Mathf.Max(0.001f, avgDuration);
        float avgPhysics = totalPhysics / slice.Count;
        float avgScripts = totalScripts / slice.Count;
        float avgUI = totalUI / slice.Count;

        long reservedMemMB = Profiler.GetTotalReservedMemoryLong() / (1024 * 1024);
        long allocatedMemMB = Profiler.GetTotalAllocatedMemoryLong() / (1024 * 1024);
        long monoHeapMB = GC.GetTotalMemory(false) / (1024 * 1024);

        StringBuilder sb = new StringBuilder();
        sb.AppendLine($"==================== [ {title} ] ====================");
        sb.AppendLine($"⏱️ Süre Dilimi: {fromSec:F0}s - {toSec:F0}s ({slice.Count} kare)");
        sb.AppendLine($"📊 FPS Dağılımı: Ortalama {avgFps:F1} FPS | Min: {_minFps:F1} FPS | Max: {_maxFps:F1} FPS");
        sb.AppendLine($"🚨 Donma (Spike > 33ms): {_spikeCount} adet kare");
        sb.AppendLine($"💾 RAM Durumu: Rezerve: {reservedMemMB} MB | Aktif: {allocatedMemMB} MB | Mono Heap: {monoHeapMB} MB");
        sb.AppendLine($"🗑️ Üretilen Toplam Çöp (GC Alloc): {(totalAlloc / (1024f * 1024f)):F2} MB");
        sb.AppendLine("----------------------------------------------------------------------");
        sb.AppendLine("🔍 KAYNAK SÖMÜREN ALT SİSTEMLER (Kare Başına Ortalama Harcanan Süre):");
        sb.AppendLine($"  • C# Script Döngüleri (UpdateBehaviour): {avgScripts:F2} ms");
        sb.AppendLine($"  • Fizik Motoru (Physics2D.Update): {avgPhysics:F2} ms");
        sb.AppendLine($"  • UI / Sayaç Çizimi (TextMeshPro): {avgUI:F2} ms");
        sb.AppendLine("----------------------------------------------------------------------");
        sb.AppendLine($"💥 EN KÖTÜ AN (PEAK SPIKE): {peak.durationMs:F1} ms ({(1000f / Mathf.Max(0.001f, peak.durationMs)):F1} FPS)");
        sb.AppendLine($"   Gerçekleştiği An: {peak.timeStamp:F1}. saniye");
        sb.AppendLine($"   O Karedeki Çöp (GC): {peak.gcAllocBytes / 1024f:F0} KB");
        sb.AppendLine($"   O Andaki Yük -> Çamaşır: {peak.laundryCount} | Su/Çamur: {peak.puddleCount}");
        sb.AppendLine("----------------------------------------------------------------------");

        // Kesin Teşhis ve Adres Gösterme
        if (peak.gcAllocBytes > 1024 * 300)
        {
            sb.AppendLine("👉 [KESİN TEŞHİS]: Bellek Fırtınası (GC Spike)! Kodlar her karede yeni dizi/obje açıp RAM'i şişiriyor.");
        }
        else if (avgPhysics > 5.0f || peak.laundryCount > 60)
        {
            sb.AppendLine("👉 [KESİN TEŞHİS]: Physics2D Sömürüsü! Sahnede biriken çamaşırların RigidBody ve Collider çarpışmaları CPU'yu kilitliyor.");
        }
        else if (avgScripts > 8.0f)
        {
            sb.AppendLine("👉 [KESİN TEŞHİS]: C# Script Döngü Darboğazı! LaundryBot, Fan veya CharacterManager içindeki Update() fonksiyonları ağır geliyor.");
        }
        else
        {
            sb.AppendLine("👉 [KESİN TEŞHİS]: Render / Draw Call Darboğazı! Sprite'ların sorting order ve materyal çeşitliliği GPU/Draw thread'ini yoruyor.");
        }
        sb.AppendLine("======================================================================");

        _latestReportText = sb.ToString();

        // KESİN GÖRÜNSÜN DİYE: Kırmızı Error Log olarak basıyoruz (Konsolda filtreye takılmaz!)
        Debug.LogError(_latestReportText);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.F3))
        {
            showOnScreenUI = !showOnScreenUI;
        }
    }

    private void OnGUI()
    {
        if (!showOnScreenUI) return;

        GUIStyle headerStyle = new GUIStyle(GUI.skin.box)
        {
            alignment = TextAnchor.UpperLeft,
            fontSize = 11
        };
        headerStyle.normal.textColor = Color.white;

        // Üst Bilgi Kutusu
        Rect topRect = new Rect(10, 10, 420, 110);
        GUI.Box(topRect, GUIContent.none);
        GUILayout.BeginArea(topRect);
        GUILayout.Label($"<b>BENCHMARK:</b> {(_testRunning ? "<color=green>CANLI ÖLÇÜLÜYOR</color>" : "<color=red>BİTTİ</color>")} (F3: Aç/Kapat)", headerStyle);
        GUILayout.Label($"Süre: <b>{_elapsedTime:F1}s / {totalTestDuration:F0}s</b> | Min FPS: <b>{_minFps:F1}</b> | Spike: <b>{_spikeCount}</b>", headerStyle);
        GUILayout.Label($"Toplam GC Alloc: <b>{(_totalAllocatedBytes / (1024f * 1024f)):F1} MB</b>", headerStyle);
        GUILayout.Label("60s ve 120s raporları aşağıda canlı akacaktır.", headerStyle);
        GUILayout.EndArea();

        // Detaylı Canlı Rapor Penceresi (Konsolu açmaya bile gerek bırakmaz)
        Rect reportRect = new Rect(10, 130, 520, 280);
        GUI.Box(reportRect, GUIContent.none);
        GUILayout.BeginArea(reportRect);
        GUILayout.Label("<b>DETAYLI RAPOR ÇIKTISI:</b>", headerStyle);
        _scrollPos = GUILayout.BeginScrollView(_scrollPos, GUILayout.Width(500), GUILayout.Height(240));
        GUILayout.TextArea(_latestReportText, GUILayout.ExpandHeight(true));
        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }
}