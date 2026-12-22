using System;
using UnityEngine;

public enum EquipmentOperationalState
{
    Unknown,
    Ready,
    Moving,
    Active,
    Inactive,
    Blocked,
    Fault,
    Maintenance
}

public enum EquipmentDiscreteState
{
    Unknown,
    Open,
    Closed,
    PartiallyOpen,
    Inserted,
    Retracted
}

public enum EquipmentEventType
{
    ModelStarted,
    CommandReceived,
    CommandCompleted,
    CommandRejected,
    StateChanged,
    PositionChanged,
    LimitReached,
    BeamUpdated,
    Warning
}

public readonly struct EquipmentEventRecord
{
    public EquipmentEventRecord(
        string equipmentId,
        EquipmentEventType eventType,
        string oldValue,
        string newValue,
        string description,
        string source)
    {
        EquipmentId = equipmentId ?? string.Empty;
        EventType = eventType;
        OldValue = oldValue ?? string.Empty;
        NewValue = newValue ?? string.Empty;
        Description = description ?? string.Empty;
        Source = source ?? string.Empty;
        TimestampUtc = DateTime.UtcNow;
    }

    public string EquipmentId { get; }
    public EquipmentEventType EventType { get; }
    public string OldValue { get; }
    public string NewValue { get; }
    public string Description { get; }
    public string Source { get; }
    public DateTime TimestampUtc { get; }

    public override string ToString()
    {
        return
            $"[{TimestampUtc:O}] {EquipmentId} {EventType} ({Source}): {OldValue} -> {NewValue}. {Description}";
    }
}

public readonly struct ShutterMovementSnapshot
{
    public ShutterMovementSnapshot(
        float currentAxisValue,
        float minLimit,
        float maxLimit,
        float normalizedPosition,
        bool isWithinLimits,
        bool isAtLimit,
        EquipmentOperationalState operationalState,
        EquipmentDiscreteState discreteState)
    {
        CurrentAxisValue = currentAxisValue;
        MinLimit = minLimit;
        MaxLimit = maxLimit;
        NormalizedPosition = normalizedPosition;
        IsWithinLimits = isWithinLimits;
        IsAtLimit = isAtLimit;
        OperationalState = operationalState;
        DiscreteState = discreteState;
    }

    public float CurrentAxisValue { get; }
    public float MinLimit { get; }
    public float MaxLimit { get; }
    public float NormalizedPosition { get; }
    public bool IsWithinLimits { get; }
    public bool IsAtLimit { get; }
    public EquipmentOperationalState OperationalState { get; }
    public EquipmentDiscreteState DiscreteState { get; }

    public string ToCompactString()
    {
        return
            $"Axis={CurrentAxisValue:F6}; State={OperationalState}; Position={DiscreteState}; Normalized={NormalizedPosition:F3}";
    }
}

public readonly struct BeamApertureSnapshot
{
    public BeamApertureSnapshot(
        bool isVisible,
        float width,
        float height,
        float beamLength,
        Vector3 localPosition,
        Vector3 localScale,
        float leftBlock,
        float rightBlock,
        float topBlock,
        float bottomBlock,
        EquipmentOperationalState operationalState,
        EquipmentDiscreteState discreteState)
    {
        IsVisible = isVisible;
        Width = width;
        Height = height;
        BeamLength = beamLength;
        LocalPosition = localPosition;
        LocalScale = localScale;
        LeftBlock = leftBlock;
        RightBlock = rightBlock;
        TopBlock = topBlock;
        BottomBlock = bottomBlock;
        OperationalState = operationalState;
        DiscreteState = discreteState;
    }

    public bool IsVisible { get; }
    public float Width { get; }
    public float Height { get; }
    public float BeamLength { get; }
    public Vector3 LocalPosition { get; }
    public Vector3 LocalScale { get; }
    public float LeftBlock { get; }
    public float RightBlock { get; }
    public float TopBlock { get; }
    public float BottomBlock { get; }
    public EquipmentOperationalState OperationalState { get; }
    public EquipmentDiscreteState DiscreteState { get; }

    public string ToCompactString()
    {
        return
            $"Visible={IsVisible}; State={OperationalState}; Position={DiscreteState}; Width={Width:F6}; Height={Height:F6}";
    }
}
