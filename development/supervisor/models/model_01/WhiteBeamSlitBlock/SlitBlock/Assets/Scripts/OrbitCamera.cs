using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Provides orbit, pan, and zoom camera controls around a scene target.
/// </summary>
public class OrbitCamera : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Transform target;
    [SerializeField] private string fallbackTargetName = "CameraTarget";
    [SerializeField] private string modelRootName = "IB-C80-HV Slit (1)";

    [Header("Orbit")]
    [SerializeField] private float distance = 55f;
    [SerializeField] private float xSpeed = 180f;
    [SerializeField] private float ySpeed = 120f;

    [Header("Limits")]
    [SerializeField] private float yMinLimit = -75f;
    [SerializeField] private float yMaxLimit = 85f;

    [Header("Zoom")]
    [SerializeField] private float zoomSpeed = 120f;
    [SerializeField] private float minDistance = 8f;
    [SerializeField] private float maxDistance = 150f;

    [Header("Pan")]
    [SerializeField] private float panSpeed = 0.08f;
    [SerializeField] private bool ignoreCameraInputOverButtons = true;

    private float x;
    private float y;
    private Vector3 targetPosition;

    private void Start()
    {
        EnsureTarget();

        Vector3 angles = transform.eulerAngles;
        x = angles.y;
        y = angles.x;

        if (target != null)
            targetPosition = target.position;

        distance = Mathf.Clamp(distance, minDistance, maxDistance);
    }

    private void LateUpdate()
    {
        EnsureTarget();
        if (target == null)
            return;

        bool pointerOverButton = ignoreCameraInputOverButtons && IsPointerOverButton();
        bool panInput = Input.GetMouseButton(2) || (Input.GetMouseButton(1) && Input.GetKey(KeyCode.LeftShift));

        if (!pointerOverButton && Input.GetMouseButton(1) && !panInput)
        {
            x += Input.GetAxis("Mouse X") * xSpeed * 0.02f;
            y -= Input.GetAxis("Mouse Y") * ySpeed * 0.02f;
            y = ClampAngle(y, yMinLimit, yMaxLimit);
        }

        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (!pointerOverButton && Mathf.Abs(scroll) > 0.0001f)
        {
            distance -= scroll * zoomSpeed;
            distance = Mathf.Clamp(distance, minDistance, maxDistance);
        }

        Quaternion rotation = Quaternion.Euler(y, x, 0f);
        if (!pointerOverButton && panInput)
        {
            Vector3 right = rotation * Vector3.right;
            Vector3 up = rotation * Vector3.up;
            float scaledPanSpeed = panSpeed * Mathf.Max(distance, 1f);
            targetPosition -= right * (Input.GetAxis("Mouse X") * scaledPanSpeed);
            targetPosition -= up * (Input.GetAxis("Mouse Y") * scaledPanSpeed);
            target.position = targetPosition;
        }
        else
        {
            targetPosition = target.position;
        }

        Vector3 offset = rotation * new Vector3(0f, 0f, -distance);
        transform.position = targetPosition + offset;
        transform.rotation = rotation;
    }

    private void EnsureTarget()
    {
        if (target != null)
            return;

        GameObject targetObject = GameObject.Find(fallbackTargetName);
        if (targetObject == null)
        {
            targetObject = new GameObject(fallbackTargetName);
            targetObject.transform.position = GetModelCenter();
        }

        target = targetObject.transform;
        targetPosition = target.position;
    }

    private Vector3 GetModelCenter()
    {
        GameObject modelRoot = GameObject.Find(modelRootName);
        if (modelRoot == null)
            return transform.position + transform.forward * Mathf.Clamp(distance, minDistance, maxDistance);

        Renderer[] renderers = modelRoot.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
            return modelRoot.transform.position;

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);

        return bounds.center;
    }

    private static bool IsPointerOverButton()
    {
        if (EventSystem.current == null)
            return false;

        PointerEventData pointerData = new PointerEventData(EventSystem.current)
        {
            position = Input.mousePosition
        };

        var results = new System.Collections.Generic.List<RaycastResult>();
        EventSystem.current.RaycastAll(pointerData, results);

        for (int i = 0; i < results.Count; i++)
        {
            if (results[i].gameObject.GetComponentInParent<Button>() != null)
                return true;
        }

        return false;
    }

    private static float ClampAngle(float angle, float min, float max)
    {
        if (angle < -360f) angle += 360f;
        if (angle > 360f) angle -= 360f;
        return Mathf.Clamp(angle, min, max);
    }
}
