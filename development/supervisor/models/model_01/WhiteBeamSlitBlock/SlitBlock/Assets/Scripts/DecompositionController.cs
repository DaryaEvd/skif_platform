using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Manages assembly and decomposition animation states for the slit model and related scene controls.
/// </summary>
public class DecompositionController : MonoBehaviour
{
    [SerializeField] private List<DecompositionPart> parts = new List<DecompositionPart>();
    [SerializeField] private float transitionDuration = 0.9f;
    [SerializeField] private bool autoCollectMeshParts = true;
    [SerializeField] private float explosionDistance = 45f;
    [SerializeField] private float shutterExplosionDistance = 32f;
    [SerializeField] private bool useCameraBalancedLayout = true;
    [SerializeField] private float sideLayoutDistance = 28f;
    [SerializeField] private float depthLayoutDistance = 10f;
    [SerializeField] private float verticalLayoutStep = 3f;
    [SerializeField] private float spontaneousSideJitter = 8f;
    [SerializeField] private float spontaneousDepthJitter = 9f;
    [SerializeField] private float spontaneousVerticalJitter = 4f;
    [SerializeField, Range(0f, 1f)] private float spontaneousRadialBlend = 0.7f;
    [SerializeField] private float bodySeparationDistance = 42f;
    [SerializeField] private float motorSideSeparationDistance = 34f;
    [SerializeField] private float motorUpwardBoost = 9f;
    [SerializeField] private float connectorSideSeparationDistance = 30f;
    [SerializeField] private float connectorDepthSeparationDistance = 14f;
    [SerializeField] private float connectorVerticalSpacing = 5f;
    [SerializeField] private float smallPartMultiplier = 0.225f;
    [SerializeField] private float largePartMultiplier = 0.525f;
    [SerializeField] private float centerFallbackRadius = 6f;
    [SerializeField] private bool liftBeforeExplode = true;
    [SerializeField] private float liftHeight = 16f;
    [SerializeField] private float minExplodedY = 0f;
    [SerializeField] private float maxUpwardExplodeOffset = 18f;
    [SerializeField] private bool ignoreSmallParts = true;
    [SerializeField] private float minAutoPartSize = 4f;
    [SerializeField] private float minAutoGroupSize = 6f;
    [SerializeField] private float motorAssemblyMultiplier = 1.35f;
    [SerializeField] private bool groupSmallChildrenWithParent = true;
    [SerializeField] private bool excludeBeamObjects = true;
    [SerializeField] private float directionEpsilon = 0.01f;
    [SerializeField] private bool buildMotorDecompositionGroups = true;
    [SerializeField] private string motorPartNamePrefix = "Nema 17 motor";
    [SerializeField] private string motorBracketNamePrefix = "skalaknap";
    [SerializeField] private bool buildConnectorDecompositionGroups = true;
    [SerializeField] private string connectorPartNamePrefix = "Dsub 25 Pin, 2 Row, Male";
    [SerializeField] private string secondaryConnectorPartNamePrefix = "Dsub 15 Pin, 2 Row, Male";
    [SerializeField] private string connectorMountNamePrefix = "09070011a4";
    [SerializeField] private GameObject beamIn;
    [SerializeField] private GameObject beamOut;
    [SerializeField] private Button[] controlsToBlock;
    [SerializeField] private bool autoIncludeLargeModelGroups = true;
    [SerializeField] private string modelRootName = "IB-C80-HV Slit (1)";
    [SerializeField] private RuntimeDecompositionPart[] runtimeLargeGroups =
    {
        new RuntimeDecompositionPart("0907000c0 for step:1", new Vector3(0f, 0f, 7f)),
        new RuntimeDecompositionPart("0907000d0 for step:1", new Vector3(0f, 0f, -7f)),
        new RuntimeDecompositionPart("KF Claw grip PF 104000-T:12", new Vector3(1f, 0f, 1f), true, 4),
        new RuntimeDecompositionPart("\u0414\u0435\u0442\u0430\u043B\u044C", new Vector3(0f, 0f, 1f), true, 1)
    };

    private TMP_Text toggleButtonText;
    private bool isDecomposed;
    private Coroutine transitionRoutine;
    private readonly Dictionary<Button, bool> previousButtonStates = new Dictionary<Button, bool>();
    private readonly List<AutoCollectedPart> autoCollectedParts = new List<AutoCollectedPart>();

    [System.Serializable]
    private class RuntimeDecompositionPart
    {
        public string objectName;
        public Vector3 explodedLocalOffset;
        public Vector3 explodedLocalRotationOffset;
        public bool searchChildrenRecursively;
        public int maxMatches = 1;

        public RuntimeDecompositionPart(string objectName, Vector3 explodedLocalOffset)
            : this(objectName, explodedLocalOffset, false, 1)
        {
        }

        public RuntimeDecompositionPart(string objectName, Vector3 explodedLocalOffset, bool searchChildrenRecursively, int maxMatches)
        {
            this.objectName = objectName;
            this.explodedLocalOffset = explodedLocalOffset;
            this.searchChildrenRecursively = searchChildrenRecursively;
            this.maxMatches = maxMatches;
            explodedLocalRotationOffset = Vector3.zero;
        }
    }

    private class AutoCollectedPart
    {
        public Transform Transform;
        public Bounds Bounds;
        public Vector3 InitialLocalPosition;
        public Quaternion InitialLocalRotation;
        public Vector3 InitialLocalScale;
        public Vector3 ExplodedLocalOffset;
        public Vector3 ExplodedLocalRotationOffset;
        public bool IsMotorAssembly;

        public Vector3 ExplodedLocalPosition => InitialLocalPosition + ExplodedLocalOffset;
        public Quaternion ExplodedLocalRotation => InitialLocalRotation * Quaternion.Euler(ExplodedLocalRotationOffset);

        public AutoCollectedPart(Transform target)
        {
            Transform = target;
            RefreshBounds();
            CaptureCurrentAsAssembledTransform();
        }

        public void CaptureCurrentAsAssembledTransform()
        {
            InitialLocalPosition = Transform.localPosition;
            InitialLocalRotation = Transform.localRotation;
            InitialLocalScale = Transform.localScale;
        }

        public void RefreshBounds()
        {
            Renderer[] renderers = Transform != null ? Transform.GetComponentsInChildren<Renderer>(false) : null;
            bool hasBounds = false;
            Bounds bounds = new Bounds(Transform != null ? Transform.position : Vector3.zero, Vector3.zero);

            if (renderers != null)
            {
                foreach (Renderer renderer in renderers)
                {
                    if (renderer == null || !renderer.enabled)
                        continue;

                    if (!hasBounds)
                    {
                        bounds = renderer.bounds;
                        hasBounds = true;
                    }
                    else
                    {
                        bounds.Encapsulate(renderer.bounds);
                    }
                }
            }

            Bounds = hasBounds ? bounds : new Bounds(Transform != null ? Transform.position : Vector3.zero, Vector3.zero);
        }
    }

    private void Awake()
    {
        ResolveSceneReferences();
        EnsureCoreShutterParts();
        BuildMotorDecompositionGroups();
        BuildConnectorDecompositionGroups();
        if (!autoCollectMeshParts)
            IncludeRuntimeLargeModelGroups();

        CollectMeshParts();
        CaptureParts();
        CaptureAutoCollectedParts();
        ApplyBeamVisibility(true);
        ApplyControlInteractivity(true);
        UpdateToggleText();
    }

