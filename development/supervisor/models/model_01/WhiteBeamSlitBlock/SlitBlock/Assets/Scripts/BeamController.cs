using UnityEngine;

/// <summary>
/// Rebuilds the beam mesh according to the current shutter positions.
/// </summary>
public class BeamController : MonoBehaviour
{
    public enum CloseDirection
    {
        TowardPos,
        TowardNeg
    }

    /// <summary>
    /// Describes how one shutter drive contributes to beam closing.
    /// </summary>
    [System.Serializable]
    public class ShutterLink
    {
        public ShutterMoverController mover;
        public CloseDirection closeDirection = CloseDirection.TowardPos;

        [Tooltip("Координата mover-а, когда шторка только начинает резать луч")]
        public float contactPoint = 0.01f;

        [Tooltip("Координата mover-а, когда шторка полностью перекрывает луч")]
        public float fullBlockPoint = 0.05f;
    }

    [Header("Beam")]
    [SerializeField] private Transform beamOut;
    [SerializeField] private Transform beamStartPoint;
    [SerializeField] private Transform aperturePlanePoint;
    [SerializeField] private Transform beamEndPoint;

    [Header("Shutters")]
    [SerializeField] private ShutterLink left;
    [SerializeField] private ShutterLink right;
    [SerializeField] private ShutterLink top;
    [SerializeField] private ShutterLink bottom;

    [Header("Open beam shape")]
    [SerializeField] private float openWidth = 0.01f;
    [SerializeField] private float openHeight = 0.01f;
    [SerializeField] private float beamLength = 1f;
    [SerializeField] private float initialWidth = 1f;
    [SerializeField] private float initialHeight = 1f;
    [SerializeField] private bool showInputBeam = true;
    [SerializeField] private bool showOutputBeam = true;

    [Header("Open beam local position")]
    [SerializeField] private Vector3 openLocalPosition = new Vector3(13.5f, 13.5f, -46f);

    [Header("Visibility")]
    [SerializeField] private float epsilon = 0.0001f;

    [Header("Debug")]
    [SerializeField] private bool updateEveryFrame = true;

    private MeshFilter beamMeshFilter;
    private Mesh dynamicBeamMesh;

    private void Reset()
    {
        if (beamOut == null)
            beamOut = transform;
    }

    private void Start()
    {
        if (beamOut == null)
            beamOut = transform;

        EnsureBeamMesh();
        ApplyOpenBeam();
        UpdateBeam();
    }

    private void Update()
    {
        if (updateEveryFrame)
            UpdateBeam();
    }

    [ContextMenu("Apply Open Beam")]
    public void ApplyOpenBeam()
    {
        if (beamOut == null) return;

        EnsureBeamMesh();
        beamOut.localPosition = openLocalPosition;
        beamOut.localScale = Vector3.one;
        beamOut.gameObject.SetActive(true);
        BuildBeamMesh(InputWidth, InputHeight, 0f, 0f, InputWidth, InputHeight);
    }

    public void UpdateBeam()
    {
        if (beamOut == null ||
            left.mover == null || right.mover == null ||
            top.mover == null || bottom.mover == null)
        {
            Debug.LogWarning("BeamController: not all shutter movers are assigned.");
            return;
        }

        float left01 = GetBlock01(left);
        float right01 = GetBlock01(right);
        float top01 = GetBlock01(top);
        float bottom01 = GetBlock01(bottom);

        float fullWidth = InputWidth;
        float fullHeight = InputHeight;
        float leftCut = fullWidth * left01;
        float rightCut = fullWidth * right01;
        float topCut = fullHeight * top01;
        float bottomCut = fullHeight * bottom01;

        float width = fullWidth - leftCut - rightCut;
        float height = fullHeight - topCut - bottomCut;

        beamOut.gameObject.SetActive(true);

        // Смещение центра прошедшего пучка в плоскости апертуры.
        float shiftX = (leftCut - rightCut) * 0.5f;
        float shiftY = (bottomCut - topCut) * 0.5f;

        beamOut.localPosition = openLocalPosition;
        beamOut.localScale = Vector3.one;

        EnsureBeamMesh();
        BuildBeamMesh(fullWidth, fullHeight, shiftX, shiftY, width, height);

        Debug.Log(
            $"Beam | L={left01:F2} R={right01:F2} T={top01:F2} B={bottom01:F2} | " +
            $"W={width:F5} H={height:F5}"
        );
    }

    private float InputWidth => initialWidth > epsilon ? initialWidth : openWidth;
    private float InputHeight => initialHeight > epsilon ? initialHeight : openHeight;

    private void EnsureBeamMesh()
    {
        if (beamOut == null)
            return;

        beamMeshFilter = beamOut.GetComponent<MeshFilter>();
        if (beamMeshFilter == null)
            beamMeshFilter = beamOut.gameObject.AddComponent<MeshFilter>();

        if (dynamicBeamMesh == null)
        {
            dynamicBeamMesh = new Mesh
            {
                name = "Dynamic Aperture Beam Mesh"
            };
            dynamicBeamMesh.MarkDynamic();
        }

        if (beamMeshFilter.sharedMesh != dynamicBeamMesh)
            beamMeshFilter.sharedMesh = dynamicBeamMesh;
    }

