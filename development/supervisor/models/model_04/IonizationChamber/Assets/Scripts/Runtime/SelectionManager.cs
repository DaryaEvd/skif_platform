using System;
using UnityEngine;
using UnityEngine.EventSystems;

public class SelectionManager : MonoBehaviour
{
    public Camera targetCamera;
    public Transform sceneRoot;
    public LayerMask selectionMask = ~0;
    public bool inputEnabled = true;

    public TwinObjectView Selected { get; private set; }

    public event Action<TwinObjectView> SelectionChanged;

    // Handles click selection and Escape-to-clear input.
    private void Update()
    {
        if (!inputEnabled)
            return;

        if (Input.GetMouseButtonDown(0))
            TrySelectUnderCursor();

        if (Input.GetKeyDown(KeyCode.Escape))
            ClearSelection();
    }

    // Raycasts from the cursor and updates the current selection.
    private void TrySelectUnderCursor()
    {
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        Ray ray = targetCamera.ScreenPointToRay(Input.mousePosition);

        if (Physics.Raycast(ray, out RaycastHit hit, GetRaycastDistance(), selectionMask, QueryTriggerInteraction.Ignore))
        {
            TwinObjectView view = hit.collider.GetComponentInParent<TwinObjectView>();
            Select(view);
        }
        else
        {
            ClearSelection();
        }
    }

    // Stores a new selection and notifies listeners.
    public void Select(TwinObjectView view)
    {
        if (Selected == view)
            return;

        Selected = view;
        SelectionChanged?.Invoke(Selected);
    }

    // Clears the active selection and notifies listeners.
    public void ClearSelection()
    {
        if (Selected == null)
            return;

        Selected = null;
        SelectionChanged?.Invoke(null);
    }

    // Extends the ray length so large imported scenes remain selectable.
    private float GetRaycastDistance()
    {
        float cameraDistance = targetCamera != null ? targetCamera.farClipPlane : 5000f;
        return Mathf.Max(5000f, cameraDistance, 5000f * GetSceneScaleFactor());
    }

    // Derives a simple scale multiplier from the scene root transform.
    private float GetSceneScaleFactor()
    {
        if (sceneRoot == null)
            return 1f;

        Vector3 scale = sceneRoot.lossyScale;
        float maxAxis = Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));
        return Mathf.Max(1f, maxAxis);
    }
}
