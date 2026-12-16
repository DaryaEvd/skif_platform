using NUnit.Framework;
using UnityEngine;

public class VisibilityManagerTests
{
    [Test]
    // Verifies hiding the selection also clears it.
    public void HideSelected_DisablesComponentsAndClearsSelection()
    {
        GameObject root = new GameObject("Test_VisibilityManager");

        try
        {
            SelectionManager selectionManager = root.AddComponent<SelectionManager>();
            VisibilityManager visibilityManager = root.AddComponent<VisibilityManager>();
            visibilityManager.root = root.transform;
            visibilityManager.selectionManager = selectionManager;

            TwinObjectView selectedView = CreateView(root.transform, "Selected");
            selectionManager.Select(selectedView);

            visibilityManager.HideSelected();

            Assert.That(selectionManager.Selected, Is.Null);
            Assert.That(selectedView.GetComponent<Renderer>().enabled, Is.False);
            Assert.That(selectedView.GetComponent<Collider>().enabled, Is.False);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    [Test]
    // Verifies isolation hides other views and can be undone.
    public void IsolateSelected_HidesOtherViews_AndExitIsolationRestoresThem()
    {
        GameObject root = new GameObject("Test_VisibilityManager");

        try
        {
            SelectionManager selectionManager = root.AddComponent<SelectionManager>();
            VisibilityManager visibilityManager = root.AddComponent<VisibilityManager>();
            visibilityManager.root = root.transform;
            visibilityManager.selectionManager = selectionManager;

            TwinObjectView selectedView = CreateView(root.transform, "Selected");
            TwinObjectView otherView = CreateView(root.transform, "Other");

            selectionManager.Select(selectedView);
            visibilityManager.IsolateSelected();

            Assert.That(selectedView.GetComponent<Renderer>().enabled, Is.True);
            Assert.That(selectedView.GetComponent<Collider>().enabled, Is.True);
            Assert.That(otherView.GetComponent<Renderer>().enabled, Is.False);
            Assert.That(otherView.GetComponent<Collider>().enabled, Is.False);

            visibilityManager.ExitIsolation();

            Assert.That(selectedView.GetComponent<Renderer>().enabled, Is.True);
            Assert.That(selectedView.GetComponent<Collider>().enabled, Is.True);
            Assert.That(otherView.GetComponent<Renderer>().enabled, Is.True);
            Assert.That(otherView.GetComponent<Collider>().enabled, Is.True);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // Creates a minimal selectable view for visibility tests.
    private static TwinObjectView CreateView(Transform parent, string name)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshRenderer>();
        go.AddComponent<BoxCollider>();
        go.AddComponent<TwinObjectData>();
        return go.AddComponent<TwinObjectView>();
    }
}
