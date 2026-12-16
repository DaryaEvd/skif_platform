using UnityEngine;

/// <summary>
/// Controls step-based local movement of one shutter drive along a configured axis.
/// </summary>
public class ShutterMoverController : MonoBehaviour
{
    public enum Axis
    {
        X,
        Y,
        Z
    }

    [Header("Movement")]
    [SerializeField] private Axis moveAxis = Axis.X;
    [SerializeField] private float step = 0.0005f;

    [Header("Local limits")]
    [SerializeField] private float minLimit = 0f;
    [SerializeField] private float maxLimit = 1f;

    public void StepPos()
    {
        Move(step);
    }

    public void StepNeg()
    {
        Move(-step);
    }

    private void Move(float delta)
    {
        Vector3 p = transform.localPosition;

        switch (moveAxis)
        {
            case Axis.X:
                p.x = Mathf.Clamp(p.x + delta, minLimit, maxLimit);
                break;
            case Axis.Y:
                p.y = Mathf.Clamp(p.y + delta, minLimit, maxLimit);
                break;
            case Axis.Z:
                p.z = Mathf.Clamp(p.z + delta, minLimit, maxLimit);
                break;
        }

        transform.localPosition = p;
    }

    public float GetAxisValue()
    {
        Vector3 p = transform.localPosition;

        return moveAxis switch
        {
            Axis.X => p.x,
            Axis.Y => p.y,
            Axis.Z => p.z,
            _ => p.x
        };
    }

    public Axis GetMoveAxis() => moveAxis;
    public float GetMinLimit() => minLimit;
    public float GetMaxLimit() => maxLimit;
}
