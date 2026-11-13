using System.Collections.Generic;
using UnityEngine;

public class SplineRoute : MonoBehaviour
{
    [Header("Rota Noktaları (Sınırsız ekleyebilirsin)")]
    public List<Transform> controlPoints = new List<Transform>();

    [Range(5, 50)]
    [SerializeField] private int gizmoResolution = 20;
    [SerializeField] private Color gizmoColor = Color.green;

    [Header("Mesafe Tablosu (Sabit hız için)")]
    [Range(10, 100)]
    [SerializeField] private int samplesPerSegment = 40;

    private Vector3[] _pts;     // oyun başında alınan nokta kopyası (child'lar kayarsa rota kaymasın)
    private float[] _cumLen;
    private float[] _ts;
    private float _totalLength;
    private bool _built;

    public float TotalLength
    {
        get { EnsureBuilt(); return _totalLength; }
    }

    private void Awake()
    {
        Rebuild();
    }

    private void EnsureBuilt()
    {
        if (!_built) Rebuild();
    }

    /// <summary>
    /// Kontrol noktaları bilerek değiştirildiyse (runtime'da) bunu çağır.
    /// </summary>
    [ContextMenu("Rebuild")]
    public void Rebuild()
    {
        _built = true;
        _pts = null;

        if (!IsValid())
        {
            _cumLen = new float[] { 0f };
            _ts = new float[] { 0f };
            _totalLength = 0f;
            return;
        }

        // Konumların kopyasını al
        _pts = new Vector3[controlPoints.Count];
        for (int i = 0; i < _pts.Length; i++)
            _pts[i] = controlPoints[i].position;

        int n = (_pts.Length - 1) * samplesPerSegment;
        _cumLen = new float[n + 1];
        _ts = new float[n + 1];

        Vector3 prev = GetPoint(0f);
        for (int i = 1; i <= n; i++)
        {
            float t = (float)i / n;
            Vector3 curr = GetPoint(t);
            _ts[i] = t;
            _cumLen[i] = _cumLen[i - 1] + Vector3.Distance(prev, curr);
            prev = curr;
        }
        _totalLength = _cumLen[n];
    }

    private bool IsValid()
    {
        if (controlPoints == null || controlPoints.Count < 2) return false;
        for (int i = 0; i < controlPoints.Count; i++)
        {
            if (controlPoints[i] == null)
            {
                Debug.LogWarning($"[SplineRoute] controlPoints[{i}] boş!", this);
                return false;
            }
        }
        return true;
    }

    // ------------------------------------------------------------------
    //  METRE BAZLI API
    // ------------------------------------------------------------------

    public Vector3 GetPointAtDistance(float d)
    {
        return GetPoint(DistanceToT(d));
    }

    public Vector3 GetDirectionAtDistance(float d)
    {
        EnsureBuilt();
        const float step = 0.25f;
        float a = Mathf.Max(0f, d - step);
        float b = Mathf.Min(_totalLength, d + step);

        Vector3 dir = GetPointAtDistance(b) - GetPointAtDistance(a);
        return dir.sqrMagnitude > 1e-8f ? dir.normalized : Vector3.right;
    }

    public float GetClosestDistance(Vector3 worldPos)
    {
        return GetClosestDistanceInRange(worldPos, 0f, float.MaxValue);
    }

    /// <summary>
    /// Rota aynı yerden birden fazla geçiyorsa (girerken/çıkarken) sadece
    /// [minDist, maxDist] metre aralığında en yakın noktayı arar.
    /// </summary>
    public float GetClosestDistanceInRange(Vector3 worldPos, float minDist, float maxDist)
    {
        EnsureBuilt();
        if (_totalLength <= 0f) return 0f;

        minDist = Mathf.Clamp(minDist, 0f, _totalLength);
        maxDist = Mathf.Clamp(maxDist, minDist, _totalLength);

        int best = -1;
        float bestSqr = float.MaxValue;
        for (int i = 0; i < _ts.Length; i++)
        {
            if (_cumLen[i] < minDist || _cumLen[i] > maxDist) continue;

            float sqr = (GetPoint(_ts[i]) - worldPos).sqrMagnitude;
            if (sqr < bestSqr)
            {
                bestSqr = sqr;
                best = i;
            }
        }

        if (best < 0) return minDist;

        float lo = Mathf.Max(_cumLen[Mathf.Max(best - 1, 0)], minDist);
        float hi = Mathf.Min(_cumLen[Mathf.Min(best + 1, _cumLen.Length - 1)], maxDist);
        for (int k = 0; k < 20; k++)
        {
            float m1 = lo + (hi - lo) / 3f;
            float m2 = hi - (hi - lo) / 3f;
            if ((GetPointAtDistance(m1) - worldPos).sqrMagnitude < (GetPointAtDistance(m2) - worldPos).sqrMagnitude)
                hi = m2;
            else
                lo = m1;
        }
        return (lo + hi) * 0.5f;
    }

