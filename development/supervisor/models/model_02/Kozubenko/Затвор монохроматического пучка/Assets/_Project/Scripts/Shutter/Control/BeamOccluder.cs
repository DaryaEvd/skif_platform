using UnityEngine;

/// <summary>
/// Визуализатор влияния положения шторки на участок пучка после затвора.
/// Оценивает долю открытого сечения по bounds шторки и масштабирует визуальный цилиндр пучка.
/// </summary>
/// <remarks>
/// Это не физическая модель распространения излучения, а наглядный слой прототипа.
/// TODO: Заменить BeamOccluder на BeamModel + BeamVisualizer с параметрами пучка из конфигурации оборудования.
/// </remarks>
public class BeamOccluder : MonoBehaviour
{
    [Header("Links")]
    /// <summary>
    /// Источник положения шторки и точек Closed/Open.
    /// </summary>
    public BladeController bladeController;

    [Tooltip("Renderer самой шторки/диска. Лучше назначить MeshRenderer диска.")]
    /// <summary>
    /// Renderer подвижного элемента, bounds которого используется для оценки перекрытия.
    /// </summary>
    public Renderer bladeRenderer;

    [Tooltip("Renderer луча для определения его поперечного размера. Обычно BeamAfter или BeamBefore.")]
    /// <summary>
    /// Renderer пучка, задающий размер его поперечного сечения в сцене.
    /// </summary>
    public Renderer beamCrossSectionRenderer;

    /// <summary>
    /// Transform цилиндра пучка после затвора.
    /// </summary>
    public Transform beamAfter;

    /// <summary>
    /// Начальная точка участка пучка после затвора.
    /// </summary>
    public Transform afterStart;

    /// <summary>
    /// Конечная точка участка пучка после затвора.
    /// </summary>
    public Transform afterEnd;

    [Header("Tuning")]
    /// <summary>
    /// Минимальная видимая длина пучка, чтобы избежать мерцания около полного перекрытия.
    /// </summary>
    public float minVisible = 0.005f;

    private Vector3 _beamDir;
    private float _fullLen;

    private Vector3 _occlusionAxis;
    private float _beamHalfExtent;

    private void Start()
    {
        Recalc();
    }

    /// <summary>
    /// Пересчитывает направление пучка, полную длину и геометрические параметры перекрытия.
    /// Вызывается при старте; при изменении геометрии сцены может быть вызван повторно.
    /// </summary>
    private void Recalc()
    {
        if (afterStart == null || afterEnd == null)
            return;

        Vector3 v = afterEnd.position - afterStart.position;
        _fullLen = v.magnitude;
        _beamDir = (_fullLen > 1e-6f) ? (v / _fullLen) : Vector3.forward;

        _occlusionAxis = GetOcclusionAxis();

        if (beamCrossSectionRenderer != null)
            _beamHalfExtent = ProjectedHalfExtent(beamCrossSectionRenderer.bounds, _occlusionAxis);
        else
            _beamHalfExtent = 0.0f;

        if (bladeRenderer == null && bladeController != null && bladeController.blade != null)
            bladeRenderer = bladeController.blade.GetComponentInChildren<Renderer>();
    }

    private void Update()
    {
        if (beamAfter == null || afterStart == null || afterEnd == null || bladeRenderer == null)
            return;

        float open = ComputeOpenFractionFromBounds();
        float len = _fullLen * open;

        bool visible = len > minVisible;
        beamAfter.gameObject.SetActive(visible);
        if (!visible) return;

        Vector3 start = afterStart.position;
        Vector3 end = start + _beamDir * len;
        Vector3 mid = (start + end) * 0.5f;

        beamAfter.position = mid;

        Vector3 s = beamAfter.localScale;
        s.y = len * 0.5f;
        beamAfter.localScale = s;

        beamAfter.rotation = Quaternion.FromToRotation(Vector3.up, _beamDir);
    }

    private Vector3 GetOcclusionAxis()
    {
        if (bladeController != null &&
            bladeController.closedPoint != null &&
            bladeController.openPoint != null)
        {
            Vector3 v = bladeController.openPoint.position - bladeController.closedPoint.position;
            if (v.sqrMagnitude > 1e-8f)
                return v.normalized;
        }

        return Vector3.forward;
    }

    /// <summary>
    /// Вычисляет долю открытого сечения пучка в диапазоне 0..1 на основе пересечения проекций bounds.
    /// Значение 1 означает отсутствие перекрытия, 0 означает полное перекрытие.
    /// </summary>
    private float ComputeOpenFractionFromBounds()
    {
        Bounds bladeBounds = bladeRenderer.bounds;

        float bladeHalfExtent = ProjectedHalfExtent(bladeBounds, _occlusionAxis);
        float bladeCenter = Vector3.Dot(bladeBounds.center, _occlusionAxis);

        float beamCenter = Vector3.Dot(afterStart.position, _occlusionAxis);

        float beamMin = beamCenter - _beamHalfExtent;
        float beamMax = beamCenter + _beamHalfExtent;

        float bladeMin = bladeCenter - bladeHalfExtent;
        float bladeMax = bladeCenter + bladeHalfExtent;

        float overlap = IntervalOverlap(beamMin, beamMax, bladeMin, bladeMax);

        float blocked01 = (_beamHalfExtent > 1e-6f)
            ? Mathf.Clamp01(overlap / (2f * _beamHalfExtent))
            : 0f;

        return 1f - blocked01;
    }

    private static float IntervalOverlap(float aMin, float aMax, float bMin, float bMax)
    {
        float min = Mathf.Max(aMin, bMin);
        float max = Mathf.Min(aMax, bMax);
        return Mathf.Max(0f, max - min);
    }

    private static float ProjectedHalfExtent(Bounds b, Vector3 axis)
    {
        axis = axis.normalized;
        Vector3 e = b.extents;

        // Bounds Unity уже осево-ориентированы в world-space, поэтому используем проекцию extents на выбранную ось.
        return Mathf.Abs(axis.x) * e.x +
               Mathf.Abs(axis.y) * e.y +
               Mathf.Abs(axis.z) * e.z;
    }
}
