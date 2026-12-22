using UnityEngine;
using UnityEngine.UI;

public class ApplyLayoutElementToSliders : MonoBehaviour
{
    [Header("Layout Element settings")]
    [SerializeField] private bool ignoreLayout = false;

    [SerializeField] private float preferredWidth = 130f;
    [SerializeField] private float preferredHeight = 15f;
    [SerializeField] private float flexibleWidth = 1f;

    [SerializeField] private int layoutPriority = 1;

    [Header("Optional")]
    [SerializeField] private bool includeInactive = true;
    [SerializeField] private bool runOnlyOnce = true;

    private bool applied;

    // Applies the layout preset automatically on startup.
    private void Start()
    {
        Apply();
    }

    [ContextMenu("Apply Now")]
    // Adds or updates LayoutElement settings on every slider in the scene.
    public void Apply()
    {
        if (runOnlyOnce && applied)
            return;

        Slider[] sliders = includeInactive
            ? FindObjectsByType<Slider>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            : FindObjectsByType<Slider>(FindObjectsSortMode.None);

        foreach (var slider in sliders)
        {
            if (slider == null) continue;

            LayoutElement layout = slider.GetComponent<LayoutElement>();
            if (layout == null)
                layout = slider.gameObject.AddComponent<LayoutElement>();

            layout.ignoreLayout = ignoreLayout;

            // Отключённые поля = -1
            layout.minWidth = -1;
            layout.minHeight = -1;
            layout.flexibleHeight = -1;

            // Включённые поля
            layout.preferredWidth = preferredWidth;
            layout.preferredHeight = preferredHeight;
            layout.flexibleWidth = flexibleWidth;

            layout.layoutPriority = layoutPriority;
        }

        applied = true;
        Debug.Log($"Applied LayoutElement to {sliders.Length} sliders.");
    }
}