    private void EnsureCoreShutterParts()
    {
        EnsureCoreShutterPart("Bottom_Shutter_Mover");
        EnsureCoreShutterPart("Top_Shutter_Mover");
        EnsureCoreShutterPart("Right_Shutter_Mover");
        EnsureCoreShutterPart("Left_Shutter_Mover");
    }

    private void EnsureCoreShutterPart(string objectName)
    {
        Transform target = GameObject.Find(objectName)?.transform;
        if (target == null)
        {
            Debug.LogWarning($"DecompositionController: required shutter part '{objectName}' was not found.");
            return;
        }

        DecompositionPart part = target.GetComponent<DecompositionPart>();
        if (part == null)
            part = target.gameObject.AddComponent<DecompositionPart>();

        if (!parts.Contains(part))
            parts.Add(part);
    }

    private void BuildMotorDecompositionGroups()
    {
        if (!buildMotorDecompositionGroups)
            return;

        Transform modelRoot = GameObject.Find(modelRootName)?.transform;
        if (modelRoot == null)
            return;

        List<Transform> motors = FindTransformsByPrefix(modelRoot, motorPartNamePrefix);
        List<Transform> brackets = FindTransformsByPrefix(modelRoot, motorBracketNamePrefix);
        HashSet<Transform> usedBrackets = new HashSet<Transform>();
        int createdGroups = 0;

        foreach (Transform motor in motors)
        {
            if (motor == null || IsPartAlreadyRegistered(motor))
                continue;

            Transform bracket = FindNearestAvailableTransform(motor, brackets, usedBrackets);
            if (bracket == null)
                continue;

            usedBrackets.Add(bracket);
            Transform group = EnsureNamedGroup(modelRoot, "Motor_Decomposition_Group", createdGroups + 1, motor, bracket);
            ReparentKeepingWorldTransform(motor, group);
            ReparentKeepingWorldTransform(bracket, group);

            DecompositionPart part = group.GetComponent<DecompositionPart>();
            if (part == null)
                part = group.gameObject.AddComponent<DecompositionPart>();

            if (!parts.Contains(part))
                parts.Add(part);

            createdGroups++;
        }

        if (createdGroups > 0)
            Debug.Log($"DecompositionController: built {createdGroups} motor decomposition groups from '{motorPartNamePrefix}' + '{motorBracketNamePrefix}'.");
        else
            Debug.LogWarning($"DecompositionController: motor decomposition groups were not built. Found motors={motors.Count}, brackets={brackets.Count}. Check prefixes '{motorPartNamePrefix}' and '{motorBracketNamePrefix}'.");
    }

    private void BuildConnectorDecompositionGroups()
    {
        if (!buildConnectorDecompositionGroups)
            return;

        Transform modelRoot = GameObject.Find(modelRootName)?.transform;
        if (modelRoot == null)
            return;

        List<Transform> connectors = FindConnectorTargets(modelRoot);
        List<Transform> mounts = FindTransformsByPrefix(modelRoot, connectorMountNamePrefix);
        HashSet<Transform> usedMounts = new HashSet<Transform>();
        int createdGroups = 0;
        int groupedWithMount = 0;

        foreach (Transform connector in connectors)
        {
            if (connector == null || IsPartAlreadyRegistered(connector))
                continue;

            Transform mount = FindNearestAvailableTransform(connector, mounts, usedMounts);
            if (mount != null)
                usedMounts.Add(mount);

            Transform group = EnsureNamedGroup(modelRoot, "Connector_Decomposition_Group", createdGroups + 1, connector, mount);
            ReparentKeepingWorldTransform(connector, group);
            if (mount != null)
            {
                ReparentKeepingWorldTransform(mount, group);
                groupedWithMount++;
            }

            DecompositionPart part = group.GetComponent<DecompositionPart>();
            if (part == null)
                part = group.gameObject.AddComponent<DecompositionPart>();

            if (!parts.Contains(part))
                parts.Add(part);

            createdGroups++;
        }

        if (createdGroups > 0)
            Debug.Log($"DecompositionController: built {createdGroups} connector decomposition groups ({groupedWithMount} with '{connectorMountNamePrefix}') from '{connectorPartNamePrefix}' / '{secondaryConnectorPartNamePrefix}'.");
        else
            Debug.LogWarning($"DecompositionController: connector decomposition groups were not built. Found connectors={connectors.Count}, mounts={mounts.Count}. Check prefixes '{connectorPartNamePrefix}', '{secondaryConnectorPartNamePrefix}' and '{connectorMountNamePrefix}'.");
    }

    private List<Transform> FindConnectorTargets(Transform modelRoot)
    {
        List<Transform> connectors = FindTransformsByPrefix(modelRoot, connectorPartNamePrefix);
        AddUniqueTransforms(connectors, FindTransformsByPrefix(modelRoot, secondaryConnectorPartNamePrefix));
        return connectors;
    }

    private void AddUniqueTransforms(List<Transform> target, List<Transform> source)
    {
        foreach (Transform item in source)
        {
            if (item != null && !target.Contains(item))
                target.Add(item);
        }
    }

    private List<Transform> FindTransformsByPrefix(Transform root, string namePrefix)
    {
        List<Transform> results = new List<Transform>();
        if (root == null || string.IsNullOrWhiteSpace(namePrefix))
            return results;

        Transform[] children = root.GetComponentsInChildren<Transform>(true);
        foreach (Transform child in children)
        {
            if (child != null && child != root && child.name.StartsWith(namePrefix, System.StringComparison.Ordinal))
                results.Add(child);
        }

        return results;
    }

    private Transform FindNearestAvailableTransform(Transform source, List<Transform> candidates, HashSet<Transform> usedCandidates)
    {
        Transform nearest = null;
        float nearestDistance = float.MaxValue;
        Vector3 sourceCenter = GetTransformCenter(source);

        foreach (Transform candidate in candidates)
        {
            if (candidate == null || usedCandidates.Contains(candidate) || candidate.IsChildOf(source))
                continue;

            float distance = (GetTransformCenter(candidate) - sourceCenter).sqrMagnitude;
            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearest = candidate;
            }
        }

