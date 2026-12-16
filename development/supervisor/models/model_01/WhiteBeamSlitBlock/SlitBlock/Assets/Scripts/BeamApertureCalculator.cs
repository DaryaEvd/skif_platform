using UnityEngine;

/// <summary>
/// Calculates beam aperture geometry independently from MonoBehaviour scene components.
/// </summary>
public static class BeamApertureCalculator
{
    public static float NormalizeBlock(
        float axisValue,
        BeamController.CloseDirection closeDirection,
        float contactPoint,
        float fullBlockPoint)
    {
        float delta = closeDirection == BeamController.CloseDirection.TowardPos
            ? axisValue
            : -axisValue;

        float start = Mathf.Min(contactPoint, fullBlockPoint);
        float end = Mathf.Max(contactPoint, fullBlockPoint);

        if (delta <= start)
        {
            return 0f;
        }

        if (delta >= end)
        {
            return 1f;
        }

        float range = end - start;
        if (range <= Mathf.Epsilon)
        {
            return delta > start ? 1f : 0f;
        }

        return Mathf.Clamp01((delta - start) / range);
    }

    public static BeamApertureSnapshot Calculate(
        float openWidth,
        float openHeight,
        float beamLength,
        Vector3 openLocalPosition,
        float epsilon,
        float left01,
        float right01,
        float top01,
        float bottom01)
    {
        float leftCut = openWidth * Mathf.Clamp01(left01);
        float rightCut = openWidth * Mathf.Clamp01(right01);
        float topCut = openHeight * Mathf.Clamp01(top01);
        float bottomCut = openHeight * Mathf.Clamp01(bottom01);

        float width = Mathf.Max(0f, openWidth - leftCut - rightCut);
        float height = Mathf.Max(0f, openHeight - topCut - bottomCut);
        bool isVisible = width > epsilon && height > epsilon;

        float shiftX = (leftCut - rightCut) * 0.5f;
        float shiftY = (bottomCut - topCut) * 0.5f;

        Vector3 position = openLocalPosition;
        position.x += shiftX;
        position.y += shiftY;

        Vector3 scale = new Vector3(width, height, beamLength);
        EquipmentDiscreteState discreteState = ResolveDiscreteState(openWidth, openHeight, width, height, epsilon);
        EquipmentOperationalState operationalState = isVisible
            ? EquipmentOperationalState.Active
            : EquipmentOperationalState.Inactive;

        return new BeamApertureSnapshot(
            isVisible,
            width,
            height,
            beamLength,
            position,
            scale,
            left01,
            right01,
            top01,
            bottom01,
            operationalState,
            discreteState);
    }

    private static EquipmentDiscreteState ResolveDiscreteState(
        float openWidth,
        float openHeight,
        float width,
        float height,
        float epsilon)
    {
        if (width <= epsilon || height <= epsilon)
        {
            return EquipmentDiscreteState.Closed;
        }

        bool isFullyOpen =
            Mathf.Abs(width - openWidth) <= epsilon &&
            Mathf.Abs(height - openHeight) <= epsilon;

        return isFullyOpen
            ? EquipmentDiscreteState.Open
            : EquipmentDiscreteState.PartiallyOpen;
    }
}
