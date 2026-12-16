using UnityEngine;
using UnityEngine.EventSystems;

public class SceneCameraController : MonoBehaviour
{
    public Camera targetCamera;
    public Transform sceneRoot;
    public SelectionManager selectionManager;

    public bool autoFocusSelection = true;

    [Header("Orbit / Pan / Zoom")]
    public float orbitSpeed = 4f;
    public float panSpeed = 0.02f;
    public float zoomSpeed = 10f;
    public float smooth = 8f;
    public float minDistance = 0.2f;
    public float maxDistance = 100f;
    public float focusPadding = 1.4f;
    public float minimumFocusRadius = 0.3f;
    public float focusBoundsPadding = 0.04f;

    [Header("Collision")]
    public LayerMask collisionMask = ~0;
    public float cameraCollisionRadius = 0.12f;
    public float collisionPadding = 0.06f;
    public float selectedBoundsPadding = 0.06f;

    private Vector3 pivot;
    private Vector3 targetPivot;

    private float yaw;
    private float pitch;
    private float targetYaw;
    private float targetPitch;

    private float distance;
    private float targetDistance;


    private Vector3 initialPivot;
    private float initialYaw;
    private float initialPitch;
    private float initialDistance;
    private float initialFarClipPlane;

    private Bounds currentFocusBounds;
    private bool hasCurrentFocusBounds;

    // Captures the initial camera state and focus bounds.
    private void Start()
    {
        Bounds b = GetBounds(sceneRoot);
        pivot = b.center;
        targetPivot = pivot;

        Vector3 dir = targetCamera.transform.position - pivot;
        distance = dir.magnitude;
        targetDistance = distance;

        Vector3 euler = targetCamera.transform.rotation.eulerAngles;
        yaw = targetYaw = euler.y;
        pitch = targetPitch = NormalizePitch(euler.x);

        initialPivot = pivot;
        initialYaw = yaw;
        initialPitch = pitch;
        initialDistance = distance;
        initialFarClipPlane = targetCamera.farClipPlane;

        currentFocusBounds = b;
        hasCurrentFocusBounds = true;
    }

    // Starts listening for selection-driven focus changes.
    private void OnEnable()
    {
        if (selectionManager != null)
            selectionManager.SelectionChanged += OnSelectionChanged;
    }

    // Stops listening for selection-driven focus changes.
    private void OnDisable()
    {
        if (selectionManager != null)
            selectionManager.SelectionChanged -= OnSelectionChanged;
    }

    // Processes camera input and applies the smoothed pose.
    private void LateUpdate()
    {
        HandleInput();
        ApplyCamera();
    }

    // Handles orbit, pan, zoom, and focus shortcuts.
    private void HandleInput()
    {
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        bool alt = Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);

        if (alt && Input.GetMouseButton(0))
        {
            targetYaw += Input.GetAxis("Mouse X") * orbitSpeed * 10f;
            targetPitch -= Input.GetAxis("Mouse Y") * orbitSpeed * 10f;
            targetPitch = Mathf.Clamp(targetPitch, -85f, 85f);
        }

        if (Input.GetMouseButton(2))
        {
            Vector3 right = targetCamera.transform.right;
            Vector3 up = targetCamera.transform.up;

            float x = -Input.GetAxis("Mouse X") * panSpeed * targetDistance;
            float y = -Input.GetAxis("Mouse Y") * panSpeed * targetDistance;

            targetPivot += right * x + up * y;
        }

        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (Mathf.Abs(scroll) > 0.0001f)
            targetDistance -= scroll * GetScaledValue(zoomSpeed);

        Quaternion targetRotation = Quaternion.Euler(targetPitch, targetYaw, 0f);
        float minAllowedDistance = GetDirectionalMinDistance(targetRotation);
        float maxAllowedDistance = GetMaxAllowedDistance();

        targetDistance = Mathf.Clamp(targetDistance, minAllowedDistance, maxAllowedDistance);

