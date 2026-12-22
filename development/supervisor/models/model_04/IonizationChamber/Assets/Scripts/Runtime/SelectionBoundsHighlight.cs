using UnityEngine;

[RequireComponent(typeof(SelectionManager))]
public class SelectionBoundsHighlight : MonoBehaviour
{
    public Color color = Color.cyan;
    public float width = 0.01f;
    public float padding = 0.01f;

    private SelectionManager selectionManager;
    private LineRenderer line;
    private TwinObjectView current;

    // Creates the line renderer used for the selection outline.
    private void Awake()
    {
        selectionManager = GetComponent<SelectionManager>();

        GameObject lineObject = new GameObject("SelectionBounds");
        lineObject.transform.SetParent(transform, false);

        line = lineObject.AddComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.loop = false;
        line.positionCount = 16;
        line.startWidth = width;
        line.endWidth = width;
        line.material = new Material(Shader.Find("Sprites/Default"));
        line.startColor = color;
        line.endColor = color;
        line.enabled = false;
    }

    // Starts tracking selection changes.
    private void OnEnable()
    {
        selectionManager.SelectionChanged += OnSelectionChanged;
    }

    // Stops tracking selection changes.
    private void OnDisable()
    {
        selectionManager.SelectionChanged -= OnSelectionChanged;
    }

    // Redraws the outline while an object stays selected.
    private void LateUpdate()
    {
        if (current != null)
            DrawBounds(current.GetWorldBounds());
    }

    // Shows or hides the outline for the current selection.
    private void OnSelectionChanged(TwinObjectView view)
    {
        current = view;
        line.enabled = current != null;
    }

    // Draws a padded wireframe box around the provided bounds.
    private void DrawBounds(Bounds b)
    {
        float scaleFactor = GetScaleFactor();
        b.Expand(padding * scaleFactor);
        line.startWidth = width * scaleFactor;
        line.endWidth = width * scaleFactor;

        Vector3 c000 = new Vector3(b.min.x, b.min.y, b.min.z);
        Vector3 c001 = new Vector3(b.min.x, b.min.y, b.max.z);
        Vector3 c010 = new Vector3(b.min.x, b.max.y, b.min.z);
        Vector3 c011 = new Vector3(b.min.x, b.max.y, b.max.z);
        Vector3 c100 = new Vector3(b.max.x, b.min.y, b.min.z);
        Vector3 c101 = new Vector3(b.max.x, b.min.y, b.max.z);
        Vector3 c110 = new Vector3(b.max.x, b.max.y, b.min.z);
        Vector3 c111 = new Vector3(b.max.x, b.max.y, b.max.z);

        Vector3[] points =
        {
            c000, c001, c011, c010, c000,
            c100, c101, c001, c101, c111,
            c011, c111, c110, c010, c110, c100
        };

        line.positionCount = points.Length;
        line.SetPositions(points);
    }

    // Scales the outline width and padding with the selected object size.
    private float GetScaleFactor()
    {
        if (current == null)
            return 1f;

        Vector3 scale = current.transform.lossyScale;
        float maxAxis = Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));
        return Mathf.Max(1f, maxAxis);
    }
}
