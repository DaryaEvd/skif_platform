using UnityEngine;

/// <summary>
/// Toggles visibility of a target control panel object.
/// </summary>
public class ControlPanelToggle : MonoBehaviour
{
    [SerializeField] private GameObject targetPanel;

    public void SetTarget(GameObject panel)
    {
        targetPanel = panel;
    }

    public void Toggle()
    {
        if (targetPanel == null)
            return;

        targetPanel.SetActive(!targetPanel.activeSelf);
    }
}
