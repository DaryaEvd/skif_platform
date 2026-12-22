using UnityEditor;
using UnityEngine;

public static class TwinSetupTool
{
    [MenuItem("Tools/Twin/Prepare Selected Root")]
    // Adds twin data, view, and collider components to top-level parts.
    public static void PrepareSelectedRoot()
    {
        if (Selection.activeTransform == null)
        {
            Debug.LogError("Сначала выбери корневой объект установки в Hierarchy.");
            return;
        }

        Transform root = Selection.activeTransform;
        int preparedCount = 0;

        foreach (Transform child in root)
        {
            Renderer[] renderers = child.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
                continue;

            TwinObjectData data = child.GetComponent<TwinObjectData>();
            if (data == null)
                data = Undo.AddComponent<TwinObjectData>(child.gameObject);

            if (string.IsNullOrWhiteSpace(data.objectId))
                data.objectId = child.name;

            if (string.IsNullOrWhiteSpace(data.displayName))
                data.displayName = child.name;

            if (string.IsNullOrWhiteSpace(data.description))
                data.description = "Описание для объекта: " + child.name;

            TwinObjectView view = child.GetComponent<TwinObjectView>();
            if (view == null)
                view = Undo.AddComponent<TwinObjectView>(child.gameObject);

            BoxCollider box = child.GetComponent<BoxCollider>();
            if (box == null)
                box = Undo.AddComponent<BoxCollider>(child.gameObject);

            FitBoxColliderToRenderers(child, box, renderers);
            preparedCount++;
        }

        Debug.Log($"Twin setup complete. Подготовлено объектов: {preparedCount}");
    }

    // Fits a box collider tightly around the renderers under a transform.
    private static void FitBoxColliderToRenderers(Transform target, BoxCollider box, Renderer[] renderers)
    {
        bool initialized = false;
        Vector3 min = Vector3.zero;
        Vector3 max = Vector3.zero;

        foreach (Renderer renderer in renderers)
        {
            Bounds bounds = renderer.bounds;
            Vector3[] corners =
            {
                new Vector3(bounds.min.x, bounds.min.y, bounds.min.z),
                new Vector3(bounds.min.x, bounds.min.y, bounds.max.z),
                new Vector3(bounds.min.x, bounds.max.y, bounds.min.z),
                new Vector3(bounds.min.x, bounds.max.y, bounds.max.z),
                new Vector3(bounds.max.x, bounds.min.y, bounds.min.z),
                new Vector3(bounds.max.x, bounds.min.y, bounds.max.z),
                new Vector3(bounds.max.x, bounds.max.y, bounds.min.z),
                new Vector3(bounds.max.x, bounds.max.y, bounds.max.z),
            };

            foreach (Vector3 worldCorner in corners)
            {
                Vector3 localCorner = target.InverseTransformPoint(worldCorner);

                if (!initialized)
                {
                    min = localCorner;
                    max = localCorner;
                    initialized = true;
                }
                else
                {
                    min = Vector3.Min(min, localCorner);
                    max = Vector3.Max(max, localCorner);
                }
            }
        }

        box.center = (min + max) * 0.5f;
        box.size = max - min;
    }
}
