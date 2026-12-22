using System.Collections.Generic;
using UnityEngine;

public class DecompositionManager : MonoBehaviour
{
    public Transform root;
    public SelectionManager selectionManager;
    public Camera targetCamera;

    public float explodeFactor = 0.8f;
    public float minExplodeOffset = 0.2f;
    public float extraSpacing = 0.15f;
    public float moveSpeed = 3f;
    public float rotateBackSpeed = 180f;

    public bool Exploded { get; private set; }

    private class PartState
    {
        public TwinObjectView view;
        public Vector3 initialWorldPosition;
        public Quaternion initialWorldRotation;
        public Vector3 explodedWorldPosition;
        public float radius;
        public Vector3 initialCenter;
    }

    private readonly List<PartState> parts = new List<PartState>();

    // Caches the initial and exploded poses for all top-level parts.
    private void Start()
    {
        CacheParts();
    }

    // Moves parts toward their current stable pose every frame.
    private void Update()
    {
        UpdateParts();
    }

    // Toggles between assembled and exploded states.
    public void ToggleExplode()
    {
        SetExploded(!Exploded);
    }

    // Switches the decomposition mode and clears selection when collapsing.
    public void SetExploded(bool exploded)
    {
        Exploded = exploded;

        if (!Exploded && selectionManager != null)
            selectionManager.ClearSelection();
    }

    // Snaps a part directly to its assembled or exploded pose.
    public void SnapToStablePose(TwinObjectView view)
    {
        PartState state = FindState(view);
        if (state == null)
            return;

        view.transform.position = Exploded ? state.explodedWorldPosition : state.initialWorldPosition;
        view.transform.rotation = state.initialWorldRotation;
    }

    // Returns the current target position for a part.
    public Vector3 GetStableWorldPosition(TwinObjectView view)
    {
        PartState state = FindState(view);
        if (state == null)
            return view.transform.position;

        return Exploded ? state.explodedWorldPosition : state.initialWorldPosition;
    }

    // Returns the stable rotation recorded for a part.
    public Quaternion GetStableWorldRotation(TwinObjectView view)
    {
        PartState state = FindState(view);
        if (state == null)
            return view.transform.rotation;

        return state.initialWorldRotation;
    }

    // Finds the cached state entry for a specific view.
    private PartState FindState(TwinObjectView view)
    {
        for (int i = 0; i < parts.Count; i++)
        {
            if (parts[i].view == view)
                return parts[i];
        }
        return null;
    }

    // Computes exploded target positions for the visible top-level parts.
    private void CacheParts()
    {
        parts.Clear();

        List<TwinObjectView> topViews = new List<TwinObjectView>();
        foreach (Transform child in root)
        {
            TwinObjectView view = child.GetComponent<TwinObjectView>();
            if (view != null)
                topViews.Add(view);
        }

        if (topViews.Count == 0)
            return;

        Bounds rootBounds = GetBounds(root);
        Vector3 rootCenter = rootBounds.center;

        Vector3[] targetCenters = new Vector3[topViews.Count];
        float[] radii = new float[topViews.Count];
        Vector3 planeNormal = GetDecompositionPlaneNormal(rootCenter);
        Vector3 planeRight = GetDecompositionPlaneRight(planeNormal);
        Vector3 planeUp = Vector3.Cross(planeNormal, planeRight).normalized;

        for (int i = 0; i < topViews.Count; i++)
        {
            TwinObjectView view = topViews[i];
            Bounds b = view.GetWorldBounds();

            PartState state = new PartState();
            state.view = view;
            state.initialWorldPosition = view.transform.position;
            state.initialWorldRotation = view.transform.rotation;
            state.initialCenter = b.center;
            state.radius = Mathf.Max(GetScaledValue(0.05f), b.extents.magnitude) + GetScaledValue(extraSpacing);

            Vector3 toPart = b.center - rootCenter;
            Vector2 screenOffset = new Vector2(
                Vector3.Dot(toPart, planeRight),
                Vector3.Dot(toPart, planeUp)
            );

            Vector2 dir2D = screenOffset;
            if (dir2D.sqrMagnitude < 0.0001f)
                dir2D = GetFallbackPlaneDirection(i);
            dir2D.Normalize();

            Vector3 dir = planeRight * dir2D.x + planeUp * dir2D.y;
            dir.Normalize();

            float offset = Mathf.Max(GetScaledValue(minExplodeOffset), state.radius * explodeFactor);
            targetCenters[i] = b.center + dir * offset;
            radii[i] = state.radius;

            parts.Add(state);
        }

        ResolveOverlaps(targetCenters, radii);

        for (int i = 0; i < parts.Count; i++)
        {
            Vector3 shift = targetCenters[i] - parts[i].initialCenter;
            parts[i].explodedWorldPosition = parts[i].initialWorldPosition + shift;
        }
    }

