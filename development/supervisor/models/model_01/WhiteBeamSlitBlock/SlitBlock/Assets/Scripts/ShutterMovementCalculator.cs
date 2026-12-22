using UnityEngine;

/// <summary>
/// Calculates shutter position changes and typed runtime state without direct scene dependencies.
/// </summary>
public static class ShutterMovementCalculator
{
    public const float ComparisonEpsilon = 0.000001f;

    public static float ClampAxisValue(float axisValue, float minLimit, float maxLimit)
    {
        float min = Mathf.Min(minLimit, maxLimit);
        float max = Mathf.Max(minLimit, maxLimit);
        return Mathf.Clamp(axisValue, min, max);
    }

    public static ShutterMovementSnapshot CalculateNext(
        float currentAxisValue,
        float delta,
        float minLimit,
        float maxLimit,
        EquipmentOperationalState operationalState)
    {
        float nextAxisValue = ClampAxisValue(currentAxisValue + delta, minLimit, maxLimit);
        return CreateSnapshot(nextAxisValue, minLimit, maxLimit, operationalState);
    }

    public static ShutterMovementSnapshot CreateSnapshot(
        float axisValue,
        float minLimit,
        float maxLimit,
        EquipmentOperationalState operationalState)
    {
        float min = Mathf.Min(minLimit, maxLimit);
        float max = Mathf.Max(minLimit, maxLimit);
        float clampedValue = Mathf.Clamp(axisValue, min, max);
        float range = max - min;
        float normalizedPosition = range <= ComparisonEpsilon
            ? 0f
            : Mathf.InverseLerp(min, max, clampedValue);

        bool isAtMin = Mathf.Abs(clampedValue - min) <= ComparisonEpsilon;
        bool isAtMax = Mathf.Abs(clampedValue - max) <= ComparisonEpsilon;
        bool isWithinLimits = axisValue >= min - ComparisonEpsilon && axisValue <= max + ComparisonEpsilon;
        bool isAtLimit = isAtMin || isAtMax;

        EquipmentDiscreteState discreteState = isAtMin
            ? EquipmentDiscreteState.Retracted
            : isAtMax
                ? EquipmentDiscreteState.Inserted
                : EquipmentDiscreteState.PartiallyOpen;

        return new ShutterMovementSnapshot(
            axisValue,
            min,
            max,
            normalizedPosition,
            isWithinLimits,
            isAtLimit,
            operationalState,
            discreteState);
    }
}