        if (Input.GetKeyDown(KeyCode.F))
            FocusCurrent();
    }

    // Resolves the final camera pose, including collision handling.
    private void ApplyCamera()
    {
        Bounds activeBounds = GetActiveFocusBounds();
        currentFocusBounds = activeBounds;
        hasCurrentFocusBounds = true;

        pivot = Vector3.Lerp(pivot, targetPivot, Time.deltaTime * smooth);
        yaw = Mathf.LerpAngle(yaw, targetYaw, Time.deltaTime * smooth);
        pitch = Mathf.LerpAngle(pitch, targetPitch, Time.deltaTime * smooth);

        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);

        float minAllowedDistance = GetDirectionalMinDistance(rotation);
        float maxAllowedDistance = GetMaxAllowedDistance();
        targetDistance = Mathf.Clamp(targetDistance, minAllowedDistance, maxAllowedDistance);
        distance = Mathf.Lerp(distance, targetDistance, Time.deltaTime * smooth);
        distance = Mathf.Max(distance, minAllowedDistance);

        Vector3 desiredDirection = -(rotation * Vector3.forward);
        Vector3 desiredPosition = pivot + desiredDirection * distance;

        // Защита от других объектов между pivot и камерой
        float collisionCheckStart = Mathf.Min(distance, minAllowedDistance);
        Vector3 collisionOrigin = pivot + desiredDirection * collisionCheckStart;
        float collisionCheckDistance = Mathf.Max(0f, distance - collisionCheckStart);

        if (collisionCheckDistance > 0f && Physics.SphereCast(
                collisionOrigin,
                GetScaledValue(cameraCollisionRadius),
                desiredDirection,
                out RaycastHit hit,
                collisionCheckDistance,
                collisionMask,
                QueryTriggerInteraction.Ignore))
        {
            float blockedDistance = collisionCheckStart + hit.distance - GetScaledValue(collisionPadding);
            blockedDistance = Mathf.Max(minAllowedDistance, blockedDistance);
            distance = blockedDistance;
            desiredPosition = pivot + desiredDirection * blockedDistance;
        }

        float desiredFarClip = Mathf.Max(initialFarClipPlane, maxAllowedDistance + activeBounds.extents.magnitude * 2f);
        targetCamera.farClipPlane = Mathf.Lerp(targetCamera.farClipPlane, desiredFarClip, Time.deltaTime * smooth);

        targetCamera.transform.position = desiredPosition;
        targetCamera.transform.rotation = rotation;
    }

    // Focuses the selected object when auto-focus is enabled.
    private void OnSelectionChanged(TwinObjectView view)
    {
        if (autoFocusSelection && view != null)
            FocusBounds(GetAdjustedSelectionBounds(view));
    }

    // Focuses either the selection or the whole scene.
    public void FocusCurrent()
    {
        if (selectionManager != null && selectionManager.Selected != null)
            FocusBounds(GetAdjustedSelectionBounds(selectionManager.Selected));
        else
            FocusBounds(GetBounds(sceneRoot));
    }

    // Moves the camera target to frame the provided bounds.
    public void FocusBounds(Bounds b)
    {
        currentFocusBounds = b;
        hasCurrentFocusBounds = true;

        targetPivot = b.center;

        float radius = Mathf.Max(0.1f, b.extents.magnitude);
        float fov = targetCamera.fieldOfView * Mathf.Deg2Rad;
        float fitDistance = (radius / Mathf.Tan(fov * 0.5f)) * focusPadding;

        Quaternion targetRotation = Quaternion.Euler(targetPitch, targetYaw, 0f);
        float minAllowedDistance = GetDirectionalMinDistance(targetRotation);
        float maxAllowedDistance = GetMaxAllowedDistance();

        targetDistance = Mathf.Clamp(fitDistance, minAllowedDistance, maxAllowedDistance);
    }
    // Restores the camera to its startup pose.
    public void ResetCamera()
    {
        targetPivot = initialPivot;
        targetYaw = initialYaw;
        targetPitch = initialPitch;

        currentFocusBounds = GetBounds(sceneRoot);
        hasCurrentFocusBounds = true;

        Quaternion targetRotation = Quaternion.Euler(targetPitch, targetYaw, 0f);
        float minAllowedDistance = GetDirectionalMinDistance(targetRotation);
        float maxAllowedDistance = GetMaxAllowedDistance();

        targetDistance = Mathf.Clamp(initialDistance, minAllowedDistance, maxAllowedDistance);
    }
    // Switches to a front-facing preset view.
    public void SetFrontView()
    {
        targetYaw = 180f;
        targetPitch = 0f;
        FocusCurrent();
    }

    // Switches to a top-down preset view.
    public void SetTopView()
    {
        targetYaw = 180f;
        targetPitch = 89f;
        FocusCurrent();
    }

    // Switches to a side preset view.
    public void SetSideView()
    {
        targetYaw = 90f;
        targetPitch = 0f;
        FocusCurrent();
    }

    // Switches to an isometric preset view.
    public void SetIsometricView()
    {
        targetYaw = 135f;
        targetPitch = 30f;
        FocusCurrent();
    }


    // Converts Unity Euler pitch into a signed angle.
    private float NormalizePitch(float x)
    {
        if (x > 180f)
            x -= 360f;
        return x;
    }

    // Builds bounds from renderers or colliders under a transform.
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

        Collider[] colliders = t.GetComponentsInChildren<Collider>(true);
        if (colliders.Length > 0)
        {
            Bounds b = colliders[0].bounds;
            for (int i = 1; i < colliders.Length; i++)
                b.Encapsulate(colliders[i].bounds);
            return b;
        }

        return new Bounds(t.position, Vector3.one);
    }

    // Returns the bounds that should currently drive framing.
    private Bounds GetActiveFocusBounds()
    {
        if (selectionManager != null && selectionManager.Selected != null)
            return GetAdjustedSelectionBounds(selectionManager.Selected);

        if (hasCurrentFocusBounds)
            return currentFocusBounds;

        return GetBounds(sceneRoot);
    }

    // Expands selection bounds to keep small parts easy to frame.
    private Bounds GetAdjustedSelectionBounds(TwinObjectView view)
    {
        Bounds bounds = view.GetWorldBounds();

        float padding = GetScaledValue(focusBoundsPadding);
        if (padding > 0f)
            bounds.Expand(padding * 2f);

        float minimumDiameter = GetScaledValue(minimumFocusRadius) * 2f;
        Vector3 size = bounds.size;
        size.x = Mathf.Max(size.x, minimumDiameter);
        size.y = Mathf.Max(size.y, minimumDiameter);
        size.z = Mathf.Max(size.z, minimumDiameter);
        bounds.size = size;

        return bounds;
    }

    // Computes the nearest safe distance for the current view direction.
    private float GetDirectionalMinDistance(Quaternion rotation)
    {
        Bounds b = GetActiveFocusBounds();

        // Направление от pivot к камере
        Vector3 dirToCamera = -(rotation * Vector3.forward);

        // Нас интересует "половина толщины" bounds вдоль этого направления
        Vector3 absDir = new Vector3(
            Mathf.Abs(dirToCamera.x),
            Mathf.Abs(dirToCamera.y),
            Mathf.Abs(dirToCamera.z)
        );

        float halfDepthAlongView = Vector3.Dot(b.extents, absDir);

        float clipSafePadding =
            targetCamera.nearClipPlane +
            GetScaledValue(selectedBoundsPadding) +
            GetScaledValue(cameraCollisionRadius);

        return Mathf.Max(GetScaledValue(minDistance), halfDepthAlongView + clipSafePadding);
    }

    // Computes a distance cap that still keeps the focused bounds useful.
    private float GetMaxAllowedDistance()
    {
        Bounds b = GetActiveFocusBounds();
        float scaledMaxDistance = GetScaledValue(maxDistance);
        float boundsDrivenMaxDistance = Mathf.Max(GetScaledValue(minDistance), b.extents.magnitude * focusPadding * 4f);
        return Mathf.Max(scaledMaxDistance, boundsDrivenMaxDistance);
    }

    // Scales tuning values by the imported scene scale.
    private float GetScaledValue(float value)
    {
        return value * GetSceneScaleFactor();
    }

    // Derives a simple scale multiplier from the scene root.
    private float GetSceneScaleFactor()
    {
        if (sceneRoot == null)
            return 1f;

        Vector3 scale = sceneRoot.lossyScale;
        float maxAxis = Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));
        return Mathf.Max(1f, maxAxis);
    }
}
