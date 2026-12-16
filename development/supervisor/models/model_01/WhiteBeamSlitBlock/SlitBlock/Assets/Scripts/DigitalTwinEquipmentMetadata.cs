using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Stores machine-readable equipment metadata required to integrate a Unity model into the SKIF digital twin.
/// </summary>
[CreateAssetMenu(fileName = "DigitalTwinEquipmentMetadata", menuName = "Digital Twin/Equipment Metadata")]
public class DigitalTwinEquipmentMetadata : ScriptableObject
{
    /// <summary>
    /// Describes a functional component of the equipment model and its engineering properties.
    /// </summary>
    [Serializable]
    public class ComponentMetadata
    {
        [SerializeField] private string componentName = string.Empty;
        [SerializeField] private string uniqueId = string.Empty;
        [SerializeField] private string material = string.Empty;
        [SerializeField] private Vector3 dimensions = Vector3.zero;
        [SerializeField] private float massKg;
        [SerializeField] private Vector2 workingRange = Vector2.zero;
        [SerializeField] private bool hasSensor;
        [SerializeField] private bool hasActuator;

        public string ComponentName => componentName;
        public string UniqueId => uniqueId;
        public string Material => material;
        public Vector3 Dimensions => dimensions;
        public float MassKg => massKg;
        public Vector2 WorkingRange => workingRange;
        public bool HasSensor => hasSensor;
        public bool HasActuator => hasActuator;
    }

    /// <summary>
    /// Describes a monitored runtime parameter that can be exposed to telemetry or UI layers.
    /// </summary>
    [Serializable]
    public class ParameterMetadata
    {
        [SerializeField] private string name = string.Empty;
        [SerializeField] private string unit = string.Empty;
        [SerializeField] private string description = string.Empty;
        [SerializeField] private Vector2 validRange = Vector2.zero;

        public string Name => name;
        public string Unit => unit;
        public string Description => description;
        public Vector2 ValidRange => validRange;
    }

    /// <summary>
    /// Describes a supported control command for the equipment model.
    /// </summary>
    [Serializable]
    public class ControlActionMetadata
    {
        [SerializeField] private string commandName = string.Empty;
        [SerializeField] private string description = string.Empty;
        [SerializeField] private string expectedResult = string.Empty;

        public string CommandName => commandName;
        public string Description => description;
        public string ExpectedResult => expectedResult;
    }

    /// <summary>
    /// Stores a reference to external documentation associated with the equipment model.
    /// </summary>
    [Serializable]
    public class DocumentationReference
    {
        [SerializeField] private string title = string.Empty;
        [SerializeField] private string link = string.Empty;

        public string Title => title;
        public string Link => link;
    }

    [Header("Identity")]
    [SerializeField] private string equipmentName = string.Empty;
    [SerializeField] private string equipmentType = string.Empty;
    [SerializeField] private string uniqueId = string.Empty;
    [SerializeField] private string stationOrSubsystem = string.Empty;

    [Header("Description")]
    [SerializeField] [TextArea] private string functionalPurpose = string.Empty;
    [SerializeField] private string modelSource = string.Empty;
    [SerializeField] private string modelVersion = "1.0.0";
    [SerializeField] private string lastUpdated = string.Empty;
    [SerializeField] private string author = string.Empty;

    [Header("Structure")]
    [SerializeField] private List<ComponentMetadata> components = new List<ComponentMetadata>();

    [Header("Runtime Contract")]
    [SerializeField] private List<ParameterMetadata> monitoredParameters = new List<ParameterMetadata>();
    [SerializeField] private List<ControlActionMetadata> controlActions = new List<ControlActionMetadata>();
    [SerializeField] private List<string> possibleStates = new List<string>();

    [Header("References")]
    [SerializeField] private List<DocumentationReference> documentationReferences = new List<DocumentationReference>();

    public string EquipmentName => equipmentName;
    public string EquipmentType => equipmentType;
    public string UniqueId => uniqueId;
    public string StationOrSubsystem => stationOrSubsystem;
    public string FunctionalPurpose => functionalPurpose;
    public string ModelSource => modelSource;
    public string ModelVersion => modelVersion;
    public string LastUpdated => lastUpdated;
    public string Author => author;
    public IReadOnlyList<ComponentMetadata> Components => components;
    public IReadOnlyList<ParameterMetadata> MonitoredParameters => monitoredParameters;
    public IReadOnlyList<ControlActionMetadata> ControlActions => controlActions;
    public IReadOnlyList<string> PossibleStates => possibleStates;
    public IReadOnlyList<DocumentationReference> DocumentationReferences => documentationReferences;
}
