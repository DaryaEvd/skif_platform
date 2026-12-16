using UnityEngine;
using UnityEngine.EventSystems;

public class ObjectManipulator : MonoBehaviour
{
    public SelectionManager selectionManager;
    public DecompositionManager decompositionManager;
    public bool inputEnabled = true;
    public float rotateSensitivity = 4f;

    private TwinObjectView selected;
    private Vector3 pivotWorld;

    // Starts listening for selection changes.
    private void OnEnable()
    {
        if (selectionManager != null)
            selectionManager.SelectionChanged += OnSelectionChanged;
    }

    // Stops listening for selection changes.
    private void OnDisable()
    {
        if (selectionManager != null)
            selectionManager.SelectionChanged -= OnSelectionChanged;
    }

    // Rotates the selected object around its cached bounds center.
    private void Update()
    {
        if (!inputEnabled || selected == null)
            return;

        if (!Input.GetMouseButton(1))
            return;

        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        float mouseX = Input.GetAxis("Mouse X");
        float mouseY = Input.GetAxis("Mouse Y");

        if (Mathf.Abs(mouseX) < 0.0001f && Mathf.Abs(mouseY) < 0.0001f)
            return;

        Vector3 objectUp = selected.transform.up;
        Vector3 objectRight = selected.transform.right;

        selected.transform.RotateAround(pivotWorld, objectUp, -mouseX * rotateSensitivity);
        selected.transform.RotateAround(pivotWorld, objectRight, mouseY * rotateSensitivity);
    }

    // Snaps the old selection back and caches the new rotation pivot.
    private void OnSelectionChanged(TwinObjectView view)
    {
        if (selected != null && decompositionManager != null)
            decompositionManager.SnapToStablePose(selected);

        selected = view;

        if (selected != null)
            pivotWorld = selected.GetWorldBounds().center;
    }
}