    private void BuildBeamMesh(float inputWidth, float inputHeight, float apertureShiftX, float apertureShiftY, float outputWidth, float outputHeight)
    {
        if (dynamicBeamMesh == null)
            return;

        dynamicBeamMesh.Clear();

        bool hasAperture = outputWidth > epsilon && outputHeight > epsilon;
        if (!showInputBeam && (!showOutputBeam || !hasAperture))
            return;

        Vector3 start = GetBeamSectionLocalPosition(beamStartPoint, new Vector3(0f, 0f, beamLength));
        Vector3 aperture = GetBeamSectionLocalPosition(aperturePlanePoint, new Vector3(0f, 0f, beamLength * 0.5f));
        Vector3 end = GetBeamSectionLocalPosition(beamEndPoint, new Vector3(0f, 0f, -beamLength * 0.5f));

        System.Collections.Generic.List<Vector3> vertices = new System.Collections.Generic.List<Vector3>(24);
        System.Collections.Generic.List<int> triangles = new System.Collections.Generic.List<int>(72);

        if (showInputBeam)
        {
            Vector3[] inputStart = CreateSection(start, inputWidth, inputHeight, 0f, 0f);
            Vector3[] inputEnd = hasAperture
                ? CreateSection(aperture, outputWidth, outputHeight, apertureShiftX, apertureShiftY)
                : CreateSection(aperture, epsilon, epsilon, apertureShiftX, apertureShiftY);

            AddBeamSegment(vertices, triangles, inputStart, inputEnd, true, true);
        }

        if (showOutputBeam && hasAperture)
        {
            Vector3[] outputStart = CreateSection(aperture, outputWidth, outputHeight, apertureShiftX, apertureShiftY);
            Vector3[] outputEnd = CreateSection(end, outputWidth, outputHeight, apertureShiftX, apertureShiftY);
            AddBeamSegment(vertices, triangles, outputStart, outputEnd, false, true);
        }

        dynamicBeamMesh.SetVertices(vertices);
        dynamicBeamMesh.SetTriangles(triangles, 0);
        dynamicBeamMesh.RecalculateNormals();
        dynamicBeamMesh.RecalculateBounds();
    }

    private Vector3 GetBeamSectionLocalPosition(Transform point, Vector3 fallbackLocalPosition)
    {
        if (point == null || beamOut == null)
            return fallbackLocalPosition;

        // Точки можно поставить в сцене вручную; координаты переводятся в local-space Mesh объекта луча.
        return beamOut.InverseTransformPoint(point.position);
    }

    private static Vector3[] CreateSection(Vector3 center, float width, float height, float shiftX, float shiftY)
    {
        float halfWidth = Mathf.Max(width, 0f) * 0.5f;
        float halfHeight = Mathf.Max(height, 0f) * 0.5f;
        center.x += shiftX;
        center.y += shiftY;

        return new[]
        {
            center + new Vector3(-halfWidth, -halfHeight, 0f),
            center + new Vector3(halfWidth, -halfHeight, 0f),
            center + new Vector3(halfWidth, halfHeight, 0f),
            center + new Vector3(-halfWidth, halfHeight, 0f)
        };
    }

    private static void AddBeamSegment(System.Collections.Generic.List<Vector3> vertices, System.Collections.Generic.List<int> triangles, Vector3[] start, Vector3[] end, bool capStart, bool capEnd)
    {
        int baseIndex = vertices.Count;
        vertices.AddRange(start);
        vertices.AddRange(end);

        AddQuad(triangles, baseIndex + 0, baseIndex + 1, baseIndex + 5, baseIndex + 4);
        AddQuad(triangles, baseIndex + 1, baseIndex + 2, baseIndex + 6, baseIndex + 5);
        AddQuad(triangles, baseIndex + 2, baseIndex + 3, baseIndex + 7, baseIndex + 6);
        AddQuad(triangles, baseIndex + 3, baseIndex + 0, baseIndex + 4, baseIndex + 7);

        if (capStart)
            AddQuad(triangles, baseIndex + 3, baseIndex + 2, baseIndex + 1, baseIndex + 0);

        if (capEnd)
            AddQuad(triangles, baseIndex + 4, baseIndex + 5, baseIndex + 6, baseIndex + 7);
    }

    private static void AddQuad(System.Collections.Generic.List<int> triangles, int a, int b, int c, int d)
    {
        triangles.Add(a);
        triangles.Add(b);
        triangles.Add(c);
        triangles.Add(a);
        triangles.Add(c);
        triangles.Add(d);
    }

    private float GetBlock01(ShutterLink link)
    {
        if (link.mover == null)
            return 0f;

        float value = link.mover.GetAxisValue();

        // Сводим всё к "положительному смещению в сторону закрытия"
        float delta = link.closeDirection == CloseDirection.TowardPos
            ? value
            : -value;

        // contact/fullBlock всегда задаются как положительные значения от нуля
        float contact = link.contactPoint;
        float full = link.fullBlockPoint;

        if (delta <= contact)
            return 0f;

        if (delta >= full)
            return 1f;

        float denom = full - contact;
        if (Mathf.Abs(denom) < 1e-6f)
            return 0f;

        return Mathf.Clamp01((delta - contact) / denom);
    }
}
