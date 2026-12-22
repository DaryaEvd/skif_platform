using UnityEngine;

/// <summary>
/// Stores assembled and exploded transforms for a single decomposable model element.
/// </summary>
public class DecompositionPart : MonoBehaviour
{
    [SerializeField] private Vector3 explodedLocalOffset;
    [SerializeField] private Vector3 explodedLocalRotationOffset;

    private Vector3 initialLocalPosition;
    private Quaternion initialLocalRotation;
    private bool hasInitialTransform;

    public Vector3 ExplodedLocalOffset
    {
        get => explodedLocalOffset;
        set => explodedLocalOffset = value;
    }

    public Vector3 ExplodedLocalRotationOffset
    {
        get => explodedLocalRotationOffset;
        set => explodedLocalRotationOffset = value;
    }

    public Vector3 InitialLocalPosition => initialLocalPosition;
    public Quaternion InitialLocalRotation => initialLocalRotation;
    public Vector3 ExplodedLocalPosition => initialLocalPosition + explodedLocalOffset;
    public Quaternion ExplodedLocalRotation => initialLocalRotation * Quaternion.Euler(explodedLocalRotationOffset);

    private void Awake()
    {
        CaptureInitialTransform();
    }

    public void CaptureInitialTransform()
    {
        initialLocalPosition = transform.localPosition;
        initialLocalRotation = transform.localRotation;
        hasInitialTransform = true;
    }

    public void EnsureInitialTransform()
    {
        if (!hasInitialTransform)
            CaptureInitialTransform();
    }

    public void CaptureCurrentAsAssembledTransform()
    {
        CaptureInitialTransform();
    }
}
