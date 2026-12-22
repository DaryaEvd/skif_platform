using UnityEngine;

/// <summary>
/// Stores descriptive metadata and selection settings for an interactive model part.
/// </summary>
public class PartInfo : MonoBehaviour
{
    [Header("Displayed text")]
    [SerializeField] private string partName = "Unnamed part";
    [TextArea(2, 4)]
    [SerializeField] private string shortDescription = "Short part description.";
    [TextArea(2, 4)]
    [SerializeField] private string roleInPrototype = "Prototype role.";

    [Header("Selection")]
    [SerializeField] private bool addBoxColliderIfMissing = true;
    [SerializeField] private int selectionPriority = 50;

    public string PartName => partName;
    public string ShortDescription => shortDescription;
    public string RoleInPrototype => roleInPrototype;
    public int SelectionPriority => selectionPriority;

    private void Awake()
    {
        EnsureSelectableCollider();
    }

    public void Configure(string newPartName, string newShortDescription, string newRoleInPrototype)
    {
        Configure(newPartName, newShortDescription, newRoleInPrototype, selectionPriority);
    }

    public void Configure(string newPartName, string newShortDescription, string newRoleInPrototype, int newSelectionPriority)
    {
        partName = newPartName;
        shortDescription = newShortDescription;
        roleInPrototype = newRoleInPrototype;
        selectionPriority = newSelectionPriority;
    }

    public void EnsureSelectableCollider()
    {
        if (!addBoxColliderIfMissing || GetComponent<Collider>() != null)
            return;

        Renderer[] renderers = GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
            return;

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);

        BoxCollider box = gameObject.AddComponent<BoxCollider>();
        box.center = transform.InverseTransformPoint(bounds.center);
        Vector3 localSize = transform.InverseTransformVector(bounds.size);
        box.size = new Vector3(Mathf.Abs(localSize.x), Mathf.Abs(localSize.y), Mathf.Abs(localSize.z));
    }
}
