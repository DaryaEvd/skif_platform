using UnityEngine;

public class VisibilityManager : MonoBehaviour
{
    public Transform root;
    public SelectionManager selectionManager;

    // Hides the selected object and clears the selection.
    public void HideSelected()
    {
        if (selectionManager.Selected == null)
            return;

        selectionManager.Selected.SetVisible(false);
        selectionManager.ClearSelection();
    }

    // Restores visibility for every tracked object.
    public void ShowAll()
    {
        TwinObjectView[] views = root.GetComponentsInChildren<TwinObjectView>(true);
        foreach (var view in views)
            view.SetVisible(true);
    }

    // Leaves only the selected object visible.
    public void IsolateSelected()
    {
        if (selectionManager.Selected == null)
            return;

        TwinObjectView[] views = root.GetComponentsInChildren<TwinObjectView>(true);
        foreach (var view in views)
            view.SetVisible(view == selectionManager.Selected);
    }

    // Ends isolation by showing all objects again.
    public void ExitIsolation()
    {
        ShowAll();
    }
}