    // Pushes exploded target centers apart to reduce visual overlap.
    private void ResolveOverlaps(Vector3[] centers, float[] radii)
    {
        for (int iter = 0; iter < 12; iter++)
        {
            for (int i = 0; i < centers.Length; i++)
            {
                for (int j = i + 1; j < centers.Length; j++)
                {
                    Vector3 delta = centers[j] - centers[i];
                    float dist = delta.magnitude;
                    float minDist = radii[i] + radii[j];

                    if (dist >= minDist)
                        continue;

                    Vector3 dir = dist > 0.0001f ? delta / dist : Vector3.right;
                    float push = (minDist - dist) * 0.5f;

                    centers[i] -= dir * push;
                    centers[j] += dir * push;
                }
            }
        }
    }

    // Smoothly moves unselected parts toward their current targets.
    private void UpdateParts()
    {
        float posStep = GetScaledValue(moveSpeed) * Time.deltaTime;
        float rotStep = rotateBackSpeed * Time.deltaTime;

        TwinObjectView selected = selectionManager != null ? selectionManager.Selected : null;

        foreach (PartState state in parts)
        {
            if (state.view == selected)
                continue;

            Vector3 targetPos = Exploded ? state.explodedWorldPosition : state.initialWorldPosition;
            Quaternion targetRot = state.initialWorldRotation;

            state.view.transform.position = Vector3.MoveTowards(
                state.view.transform.position,
                targetPos,
                posStep
            );

            state.view.transform.rotation = Quaternion.RotateTowards(
                state.view.transform.rotation,
                targetRot,
                rotStep
            );
        }
    }

    // Builds bounds for the full hierarchy under a transform.
    private Bounds GetBounds(Transform t)
    {
        Renderer[] renderers = t.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length > 0)
        {
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                b.Encapsulate(renderers[i].bounds);
            return b;
        }

        return new Bounds(t.position, Vector3.one);
    }

    // Scales editor-tuned distances by the imported root scale.
    private float GetScaledValue(float value)
    {
        return value * GetRootScaleFactor();
    }

    // Picks the plane normal used to spread parts apart.
    private Vector3 GetDecompositionPlaneNormal(Vector3 rootCenter)
    {
        if (targetCamera != null)
        {
            Vector3 toCamera = targetCamera.transform.position - rootCenter;
            if (toCamera.sqrMagnitude > 0.0001f)
                return toCamera.normalized;

            return targetCamera.transform.forward;
        }

        return Vector3.forward;
    }

    // Picks a stable right axis inside the decomposition plane.
    private Vector3 GetDecompositionPlaneRight(Vector3 planeNormal)
    {
        if (targetCamera != null)
        {
            Vector3 right = Vector3.ProjectOnPlane(targetCamera.transform.right, planeNormal);
            if (right.sqrMagnitude > 0.0001f)
                return right.normalized;
        }

        Vector3 axis = Vector3.Cross(planeNormal, Vector3.up);
        if (axis.sqrMagnitude < 0.0001f)
            axis = Vector3.Cross(planeNormal, Vector3.right);
        return axis.normalized;
    }

    // Provides a fallback direction when a part starts at the center.
    private Vector2 GetFallbackPlaneDirection(int index)
    {
        switch (index % 4)
        {
            case 0:
                return Vector2.right;
            case 1:
                return Vector2.up;
            case 2:
                return Vector2.left;
            default:
                return Vector2.down;
        }
    }

    // Derives a simple scale multiplier from the root transform.
    private float GetRootScaleFactor()
    {
        if (root == null)
            return 1f;

        Vector3 scale = root.lossyScale;
        float maxAxis = Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));
        return Mathf.Max(1f, maxAxis);
    }
}
