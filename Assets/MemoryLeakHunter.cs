using System;
using UnityEngine;

public class MemoryLeakHunter : MonoBehaviour
{
    private void Awake()
    {
        LogMemory("1. Scene Load Başı (Awake)");
    }

    private void Start()
    {
        LogMemory("2. Scene Start Başı");
    }

    public static void LogMemory(string stepName)
    {
        long mem = GC.GetTotalMemory(false) / 1024; // KB
        Debug.LogWarning($"<color=cyan>[BELLEK ADIMI]</color> {stepName} -> Anlık Managed Heap: <b>{mem:N0} KB</b>");
    }
}