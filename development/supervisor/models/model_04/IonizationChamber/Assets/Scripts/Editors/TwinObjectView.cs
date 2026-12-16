using UnityEngine;

public class TwinObjectView : MonoBehaviour
{
    [SerializeField] private TwinObjectData data;

    private Renderer[] cachedRenderers;
    private Collider[] cachedColliders;

    public TwinObjectData Data
    {
        get
        {
            if (data == null)
                data = GetComponent<TwinObjectData>();
            return data;
        }
    }

    public Renderer[] Renderers
    {
        get
        {
            if (cachedRenderers == null || cachedRenderers.Length == 0)
                cachedRenderers = GetComponentsInChildren<Renderer>(true);
            return cachedRenderers;
        }
    }

    public Collider[] Colliders
    {
        get
        {
            if (cachedColliders == null || cachedColliders.Length == 0)
                cachedColliders = GetComponentsInChildren<Collider>(true);
            return cachedColliders;
        }
    }

    // Restores the data reference when the component changes in the editor.
    private void OnValidate()
    {
        if (data == null)
            data = GetComponent<TwinObjectData>();
    }

    // Builds a world-space bounds from renderers or colliders.
    public Bounds GetWorldBounds()
    {
        if (Renderers.Length > 0)
        {
            Bounds b = Renderers[0].bounds;
            for (int i = 1; i < Renderers.Length; i++)
                b.Encapsulate(Renderers[i].bounds);
            return b;
        }

        if (Colliders.Length > 0)
        {
            Bounds b = Colliders[0].bounds;
            for (int i = 1; i < Colliders.Length; i++)
                b.Encapsulate(Colliders[i].bounds);
            return b;
        }

        return new Bounds(transform.position, Vector3.one * 0.1f);
    }

    // Toggles rendering and picking for the whole view subtree.
    public void SetVisible(bool visible)
    {
        foreach (var r in Renderers)
            r.enabled = visible;

        foreach (var c in Colliders)
            c.enabled = visible;
    }
}