        return nearest;
    }

    private Transform EnsureNamedGroup(Transform modelRoot, string groupPrefix, int index, Transform first, Transform second)
    {
        string groupName = $"{groupPrefix}_{index:00}";
        Transform existing = modelRoot.Find(groupName);
        if (existing != null)
            return existing;

        GameObject groupObject = new GameObject(groupName);
        Transform group = groupObject.transform;
        group.SetParent(modelRoot, true);
        group.position = second != null
            ? (GetTransformCenter(first) + GetTransformCenter(second)) * 0.5f
            : GetTransformCenter(first);
        group.rotation = Quaternion.identity;
        group.localScale = Vector3.one;
        return group;
    }

    private void ReparentKeepingWorldTransform(Transform child, Transform newParent)
    {
        if (child == null || newParent == null || child.parent == newParent)
            return;

        Vector3 position = child.position;
        Quaternion rotation = child.rotation;
        Vector3 scale = child.lossyScale;
        child.SetParent(newParent, true);
        child.SetPositionAndRotation(position, rotation);
        SetLossyScale(child, scale);
    }

    private void SetLossyScale(Transform target, Vector3 lossyScale)
    {
        Transform parent = target.parent;
        if (parent == null)
        {
            target.localScale = lossyScale;
            return;
        }

        Vector3 parentScale = parent.lossyScale;
        target.localScale = new Vector3(
            parentScale.x != 0f ? lossyScale.x / parentScale.x : target.localScale.x,
            parentScale.y != 0f ? lossyScale.y / parentScale.y : target.localScale.y,
            parentScale.z != 0f ? lossyScale.z / parentScale.z : target.localScale.z);
    }

    private Vector3 GetTransformCenter(Transform target)
    {
        return TryCalculateTransformRendererBounds(target, out Bounds bounds) ? bounds.center : target.position;
    }

    private void LateUpdate()
    {
        if (isDecomposed || transitionRoutine != null)
            ApplyBeamVisibility(false);
    }

    public void RegisterToggleButtonText(TMP_Text label)
    {
        toggleButtonText = label;
        UpdateToggleText();
    }

    public void ToggleDecomposition()
    {
        if (transitionRoutine != null)
            return;

        SetDecomposed(!isDecomposed);
    }

    public void SetDecomposed(bool decomposed)
    {
        if (transitionRoutine != null)
            StopCoroutine(transitionRoutine);

        transitionRoutine = StartCoroutine(AnimateDecomposition(decomposed));
    }

    private IEnumerator AnimateDecomposition(bool targetDecomposed)
    {
        if (targetDecomposed)
        {
            CaptureCurrentAsAssembledState();
            CaptureAutoCollectedAsAssembledState();
            RecalculateExplodedOffsets();
        }
        else
        {
            CaptureParts();
        }

        if (targetDecomposed)
        {
            ApplyBeamVisibility(false);
            ApplyControlInteractivity(false);
        }

        List<Vector3> manualStartPositions = new List<Vector3>(parts.Count);
        List<Quaternion> manualStartRotations = new List<Quaternion>(parts.Count);
        List<Vector3> manualTargetPositions = new List<Vector3>(parts.Count);
        List<Quaternion> manualTargetRotations = new List<Quaternion>(parts.Count);
        List<Vector3> manualLiftPositions = new List<Vector3>(parts.Count);
        List<Vector3> autoStartPositions = new List<Vector3>(autoCollectedParts.Count);
        List<Quaternion> autoStartRotations = new List<Quaternion>(autoCollectedParts.Count);
        List<Vector3> autoStartScales = new List<Vector3>(autoCollectedParts.Count);
        List<Vector3> autoTargetPositions = new List<Vector3>(autoCollectedParts.Count);
        List<Quaternion> autoTargetRotations = new List<Quaternion>(autoCollectedParts.Count);
        List<Vector3> autoTargetScales = new List<Vector3>(autoCollectedParts.Count);
        List<Vector3> autoLiftPositions = new List<Vector3>(autoCollectedParts.Count);

        foreach (DecompositionPart part in parts)
        {
            if (part == null)
                continue;

            manualStartPositions.Add(part.transform.localPosition);
            manualStartRotations.Add(part.transform.localRotation);
            manualTargetPositions.Add(targetDecomposed ? part.ExplodedLocalPosition : part.InitialLocalPosition);
            manualTargetRotations.Add(targetDecomposed ? part.ExplodedLocalRotation : part.InitialLocalRotation);
            manualLiftPositions.Add(GetLiftedLocalPosition(part.transform.parent, part.transform.localPosition));
        }

        foreach (AutoCollectedPart part in autoCollectedParts)
        {
            if (part?.Transform == null)
                continue;

            autoStartPositions.Add(part.Transform.localPosition);
            autoStartRotations.Add(part.Transform.localRotation);
            autoStartScales.Add(part.Transform.localScale);
            autoTargetPositions.Add(targetDecomposed ? part.ExplodedLocalPosition : part.InitialLocalPosition);
            autoTargetRotations.Add(targetDecomposed ? part.ExplodedLocalRotation : part.InitialLocalRotation);
            autoTargetScales.Add(part.InitialLocalScale);
            autoLiftPositions.Add(GetLiftedLocalPosition(part.Transform.parent, part.Transform.localPosition));
        }

        float elapsed = 0f;
        while (elapsed < transitionDuration)
        {
            elapsed += Time.deltaTime;
            float t = transitionDuration <= 0f ? 1f : Mathf.Clamp01(elapsed / transitionDuration);
            float curvedT = Mathf.SmoothStep(0f, 1f, t);
            int manualIndex = 0;

            foreach (DecompositionPart part in parts)
            {
                if (part == null)
                    continue;

                part.transform.localPosition = targetDecomposed
                    ? EvaluateDecomposePosition(manualStartPositions[manualIndex], manualLiftPositions[manualIndex], manualTargetPositions[manualIndex], curvedT)
                    : Vector3.Lerp(manualStartPositions[manualIndex], manualTargetPositions[manualIndex], curvedT);
                part.transform.localRotation = Quaternion.Slerp(manualStartRotations[manualIndex], manualTargetRotations[manualIndex], curvedT);
                manualIndex++;
            }

            int autoIndex = 0;
            foreach (AutoCollectedPart part in autoCollectedParts)
            {
                if (part?.Transform == null)
                    continue;

                part.Transform.localPosition = targetDecomposed
                    ? EvaluateDecomposePosition(autoStartPositions[autoIndex], autoLiftPositions[autoIndex], autoTargetPositions[autoIndex], curvedT)
                    : Vector3.Lerp(autoStartPositions[autoIndex], autoTargetPositions[autoIndex], curvedT);
                part.Transform.localRotation = Quaternion.Slerp(autoStartRotations[autoIndex], autoTargetRotations[autoIndex], curvedT);
                part.Transform.localScale = Vector3.Lerp(autoStartScales[autoIndex], autoTargetScales[autoIndex], curvedT);
                autoIndex++;
            }

            yield return null;
        }

        int manualFinalIndex = 0;
        foreach (DecompositionPart part in parts)
        {
            if (part == null)
                continue;

            part.transform.localPosition = manualTargetPositions[manualFinalIndex];
            part.transform.localRotation = manualTargetRotations[manualFinalIndex];
            manualFinalIndex++;
        }

        int autoFinalIndex = 0;
        foreach (AutoCollectedPart part in autoCollectedParts)
        {
            if (part?.Transform == null)
                continue;

            part.Transform.localPosition = autoTargetPositions[autoFinalIndex];
            part.Transform.localRotation = autoTargetRotations[autoFinalIndex];
            part.Transform.localScale = autoTargetScales[autoFinalIndex];
            autoFinalIndex++;
        }

        isDecomposed = targetDecomposed;

        if (!isDecomposed)
        {
            ApplyBeamVisibility(true);
            ApplyControlInteractivity(true);
        }

        UpdateToggleText();
        transitionRoutine = null;
    }

    private void ResolveSceneReferences()
    {
        if (beamIn == null)
            beamIn = GameObject.Find("Beam_In");

        if (beamOut == null)
            beamOut = GameObject.Find("Beam_Out");

        if (controlsToBlock == null || controlsToBlock.Length == 0)
        {
            string[] names =
            {
                "Bottom_Down_Button",
                "Bottom_Up_Button",
                "Top_Down_Button",
                "Top_Up_Button",
                "Left_Neg_Button",
                "Left_Pos_Button",
                "Right_Neg_Button",
                "Right_Pos_Button"
            };

            List<Button> buttons = new List<Button>();
            foreach (string buttonName in names)
            {
                Button button = GameObject.Find(buttonName)?.GetComponent<Button>();
                if (button != null)
                    buttons.Add(button);
            }

            controlsToBlock = buttons.ToArray();
        }
    }

    private void CollectMeshParts()
    {
        autoCollectedParts.Clear();

        if (!autoCollectMeshParts)
            return;

        Transform modelRoot = GameObject.Find(modelRootName)?.transform;
        if (modelRoot == null)
        {
            Debug.LogWarning($"DecompositionController: model root '{modelRootName}' was not found. Mesh auto-collection was skipped.");
            return;
        }

        Renderer[] renderers = modelRoot.GetComponentsInChildren<Renderer>(false);
        HashSet<Transform> collectedTransforms = new HashSet<Transform>();
        int skippedExcluded = 0;
        int skippedManual = 0;
        int skippedDuplicateOrRoot = 0;
        int skippedSmall = 0;

        foreach (Renderer renderer in renderers)
        {
            if (!IsSupportedMeshRenderer(renderer))
                continue;

            Transform target = ResolveAutoCollectTarget(renderer, modelRoot, out bool groupedSmallPart);
            if (target == null || target == modelRoot || collectedTransforms.Contains(target))
            {
                skippedDuplicateOrRoot++;
                continue;
            }

            if (IsChildOfCollectedTransform(target, collectedTransforms))
            {
                skippedDuplicateOrRoot++;
                continue;
            }

            if (IsAutoCollectExcluded(target))
            {
                skippedExcluded++;
                continue;
            }

            bool isMotorAssembly = IsMotorAssemblyTarget(target);
            if ((!isMotorAssembly && IsTransformOrAncestorManuallyControlled(target)) || IsParentOfRegisteredPart(target))
            {
                skippedManual++;
                continue;
            }

            if (target == renderer.transform && ShouldSkipSmallAutoPart(renderer))
            {
                skippedSmall++;
                continue;
            }

            RemoveCollectedChildren(target, collectedTransforms);
            collectedTransforms.Add(target);
            AutoCollectedPart collectedPart = new AutoCollectedPart(target)
            {
                IsMotorAssembly = isMotorAssembly
            };
            autoCollectedParts.Add(collectedPart);
            if (groupedSmallPart)
                skippedSmall++;
        }

        int manualCount = CountManualParts();
        Debug.Log($"DecompositionController: auto-collected {autoCollectedParts.Count} visible mesh parts. Excluded={skippedExcluded}, skipped small/grouped={skippedSmall}, skipped manual/double-shift risk={skippedManual}, skipped duplicate/root={skippedDuplicateOrRoot}, assemble participants={manualCount + autoCollectedParts.Count} ({manualCount} manual + {autoCollectedParts.Count} auto).");
    }

    private bool IsSupportedMeshRenderer(Renderer renderer)
    {
        if (renderer == null || !renderer.enabled || !renderer.gameObject.activeInHierarchy)
            return false;

        return renderer is MeshRenderer || renderer is SkinnedMeshRenderer;
    }

    private bool IsAutoCollectExcluded(Transform target)
    {
        if (excludeBeamObjects && IsExcludedObjectName(target.name))
            return true;

        if (target.GetComponentInParent<Canvas>() != null || target.GetComponent<Camera>() != null || target.GetComponent<Light>() != null)
            return true;

        return IsStaticSupportName(target.name) || HasAncestorNamed(target, IsStaticSupportName);
    }

    private bool ShouldSkipSmallAutoPart(Renderer renderer)
    {
        if (!ignoreSmallParts || renderer == null)
            return false;

        float maxAxis = Mathf.Max(renderer.bounds.size.x, renderer.bounds.size.y, renderer.bounds.size.z);
        if (maxAxis >= minAutoPartSize)
            return false;

        return groupSmallChildrenWithParent || renderer.transform.childCount == 0;
    }

    private Transform ResolveAutoCollectTarget(Renderer renderer, Transform modelRoot, out bool groupedSmallPart)
    {
        groupedSmallPart = false;
        if (renderer == null)
            return null;

        Transform target = renderer.transform;
        if (TryResolveMotorAssemblyTarget(target, modelRoot, out Transform motorTarget))
        {
            groupedSmallPart = motorTarget != target;
            return motorTarget;
        }

        if (!ignoreSmallParts || !groupSmallChildrenWithParent)
            return target;

        float maxAxis = Mathf.Max(renderer.bounds.size.x, renderer.bounds.size.y, renderer.bounds.size.z);
        if (maxAxis >= minAutoPartSize)
            return target;

        Transform groupTarget = FindSmallPartGroupTarget(target, modelRoot);
        if (groupTarget == null || groupTarget == modelRoot)
            return target;

        groupedSmallPart = groupTarget != target;
        return groupTarget;
    }

    private Transform FindSmallPartGroupTarget(Transform smallPart, Transform modelRoot)
    {
        Transform current = smallPart.parent;
        Transform best = null;

        while (current != null && current != modelRoot)
        {
            if (IsAutoCollectExcluded(current) || (!IsMotorAssemblyTarget(current) && IsTransformOrAncestorManuallyControlled(current)))
                break;

            if (TryCalculateTransformRendererBounds(current, out Bounds bounds))
            {
                float maxAxis = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
                if (maxAxis >= minAutoGroupSize || CountSupportedRenderers(current) >= 3)
                    best = current;
            }

            current = current.parent;
        }

        return best;
    }

    private bool TryResolveMotorAssemblyTarget(Transform target, Transform modelRoot, out Transform motorTarget)
    {
        motorTarget = null;
        if (target == null || modelRoot == null)
            return false;

        if (!HasAncestorNamed(target, IsMotorAssemblyName))
            return false;

        Transform current = target;
        Transform best = null;
        while (current != null && current != modelRoot)
        {
            if (IsAutoCollectExcluded(current) || (!IsMotorAssemblyTarget(current) && IsTransformOrAncestorManuallyControlled(current)))
                break;

            if (HasAncestorNamed(current, IsMotorAssemblyName) && TryCalculateTransformRendererBounds(current, out Bounds bounds))
            {
                float maxAxis = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
                if (maxAxis >= minAutoGroupSize || CountSupportedRenderers(current) >= 2)
                    best = current;
            }

            current = current.parent;
        }

        motorTarget = best;
        return motorTarget != null;
    }

    private bool IsMotorAssemblyTarget(Transform target)
    {
        return target != null && (IsMotorAssemblyName(target.name) || HasAncestorNamed(target, IsMotorAssemblyName));
    }

    private int CountSupportedRenderers(Transform root)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(false);
        int count = 0;
        foreach (Renderer renderer in renderers)
        {
            if (IsSupportedMeshRenderer(renderer))
                count++;
        }

        return count;
    }

    private bool IsChildOfCollectedTransform(Transform target, HashSet<Transform> collectedTransforms)
    {
        foreach (Transform collected in collectedTransforms)
        {
            if (collected != null && target.IsChildOf(collected))
                return true;
        }

        return false;
    }

    private void RemoveCollectedChildren(Transform parent, HashSet<Transform> collectedTransforms)
    {
        for (int i = autoCollectedParts.Count - 1; i >= 0; i--)
        {
            Transform collected = autoCollectedParts[i].Transform;
            if (collected != null && collected.IsChildOf(parent))
            {
                collectedTransforms.Remove(collected);
                autoCollectedParts.RemoveAt(i);
            }
        }
    }

    private bool IsTransformOrAncestorManuallyControlled(Transform target)
    {
        foreach (DecompositionPart part in parts)
        {
            if (part != null && target.IsChildOf(part.transform))
                return true;
        }

        return false;
    }

    private bool IsExcludedObjectName(string objectName)
    {
        return objectName.Contains("Beam") ||
               objectName.Contains("Camera") ||
               objectName.Contains("Light") ||
               objectName.Contains("ControlPanel") ||
               objectName.Contains("Control Panel");
    }

    private bool IsStaticSupportName(string objectName)
    {
        return objectName.Contains("BaseFrame") ||
               objectName.Contains("MountPlate") ||
               objectName.Contains("FrameBeam") ||
               objectName.Contains("Post") ||
               objectName.Contains("Mechanical_HousingMounts") ||
               objectName.Contains("HousingBracket") ||
               objectName.Contains("HousingFoot") ||
               objectName.Contains("Environment") ||
               objectName.Contains("Floor") ||
               objectName.Contains("Wall") ||
               objectName.Contains("Platform");
    }

    private bool IsMotorAssemblyName(string objectName)
    {
        return objectName.Contains("Motor") ||
               objectName.Contains("motor") ||
               objectName.Contains("Stepper") ||
               objectName.Contains("stepper") ||
               objectName.Contains("Step") ||
               objectName.Contains("step") ||
               objectName.Contains("Drive") ||
               objectName.Contains("drive");
    }

    private bool HasAncestorNamed(Transform target, System.Func<string, bool> predicate)
    {
        Transform current = target;
        while (current != null)
        {
            if (predicate(current.name))
                return true;

            current = current.parent;
        }

        return false;
    }

    private void IncludeRuntimeLargeModelGroups()
    {
        if (!autoIncludeLargeModelGroups || runtimeLargeGroups == null)
            return;

        Transform modelRoot = GameObject.Find(modelRootName)?.transform;
        if (modelRoot == null)
        {
            Debug.LogWarning($"DecompositionController: model root '{modelRootName}' was not found. Runtime decomposition groups were not added.");
            return;
        }

        foreach (RuntimeDecompositionPart runtimePart in runtimeLargeGroups)
        {
            if (runtimePart == null || string.IsNullOrWhiteSpace(runtimePart.objectName))
                continue;

            List<Transform> targets = FindRuntimeGroupTargets(modelRoot, runtimePart);
            if (targets.Count == 0)
            {
                Debug.LogWarning($"DecompositionController: large model group '{runtimePart.objectName}' was not found under '{modelRoot.name}'.");
                continue;
            }

            foreach (Transform target in targets)
            {
                if (target == null || target == modelRoot)
                    continue;

                if (IsPartAlreadyRegistered(target) || IsChildOfRegisteredPart(target) || IsParentOfRegisteredPart(target))
                    continue;

                DecompositionPart part = target.GetComponent<DecompositionPart>();
                if (part == null)
                    part = target.gameObject.AddComponent<DecompositionPart>();

                part.ExplodedLocalOffset = runtimePart.explodedLocalOffset;
                part.ExplodedLocalRotationOffset = runtimePart.explodedLocalRotationOffset;
                parts.Add(part);
            }
        }
    }

    private List<Transform> FindRuntimeGroupTargets(Transform modelRoot, RuntimeDecompositionPart runtimePart)
    {
        List<Transform> results = new List<Transform>();
        int maxMatches = Mathf.Max(1, runtimePart.maxMatches);

        if (!runtimePart.searchChildrenRecursively)
        {
            Transform directChild = FindDirectChildByName(modelRoot, runtimePart.objectName);
            if (directChild != null)
                results.Add(directChild);

            return results;
        }

        CollectChildrenByName(modelRoot, runtimePart.objectName, results, maxMatches);
        return results;
    }

    private Transform FindDirectChildByName(Transform parent, string childName)
    {
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);
            if (child.name == childName)
                return child;
        }

        return null;
    }

    private void CollectChildrenByName(Transform parent, string childName, List<Transform> results, int maxMatches)
    {
        if (results.Count >= maxMatches)
            return;

        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);
            if (child.name == childName)
            {
                results.Add(child);
                if (results.Count >= maxMatches)
                    return;
            }

            CollectChildrenByName(child, childName, results, maxMatches);
            if (results.Count >= maxMatches)
                return;
        }
    }

    private bool IsPartAlreadyRegistered(Transform target)
    {
        foreach (DecompositionPart part in parts)
        {
            if (part != null && part.transform == target)
                return true;
        }

        return false;
    }

    private bool IsChildOfRegisteredPart(Transform target)
    {
        foreach (DecompositionPart part in parts)
        {
            if (part != null && target.IsChildOf(part.transform))
                return true;
        }

        return false;
    }

    private bool IsParentOfRegisteredPart(Transform target)
    {
        foreach (DecompositionPart part in parts)
        {
            if (part != null && part.transform.IsChildOf(target))
                return true;
        }

        return false;
    }

    private void RecalculateExplodedOffsets()
    {
        Transform modelRoot = GameObject.Find(modelRootName)?.transform;
        Vector3 centerWorld = modelRoot != null ? CalculateModelCenterWorld(modelRoot) : CalculatePartsCenterWorld();
        float modelSize = modelRoot != null ? CalculateModelSize(modelRoot) : 1f;
        Vector3 cameraRight = GetLayoutCameraRight();
        Vector3 cameraForward = GetLayoutCameraForward();

        int manualLayoutIndex = 0;
        foreach (DecompositionPart part in parts)
        {
            if (part == null)
                continue;

            Vector3 outwardWorldOffset = useCameraBalancedLayout
                ? GetBalancedManualOffset(part, centerWorld, cameraRight, cameraForward, manualLayoutIndex)
                : GetRadialManualOffset(part, centerWorld);
            Transform parent = part.transform.parent;
            Vector3 localOffset = parent != null
                ? parent.InverseTransformVector(outwardWorldOffset)
                : outwardWorldOffset;

            part.ExplodedLocalOffset = localOffset;
            manualLayoutIndex++;
        }

        for (int i = 0; i < autoCollectedParts.Count; i++)
        {
            AutoCollectedPart part = autoCollectedParts[i];
            if (part?.Transform == null)
                continue;

            part.RefreshBounds();
            Vector3 directionWorld = part.Bounds.center - centerWorld;
            if (directionWorld.sqrMagnitude < directionEpsilon * directionEpsilon)
                directionWorld = GetDistributedFallbackDirection(i);

            float multiplier = GetPartDistanceMultiplier(part, modelSize);
            Vector3 normalizedDirection = directionWorld.normalized;
            Vector3 outwardWorldOffset = useCameraBalancedLayout
                ? GetBalancedAutoOffset(part, centerWorld, cameraRight, cameraForward, i, multiplier)
                : normalizedDirection * explosionDistance * multiplier + GetDistributedFallbackDirection(i + 17) * centerFallbackRadius * 0.15f;
            outwardWorldOffset = GetLiftedClampedWorldOffset(part.Transform, outwardWorldOffset, part.Bounds);
            Transform parent = part.Transform.parent;
            part.ExplodedLocalOffset = parent != null
                ? parent.InverseTransformVector(outwardWorldOffset)
                : outwardWorldOffset;
            part.ExplodedLocalRotationOffset = GetAutoRotationOffset(normalizedDirection, i, multiplier);
        }
    }

    private Vector3 GetRadialManualOffset(DecompositionPart part, Vector3 centerWorld)
    {
        Vector3 directionWorld = GetManualPartDirectionWorld(part, centerWorld);
        if (directionWorld.sqrMagnitude < directionEpsilon * directionEpsilon)
            directionWorld = Vector3.up;

        float distance = IsCoreShutterMover(part.transform) ? shutterExplosionDistance : explosionDistance;
        return GetLiftedClampedWorldOffset(part.transform, directionWorld.normalized * distance);
    }

    private Vector3 GetBalancedManualOffset(DecompositionPart part, Vector3 centerWorld, Vector3 cameraRight, Vector3 cameraForward, int index)
    {
        if (TryGetCoreShutterBalancedOffset(part.name, cameraRight, cameraForward, out Vector3 shutterOffset))
            return GetLiftedClampedWorldOffset(part.transform, shutterOffset);

        Vector3 partCenter = TryCalculateTransformRendererBounds(part.transform, out Bounds bounds) ? bounds.center : part.transform.position;
        if (TryGetBodyBalancedOffset(part.name, cameraRight, cameraForward, out Vector3 bodyOffset))
            return GetLiftedClampedWorldOffset(part.transform, bodyOffset, bounds);

        if (IsMotorAssemblyName(part.name))
        {
            Vector3 motorOffset = GetMotorAssemblyOffset(part.name, partCenter, centerWorld, cameraRight, cameraForward, index);
            return GetLiftedClampedWorldOffset(part.transform, motorOffset, bounds);
        }

        if (IsConnectorAssemblyName(part.name))
        {
            Vector3 connectorOffset = GetConnectorAssemblyOffset(part.name, partCenter, centerWorld, cameraRight, cameraForward, index);
            return GetLiftedClampedWorldOffset(part.transform, connectorOffset, bounds);
        }

        Vector3 radial = GetHorizontalDirection(partCenter - centerWorld, GetDistributedFallbackDirection(index));
        float side = Vector3.Dot(radial, cameraRight) >= 0f ? 1f : -1f;
        Vector3 sideDirection = cameraRight * side;
        Vector3 outward = Vector3.Slerp(sideDirection, radial, spontaneousRadialBlend).normalized;

        float distanceJitter = Mathf.Lerp(0.82f, 1.18f, StableHash01(part.name, index));
        Vector3 offset = outward * sideLayoutDistance * distanceJitter;
        offset += cameraRight * GetSignedStableJitter(part.name, index + 11, spontaneousSideJitter);
        offset += cameraForward * GetSignedStableJitter(part.name, index + 23, spontaneousDepthJitter);
        offset += Vector3.up * GetSignedStableJitter(part.name, index + 37, spontaneousVerticalJitter);
        return GetLiftedClampedWorldOffset(part.transform, offset, bounds);
    }

    private Vector3 GetBalancedAutoOffset(AutoCollectedPart part, Vector3 centerWorld, Vector3 cameraRight, Vector3 cameraForward, int index, float multiplier)
    {
        if (TryGetBodyBalancedOffset(part.Transform.name, cameraRight, cameraForward, out Vector3 bodyOffset))
            return bodyOffset;

        if (part.IsMotorAssembly)
            return GetMotorAssemblyOffset(part.Transform.name, part.Bounds.center, centerWorld, cameraRight, cameraForward, index);

        if (IsConnectorAssemblyName(part.Transform.name))
            return GetConnectorAssemblyOffset(part.Transform.name, part.Bounds.center, centerWorld, cameraRight, cameraForward, index);

        Vector3 radial = GetHorizontalDirection(part.Bounds.center - centerWorld, GetDistributedFallbackDirection(index + 101));
        float side = GetAlternatingSide(part.Transform.name, index);
        Vector3 sideDirection = cameraRight * side;
        Vector3 outward = Vector3.Slerp(sideDirection, radial, spontaneousRadialBlend).normalized;

        float distance = sideLayoutDistance * Mathf.Clamp(multiplier, 0.45f, 1.25f);
        float distanceJitter = Mathf.Lerp(0.78f, 1.22f, StableHash01(part.Transform.name, index));
        Vector3 offset = outward * distance * distanceJitter;
        offset += cameraRight * GetSignedStableJitter(part.Transform.name, index + 41, spontaneousSideJitter * 0.75f);
        offset += cameraForward * GetSignedStableJitter(part.Transform.name, index + 53, spontaneousDepthJitter);
        offset += Vector3.up * GetSignedStableJitter(part.Transform.name, index + 67, spontaneousVerticalJitter * 0.7f);
        return offset;
    }

    private bool TryGetCoreShutterBalancedOffset(string partName, Vector3 cameraRight, Vector3 cameraForward, out Vector3 offset)
    {
        switch (partName)
        {
            case "Left_Shutter_Mover":
                offset = -cameraRight * shutterExplosionDistance + cameraForward * 7f + Vector3.up * 1.5f;
                return true;
            case "Right_Shutter_Mover":
                offset = cameraRight * shutterExplosionDistance + cameraForward * -6f + Vector3.up * 0.5f;
                return true;
            case "Top_Shutter_Mover":
                offset = cameraRight * (shutterExplosionDistance * 0.35f) + cameraForward * -depthLayoutDistance + Vector3.up * 4f;
                return true;
            case "Bottom_Shutter_Mover":
                offset = -cameraRight * (shutterExplosionDistance * 0.35f) + cameraForward * (depthLayoutDistance * 0.8f) + Vector3.up * -1f;
                return true;
            default:
                offset = Vector3.zero;
                return false;
        }
    }

    private bool TryGetBodyBalancedOffset(string partName, Vector3 cameraRight, Vector3 cameraForward, out Vector3 offset)
    {
        if (partName.StartsWith("0907000c0", System.StringComparison.Ordinal))
        {
            offset = -cameraRight * bodySeparationDistance + cameraForward * (depthLayoutDistance * 0.35f) + Vector3.up * 2f;
            return true;
        }

        if (partName.StartsWith("0907000d0", System.StringComparison.Ordinal))
        {
            offset = cameraRight * bodySeparationDistance + cameraForward * -(depthLayoutDistance * 0.35f) + Vector3.up * 2f;
            return true;
        }

        offset = Vector3.zero;
        return false;
    }

    private Vector3 GetMotorAssemblyOffset(string partName, Vector3 partCenter, Vector3 centerWorld, Vector3 cameraRight, Vector3 cameraForward, int index)
    {
        Vector3 radial = GetHorizontalDirection(partCenter - centerWorld, GetDistributedFallbackDirection(index + 211));
        float side = GetAlternatingSide(partName, index);
        Vector3 sideDirection = cameraRight * side;
        Vector3 outward = Vector3.Slerp(sideDirection, radial, spontaneousRadialBlend * 0.45f).normalized;

        Vector3 offset = outward * motorSideSeparationDistance * motorAssemblyMultiplier;
        offset += cameraForward * GetSignedStableJitter(partName, index + 83, spontaneousDepthJitter * 0.8f);
        offset += Vector3.up * (motorUpwardBoost + GetSignedStableJitter(partName, index + 97, spontaneousVerticalJitter * 0.45f));
        return offset;
    }

    private Vector3 GetConnectorAssemblyOffset(string partName, Vector3 partCenter, Vector3 centerWorld, Vector3 cameraRight, Vector3 cameraForward, int index)
    {
        float side = GetAlternatingSide(partName, index);
        Vector3 radial = GetHorizontalDirection(partCenter - centerWorld, GetDistributedFallbackDirection(index + 421));
        float depthSide = Vector3.Dot(radial, cameraForward) >= 0f ? 1f : -1f;
        float lane = ((index % 4) - 1.5f) * connectorVerticalSpacing;

        Vector3 offset = cameraRight * side * connectorSideSeparationDistance;
        offset += cameraForward * depthSide * connectorDepthSeparationDistance;
        offset += cameraForward * GetSignedStableJitter(partName, index + 127, spontaneousDepthJitter * 0.45f);
        offset += Vector3.up * lane;
        return offset;
    }

    private bool IsConnectorAssemblyName(string objectName)
    {
        return objectName.StartsWith("Connector_Decomposition_Group", System.StringComparison.Ordinal) ||
               objectName.StartsWith(connectorPartNamePrefix, System.StringComparison.Ordinal) ||
               objectName.StartsWith(secondaryConnectorPartNamePrefix, System.StringComparison.Ordinal);
    }

    private float GetAlternatingSide(string partName, int index)
    {
        int number = ExtractTrailingNumber(partName);
        if (number > 0)
            return number % 2 == 0 ? 1f : -1f;

        return StableHash01(partName, index + 311) >= 0.5f ? 1f : -1f;
    }

    private int ExtractTrailingNumber(string value)
    {
        if (string.IsNullOrEmpty(value))
            return -1;

        int end = value.Length - 1;
        while (end >= 0 && !char.IsDigit(value[end]))
            end--;

        if (end < 0)
            return -1;

        int start = end;
        while (start >= 0 && char.IsDigit(value[start]))
            start--;

        string numberText = value.Substring(start + 1, end - start);
        return int.TryParse(numberText, out int number) ? number : -1;
    }

    private Vector3 GetHorizontalDirection(Vector3 direction, Vector3 fallback)
    {
        direction.y = 0f;
        if (direction.sqrMagnitude > directionEpsilon * directionEpsilon)
            return direction.normalized;

        fallback.y = 0f;
        return fallback.sqrMagnitude > directionEpsilon * directionEpsilon ? fallback.normalized : Vector3.right;
    }

    private float GetSignedStableJitter(string name, int salt, float amplitude)
    {
        if (amplitude <= 0f)
            return 0f;

        return Mathf.Lerp(-amplitude, amplitude, StableHash01(name, salt));
    }

    private float StableHash01(string name, int salt)
    {
        unchecked
        {
            int hash = 17;
            hash = hash * 31 + salt;
            if (!string.IsNullOrEmpty(name))
            {
                for (int i = 0; i < name.Length; i++)
                    hash = hash * 31 + name[i];
            }

            hash ^= hash << 13;
            hash ^= hash >> 17;
            hash ^= hash << 5;
            return (hash & 0x7fffffff) / (float)int.MaxValue;
        }
    }

    private Vector3 GetLayoutCameraRight()
    {
        Camera camera = Camera.main;
        Vector3 right = camera != null ? camera.transform.right : Vector3.right;
        right.y = 0f;
        return right.sqrMagnitude > 0.001f ? right.normalized : Vector3.right;
    }

    private Vector3 GetLayoutCameraForward()
    {
        Camera camera = Camera.main;
        Vector3 forward = camera != null ? camera.transform.forward : Vector3.forward;
        forward.y = 0f;
        return forward.sqrMagnitude > 0.001f ? forward.normalized : Vector3.forward;
    }

    private Vector3 GetLiftedClampedWorldOffset(Transform target, Vector3 outwardWorldOffset)
    {
        return GetLiftedClampedWorldOffset(target, outwardWorldOffset, null);
    }

    private Vector3 GetLiftedClampedWorldOffset(Transform target, Vector3 outwardWorldOffset, Bounds? bounds)
    {
        if (target == null)
            return outwardWorldOffset;

        Vector3 result = outwardWorldOffset;
        if (liftBeforeExplode)
            result += Vector3.up * liftHeight;

        if (maxUpwardExplodeOffset > 0f && result.y > maxUpwardExplodeOffset)
            result.y = maxUpwardExplodeOffset;

        float lowestWorldY = bounds.HasValue ? bounds.Value.min.y : target.position.y;
        float finalLowestWorldY = lowestWorldY + result.y;
        if (finalLowestWorldY < minExplodedY)
            result.y += minExplodedY - finalLowestWorldY;

        return result;
    }

    private Vector3 GetLiftedLocalPosition(Transform parent, Vector3 localPosition)
    {
        if (!liftBeforeExplode || liftHeight <= 0f)
            return localPosition;

        if (parent == null)
            return localPosition + Vector3.up * liftHeight;

        Vector3 worldPosition = parent.TransformPoint(localPosition) + Vector3.up * liftHeight;
        return parent.InverseTransformPoint(worldPosition);
    }

    private Vector3 EvaluateDecomposePosition(Vector3 start, Vector3 lifted, Vector3 target, float t)
    {
        if (!liftBeforeExplode || liftHeight <= 0f)
            return Vector3.Lerp(start, target, t);

        const float liftPhase = 0.35f;
        if (t < liftPhase)
            return Vector3.Lerp(start, lifted, Mathf.SmoothStep(0f, 1f, t / liftPhase));

        return Vector3.Lerp(lifted, target, Mathf.SmoothStep(0f, 1f, (t - liftPhase) / (1f - liftPhase)));
    }

    private Vector3 CalculateModelCenterWorld(Transform modelRoot)
    {
        Renderer[] renderers = modelRoot.GetComponentsInChildren<Renderer>(true);
        bool hasBounds = false;
        Bounds bounds = new Bounds(modelRoot.position, Vector3.zero);

        foreach (Renderer renderer in renderers)
        {
            if (renderer == null)
                continue;

            if (!hasBounds)
            {
                bounds = renderer.bounds;
                hasBounds = true;
            }
            else
            {
                bounds.Encapsulate(renderer.bounds);
            }
        }

        return hasBounds ? bounds.center : modelRoot.position;
    }

    private float CalculateModelSize(Transform modelRoot)
    {
        Renderer[] renderers = modelRoot.GetComponentsInChildren<Renderer>(true);
        bool hasBounds = false;
        Bounds bounds = new Bounds(modelRoot.position, Vector3.zero);

        foreach (Renderer renderer in renderers)
        {
            if (!IsSupportedMeshRenderer(renderer))
                continue;

            if (!hasBounds)
            {
                bounds = renderer.bounds;
                hasBounds = true;
            }
            else
            {
                bounds.Encapsulate(renderer.bounds);
            }
        }

        return hasBounds ? Mathf.Max(bounds.size.magnitude, 0.001f) : 1f;
    }

    private Vector3 GetManualPartDirectionWorld(DecompositionPart part, Vector3 centerWorld)
    {
        if (TryGetExplicitMoverDirection(part.name, out Vector3 explicitDirection))
            return explicitDirection;

        if (TryCalculateTransformRendererBounds(part.transform, out Bounds bounds))
            return bounds.center - centerWorld;

        Vector3 directionWorld = part.transform.position - centerWorld;
        if (directionWorld.sqrMagnitude < directionEpsilon * directionEpsilon)
            directionWorld = GetFallbackWorldDirection(part);

        return directionWorld;
    }

    private bool TryGetExplicitMoverDirection(string partName, out Vector3 direction)
    {
        switch (partName)
        {
            case "Top_Shutter_Mover":
                direction = Vector3.up;
                return true;
            case "Bottom_Shutter_Mover":
                direction = Vector3.down;
                return true;
            case "Left_Shutter_Mover":
                direction = Vector3.left;
                return true;
            case "Right_Shutter_Mover":
                direction = Vector3.right;
                return true;
            default:
                direction = Vector3.zero;
                return false;
        }
    }

    private bool IsCoreShutterMover(Transform target)
    {
        if (target == null)
            return false;

        return target.name == "Top_Shutter_Mover" ||
               target.name == "Bottom_Shutter_Mover" ||
               target.name == "Left_Shutter_Mover" ||
               target.name == "Right_Shutter_Mover";
    }

    private bool TryCalculateTransformRendererBounds(Transform root, out Bounds bounds)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(false);
        bool hasBounds = false;
        bounds = new Bounds(root.position, Vector3.zero);

        foreach (Renderer renderer in renderers)
        {
            if (!IsSupportedMeshRenderer(renderer))
                continue;

            if (!hasBounds)
            {
                bounds = renderer.bounds;
                hasBounds = true;
            }
            else
            {
                bounds.Encapsulate(renderer.bounds);
            }
        }

        return hasBounds;
    }

    private float GetPartDistanceMultiplier(AutoCollectedPart part, float modelSize)
    {
        float partSize = part.Bounds.size.magnitude;
        if (part.IsMotorAssembly)
            return motorAssemblyMultiplier;

        if (partSize < modelSize * 0.035f)
            return smallPartMultiplier;

        if (partSize > modelSize * 0.18f)
            return largePartMultiplier;

        return 1f;
    }

    private Vector3 GetDistributedFallbackDirection(int index)
    {
        float goldenAngle = 137.50777f * Mathf.Deg2Rad;
        float angle = index * goldenAngle;
        float y = Mathf.Lerp(-0.75f, 0.75f, ((index * 37) % 100) / 99f);
        float radius = Mathf.Sqrt(Mathf.Max(0.01f, 1f - y * y));
        return new Vector3(Mathf.Cos(angle) * radius, y, Mathf.Sin(angle) * radius).normalized;
    }

    private Vector3 GetAutoRotationOffset(Vector3 directionWorld, int index, float multiplier)
    {
        float sign = index % 2 == 0 ? 1f : -1f;
        float rotationAmount = Mathf.Lerp(8f, 18f, Mathf.InverseLerp(smallPartMultiplier, largePartMultiplier, multiplier));
        return new Vector3(
            directionWorld.z * rotationAmount,
            -directionWorld.x * rotationAmount,
            sign * rotationAmount * 0.35f);
    }

    private Vector3 CalculatePartsCenterWorld()
    {
        Vector3 sum = Vector3.zero;
        int count = 0;

        foreach (DecompositionPart part in parts)
        {
            if (part == null)
                continue;

            sum += part.transform.position;
            count++;
        }

        return count > 0 ? sum / count : Vector3.zero;
    }

    private Vector3 GetFallbackWorldDirection(DecompositionPart part)
    {
        Vector3 fallbackLocalOffset = part.ExplodedLocalOffset;
        if (fallbackLocalOffset.sqrMagnitude < directionEpsilon * directionEpsilon)
            fallbackLocalOffset = GetNamedFallbackLocalDirection(part.name);

        Transform parent = part.transform.parent;
        return parent != null
            ? parent.TransformVector(fallbackLocalOffset)
            : fallbackLocalOffset;
    }

    private Vector3 GetNamedFallbackLocalDirection(string partName)
    {
        return partName switch
        {
            "Top_Shutter_Mover" => new Vector3(0f, 1f, 0.25f),
            "Bottom_Shutter_Mover" => new Vector3(0f, -1f, -0.25f),
            "Left_Shutter_Mover" => Vector3.left,
            "Right_Shutter_Mover" => Vector3.right,
            _ => Vector3.forward
        };
    }

    private void CaptureParts()
    {
        foreach (DecompositionPart part in parts)
        {
            if (part != null)
                part.EnsureInitialTransform();
        }
    }

    private void CaptureAutoCollectedParts()
    {
        foreach (AutoCollectedPart part in autoCollectedParts)
        {
            if (part?.Transform != null)
                part.CaptureCurrentAsAssembledTransform();
        }
    }

    private int CountManualParts()
    {
        int count = 0;
        foreach (DecompositionPart part in parts)
        {
            if (part != null)
                count++;
        }

        return count;
    }

    private void CaptureCurrentAsAssembledState()
    {
        foreach (DecompositionPart part in parts)
        {
            if (part != null)
                part.CaptureCurrentAsAssembledTransform();
        }
    }

    private void CaptureAutoCollectedAsAssembledState()
    {
        foreach (AutoCollectedPart part in autoCollectedParts)
        {
            if (part?.Transform != null)
                part.CaptureCurrentAsAssembledTransform();
        }
    }

    private void ApplyBeamVisibility(bool visible)
    {
        if (beamIn != null)
            beamIn.SetActive(visible);

        if (beamOut != null)
            beamOut.SetActive(visible);
    }

    private void ApplyControlInteractivity(bool enabled)
    {
        ResolveSceneReferences();

        foreach (Button button in controlsToBlock)
        {
            if (button == null)
                continue;

            if (!enabled)
            {
                previousButtonStates[button] = button.interactable;
                button.interactable = false;
            }
            else
            {
                button.interactable = !previousButtonStates.TryGetValue(button, out bool previousState) || previousState;
            }
        }

        if (enabled)
            previousButtonStates.Clear();
    }

    private void UpdateToggleText()
    {
        if (toggleButtonText != null)
            toggleButtonText.text = isDecomposed ? "Assemble" : "Decompose";
    }
}