    /// <summary>
    /// controlPoints[index] noktasının rota başından mesafesi (metre). Tam ve belirsizlik yok.
    /// </summary>
    public float GetDistanceAtControlPoint(int index)
    {
        EnsureBuilt();
        if (_totalLength <= 0f || controlPoints.Count < 2) return 0f;
        index = Mathf.Clamp(index, 0, controlPoints.Count - 1);
        int sampleIndex = Mathf.Clamp(index * samplesPerSegment, 0, _cumLen.Length - 1);
        return _cumLen[sampleIndex];
    }

    private float DistanceToT(float d)
    {
        EnsureBuilt();
        if (_totalLength <= 0f) return 0f;

        d = Mathf.Clamp(d, 0f, _totalLength);

        int lo = 0;
        int hi = _cumLen.Length - 1;
        while (hi - lo > 1)
        {
            int mid = (lo + hi) / 2;
            if (_cumLen[mid] < d) lo = mid;
            else hi = mid;
        }

        float seg = _cumLen[hi] - _cumLen[lo];
        float k = seg > 0.00001f ? (d - _cumLen[lo]) / seg : 0f;
        return Mathf.Lerp(_ts[lo], _ts[hi], k);
    }

    // ------------------------------------------------------------------
    //  ESKİ API
    // ------------------------------------------------------------------

    public float GetApproximateLength(int resolution = 100)
    {
        return Mathf.Max(TotalLength, 1f);
    }

    public float GetClosestT(Vector3 worldPos, int resolution = 200)
    {
        float len = TotalLength;
        return len > 0f ? GetClosestDistance(worldPos) / len : 0f;
    }

    public Vector3 GetDirection(float t)
    {
        return GetDirectionAtDistance(Mathf.Clamp01(t) * TotalLength);
    }

    // ------------------------------------------------------------------
    //  HAM SPLINE
    // ------------------------------------------------------------------

    private Vector3 Pos(int i)
    {
        // Oyundayken kopyayı kullan, editörde (gizmo) canlı konumu kullan
        if (_pts != null && Application.isPlaying) return _pts[i];
        return controlPoints[i].position;
    }

    public Vector3 GetPoint(float t)
    {
        int count = controlPoints.Count;
        if (count < 2) return transform.position;

        t = Mathf.Clamp01(t);
        float scaledT = t * (count - 1);
        int seg = Mathf.Min(Mathf.FloorToInt(scaledT), count - 2);
        float segT = scaledT - seg;

        Vector3 p1 = Pos(seg);
        Vector3 p2 = Pos(seg + 1);
        Vector3 p0 = seg > 0 ? Pos(seg - 1) : 2f * p1 - p2;
        Vector3 p3 = (seg + 2 < count) ? Pos(seg + 2) : 2f * p2 - p1;

        return CatmullRom(p0, p1, p2, p3, segT);
    }

    private static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        return 0.5f * (
            (2f * p1) +
            (-p0 + p2) * t +
            (2f * p0 - 5f * p1 + 4f * p2 - p3) * (t * t) +
            (-p0 + 3f * p1 - 3f * p2 + p3) * (t * t * t)
        );
    }

    private void OnDrawGizmos()
    {
        if (controlPoints == null || controlPoints.Count < 2) return;
        for (int i = 0; i < controlPoints.Count; i++)
            if (controlPoints[i] == null) return;

        Gizmos.color = gizmoColor;
        Vector3 prev = controlPoints[0].position;

        int totalSteps = (controlPoints.Count - 1) * gizmoResolution;
        for (int i = 1; i <= totalSteps; i++)
        {
            float t = (float)i / totalSteps;
            Vector3 curr = GetPoint(t);
            Gizmos.DrawLine(prev, curr);
            prev = curr;
        }

        Gizmos.color = Color.yellow;
        for (int i = 0; i < controlPoints.Count; i++)
            Gizmos.DrawWireSphere(controlPoints[i].position, 0.2f);
    }
}