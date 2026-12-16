using UnityEngine;
using UnityEngine.UI;

public class AttributePanelController : MonoBehaviour
{
    public SelectionManager selectionManager;

    public Text titleText;
    public Text descriptionText;

    // Legacy fields remain only to hide old UI blocks from existing prefabs/scenes.
    [HideInInspector]
    public Text categoryText;
    [HideInInspector]
    public Text stateText;
    [HideInInspector]
    public Text parametersText;
    [HideInInspector]
    public Text relationsText;

    // Hides unused legacy fields on startup.
    private void Awake()
    {
        HideLegacyText(parametersText);
        HideLegacyText(relationsText);
        HideLegacyText(descriptionText);
    }

    // Subscribes to selection updates while the panel is active.
    private void OnEnable()
    {
        if (selectionManager != null)
            selectionManager.SelectionChanged += Refresh;
    }

    // Removes the selection callback when the panel is disabled.
    private void OnDisable()
    {
        if (selectionManager != null)
            selectionManager.SelectionChanged -= Refresh;
    }

    // Draws the empty state before anything is selected.
    private void Start()
    {
        Refresh(null);
    }

    // Updates the panel with the current object's name, id, and description.
    private void Refresh(TwinObjectView view)
    {
        if (view == null || view.Data == null)
        {
            SetText(titleText, "No selection");
            SetText(categoryText, "ID: -");
            SetText(stateText, "-");
            return;
        }

        TwinObjectData data = view.Data;
        SetText(titleText, string.IsNullOrWhiteSpace(data.displayName) ? view.gameObject.name : data.displayName);
        SetText(categoryText, $"ID: {data.ObjectId}");
        SetText(stateText, GetDescriptionText(data));
    }

    // Converts an empty description into a simple placeholder.
    private static string GetDescriptionText(TwinObjectData data)
    {
        return string.IsNullOrWhiteSpace(data.description) ? "-" : data.description;
    }

    // Writes text only when the target UI element exists.
    private static void SetText(Text text, string value)
    {
        if (text != null)
            text.text = value;
    }

    // Disables legacy UI blocks that are kept only for compatibility.
    private static void HideLegacyText(Text text)
    {
        if (text != null)
            text.gameObject.SetActive(false);
    }
}
