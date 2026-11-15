using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Tilemaps;

public class SortingOrderDebugger : MonoBehaviour
{
    [Header("Filtre (Boş bırakılırsa sahnedeki her şeyi tarar)")]
    [Tooltip("Sadece belirli kelimeleri içeren objeleri görmek için (Örn: Wall, Floor, Overlay, Room)")]
    [SerializeField] private string nameFilter = "";
    [SerializeField] private bool includeInactive = false;

    [ContextMenu("Tüm Katman ve Sıralamaları Analiz Et")]
    public void DumpAllRenderers()
    {
        Renderer[] renderers = FindObjectsByType<Renderer>(
            includeInactive ? FindObjectsInactive.Include : FindObjectsInactive.Exclude,
            FindObjectsSortMode.None
        );

        List<RendererInfo> list = new List<RendererInfo>();

        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r == null) continue;

            if (!string.IsNullOrWhiteSpace(nameFilter) &&
                !r.gameObject.name.ToLower().Contains(nameFilter.ToLower()))
            {
                continue;
            }

            SortingGroup parentGroup = r.GetComponentInParent<SortingGroup>();
            string effectiveLayerName = parentGroup != null ? parentGroup.sortingLayerName : r.sortingLayerName;
            int effectiveLayerID = parentGroup != null ? parentGroup.sortingLayerID : r.sortingLayerID;
            int effectiveOrder = parentGroup != null ? parentGroup.sortingOrder : r.sortingOrder;
            int layerValue = SortingLayer.GetLayerValueFromID(effectiveLayerID);

            string extraNote = "";
            if (parentGroup != null)
                extraNote += $" [SortingGroup Override: {parentGroup.name}]";

            if (r is TilemapRenderer tr)
                extraNote += $" [Tilemap Mode: {tr.mode}]";

            list.Add(new RendererInfo
            {
                objName = GetHierarchyPath(r.transform),
                rendererType = r.GetType().Name,
                layerName = effectiveLayerName,
                layerValue = layerValue,
                orderInLayer = effectiveOrder,
                posZ = r.transform.position.z,
                posY = r.transform.position.y,
                extra = extraNote
            });
        }

        // Unity'nin gerçek çizim sırasına göre sırala (En alttan en üste)
        list.Sort((a, b) =>
        {
            int cmp = a.layerValue.CompareTo(b.layerValue);
            if (cmp != 0) return cmp;
            cmp = a.orderInLayer.CompareTo(b.orderInLayer);
            if (cmp != 0) return cmp;
            return b.posZ.CompareTo(a.posZ);
        });

        StringBuilder sb = new StringBuilder();
        sb.AppendLine($"<color=cyan><b>=== 2D RENDER SIRALAMA RAPORU ({list.Count} Obje - Alttan Üste) ===</b></color>");
        sb.AppendLine($"Graphics Transparency Sort Mode: <b>{GraphicsSettings.transparencySortMode}</b> | Axis: {GraphicsSettings.transparencySortAxis}\n");

        for (int i = 0; i < list.Count; i++)
        {
            var item = list[i];
            sb.AppendLine(
                $"<b>#{i + 1}</b> [{item.layerName} (L:{item.layerValue}) | Order: <b>{item.orderInLayer}</b> | Z: {item.posZ:F2} | Y: {item.posY:F2}] " +
                $"-> <b>{item.objName}</b> ({item.rendererType}){item.extra}"
            );
        }

        Debug.Log(sb.ToString());
    }

    private string GetHierarchyPath(Transform t)
    {
        if (t.parent == null) return t.name;
        return $"{t.parent.name}/{t.name}";
    }

    private struct RendererInfo
    {
        public string objName;
        public string rendererType;
        public string layerName;
        public int layerValue;
        public int orderInLayer;
        public float posZ;
        public float posY;
        public string extra;
    }
}