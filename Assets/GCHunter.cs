using System;
using UnityEngine;

public class GCHunter : MonoBehaviour
{
    private long _lastMem = 0;

    private void Update()
    {
        long currentMem = GC.GetTotalMemory(false);
        long delta = currentMem - _lastMem;
        _lastMem = currentMem;

        // Tek bir karede 50 KB'dan fazla çöp üreten anları logla
        if (delta > 50 * 1024)
        {
            Debug.LogError($"[GC KAÇAĞI YAKALANDI] Bu karede tam {delta / 1024} KB çöp üretildi! Zaman: {Time.timeSinceLevelLoad:F1}s");
        }
    }
}