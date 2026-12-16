using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

/// <summary>
/// Builds supporting mechanical frame geometry around the slit model in edit mode and at runtime.
/// </summary>
[ExecuteAlways]
[DisallowMultipleComponent]
[DefaultExecutionOrder(-200)]
public class MechanicalSupportBuilder : MonoBehaviour
{
    [SerializeField] private string modelRootName = "IB-C80-HV Slit (1)";
    [SerializeField] private Color frameColor = new Color(0.62f, 0.65f, 0.67f, 1f);
    [SerializeField] private Color plateColor = new Color(0.82f, 0.84f, 0.85f, 1f);
    [SerializeField] private Color railColor = new Color(0.72f, 0.75f, 0.77f, 1f);
    [SerializeField] private Color carriageColor = new Color(0.9f, 0.91f, 0.9f, 1f);

    private Material frameMaterial;
    private Material plateMaterial;
    private Material railMaterial;
    private Material carriageMaterial;

    private void OnEnable()
    {
        if (Application.isPlaying)
            Build();
#if UNITY_EDITOR
        else
            ScheduleBuildInEditor();
#endif
    }

    private void Awake()
    {
        if (Application.isPlaying)
            Build();
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (Application.isPlaying)
            return;

        ScheduleBuildInEditor();
    }

    private void ScheduleBuildInEditor()
    {
        EditorApplication.delayCall -= BuildInEditor;
        EditorApplication.delayCall += BuildInEditor;
    }

    private void BuildInEditor()
    {
        if (this == null || Application.isPlaying)
            return;

        Build();
    }
#endif

    [ContextMenu("Rebuild Mechanical Supports")]
    private void Build()
    {
        CreateMaterials();
        BuildBaseFrame();

        Transform modelRoot = GameObject.Find(modelRootName)?.transform;
        if (modelRoot == null)
        {
            Debug.LogWarning($"MechanicalSupportBuilder: model root '{modelRootName}' was not found.");
            return;
        }

        BuildHousingMounts(modelRoot);
        RemoveMoverSupport("Bottom_Shutter_Mover");
        RemoveMoverSupport("Top_Shutter_Mover");
        RemoveMoverSupport("Left_Shutter_Mover");
        RemoveMoverSupport("Right_Shutter_Mover");

#if UNITY_EDITOR
        if (!Application.isPlaying && gameObject.scene.IsValid())
        {
            EditorUtility.SetDirty(gameObject);
            EditorSceneManager.MarkSceneDirty(gameObject.scene);
        }
#endif
    }

    private void CreateMaterials()
    {
        frameMaterial = CreateMaterial("Runtime_Frame_Material", frameColor, 0.38f);
        plateMaterial = CreateMaterial("Runtime_MountPlate_Material", plateColor, 0.32f);
        railMaterial = CreateMaterial("Runtime_Rail_Material", railColor, 0.42f);
        carriageMaterial = CreateMaterial("Runtime_Carriage_Material", carriageColor, 0.28f);
    }

    private Material CreateMaterial(string materialName, Color color, float smoothness)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Standard");

        Material material = new Material(shader)
        {
            name = materialName
        };
        material.SetColor("_BaseColor", color);
        material.SetColor("_Color", color);
        material.SetFloat("_Smoothness", smoothness);
        return material;
    }

    private void BuildBaseFrame()
    {
        Transform root = EnsureGroup(transform, "BaseFrame");

        CreateBox(root, "MountPlate", new Vector3(13.5f, -7.95f, 0f), Quaternion.identity, new Vector3(30f, 0.55f, 20f), plateMaterial);
        CreateBox(root, "FrontFrameBeam", new Vector3(13.5f, -6.95f, -9.2f), Quaternion.identity, new Vector3(31f, 1.1f, 0.9f), frameMaterial);
        CreateBox(root, "BackFrameBeam", new Vector3(13.5f, -6.95f, 9.2f), Quaternion.identity, new Vector3(31f, 1.1f, 0.9f), frameMaterial);
        CreateBox(root, "LeftFrameBeam", new Vector3(-1.4f, -6.95f, 0f), Quaternion.identity, new Vector3(0.9f, 1.1f, 19f), frameMaterial);
        CreateBox(root, "RightFrameBeam", new Vector3(28.4f, -6.95f, 0f), Quaternion.identity, new Vector3(0.9f, 1.1f, 19f), frameMaterial);

        CreateBox(root, "LeftFrontPost", new Vector3(1.5f, -2.9f, -7.4f), Quaternion.identity, new Vector3(1.1f, 8f, 1.1f), frameMaterial);
        CreateBox(root, "RightFrontPost", new Vector3(25.5f, -2.9f, -7.4f), Quaternion.identity, new Vector3(1.1f, 8f, 1.1f), frameMaterial);
        CreateBox(root, "LeftBackPost", new Vector3(1.5f, -2.9f, 7.4f), Quaternion.identity, new Vector3(1.1f, 8f, 1.1f), frameMaterial);
        CreateBox(root, "RightBackPost", new Vector3(25.5f, -2.9f, 7.4f), Quaternion.identity, new Vector3(1.1f, 8f, 1.1f), frameMaterial);
    }

    private void BuildHousingMounts(Transform modelRoot)
    {
        Transform group = EnsureGroup(modelRoot, "Mechanical_HousingMounts");
        CreateBox(group, "LowerHousingBracket", new Vector3(13.5f, 4.9f, -7.8f), Quaternion.identity, new Vector3(20f, 1.1f, 1f), frameMaterial);
        CreateBox(group, "RearHousingBracket", new Vector3(13.5f, 5.1f, 7.8f), Quaternion.identity, new Vector3(20f, 1.1f, 1f), frameMaterial);
        CreateBox(group, "LeftHousingFoot", new Vector3(4.4f, 0.1f, 0f), Quaternion.identity, new Vector3(1.4f, 9.5f, 13f), plateMaterial);
        CreateBox(group, "RightHousingFoot", new Vector3(22.6f, 0.1f, 0f), Quaternion.identity, new Vector3(1.4f, 9.5f, 13f), plateMaterial);
    }

    private void RemoveMoverSupport(string moverName)
    {
        Transform mover = GameObject.Find(moverName)?.transform;
        if (mover == null)
            return;

        DestroyDirectChild(mover, "Mechanical_DriveSupport");
    }

    private Vector3 GetMoverWorldAxis(Transform mover, ShutterMoverController controller)
    {
        if (controller == null)
            return mover.right;

        return controller.GetMoveAxis() switch
        {
            ShutterMoverController.Axis.X => mover.right,
            ShutterMoverController.Axis.Y => mover.up,
            ShutterMoverController.Axis.Z => mover.forward,
            _ => mover.right
        };
    }

    private Vector3 GetVisualCenter(Transform root)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
            return root.position;

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);

        return bounds.center;
    }

    private Transform EnsureGroup(Transform parent, string groupName)
    {
        Transform group = parent.Find(groupName);
        if (group != null)
            return group;

        GameObject groupObject = new GameObject(groupName);
        groupObject.transform.SetParent(parent, false);
#if UNITY_EDITOR
        if (!Application.isPlaying)
            Undo.RegisterCreatedObjectUndo(groupObject, "Create mechanical support group");
#endif
        return groupObject.transform;
    }

    private void CreateBox(Transform parent, string objectName, Vector3 worldPosition, Quaternion worldRotation, Vector3 worldScale, Material material)
    {
        GameObject existing = FindDirectChild(parent, objectName);
        GameObject box = existing != null ? existing : GameObject.CreatePrimitive(PrimitiveType.Cube);
#if UNITY_EDITOR
        if (!Application.isPlaying && existing == null)
            Undo.RegisterCreatedObjectUndo(box, "Create mechanical support");
#endif
        box.name = objectName;
        box.transform.SetParent(parent, true);
        box.transform.SetPositionAndRotation(worldPosition, worldRotation);
        box.transform.localScale = worldScale;
        ApplyRenderer(box, material);
        RemoveCollider(box);
    }

    private void CreateCylinder(Transform parent, string objectName, Vector3 worldPosition, Quaternion worldRotation, float radius, float length, Material material)
    {
        GameObject existing = FindDirectChild(parent, objectName);
        GameObject cylinder = existing != null ? existing : GameObject.CreatePrimitive(PrimitiveType.Cylinder);
#if UNITY_EDITOR
        if (!Application.isPlaying && existing == null)
            Undo.RegisterCreatedObjectUndo(cylinder, "Create mechanical support");
#endif
        cylinder.name = objectName;
        cylinder.transform.SetParent(parent, true);
        cylinder.transform.SetPositionAndRotation(worldPosition, worldRotation);
        cylinder.transform.localScale = new Vector3(radius, length * 0.5f, radius);
        ApplyRenderer(cylinder, material);
        RemoveCollider(cylinder);
    }

    private GameObject FindDirectChild(Transform parent, string objectName)
    {
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);
            if (child.name == objectName)
                return child.gameObject;
        }

        return null;
    }

    private void DestroyDirectChild(Transform parent, string objectName)
    {
        GameObject child = FindDirectChild(parent, objectName);
        if (child == null)
            return;

        if (Application.isPlaying)
            Destroy(child);
        else
            DestroyImmediate(child);
    }

    private void ApplyRenderer(GameObject target, Material material)
    {
        Renderer renderer = target.GetComponent<Renderer>();
        if (renderer != null)
            renderer.sharedMaterial = material;
    }

    private void RemoveCollider(GameObject target)
    {
        Collider collider = target.GetComponent<Collider>();
        if (collider == null)
            return;

        if (Application.isPlaying)
            Destroy(collider);
        else
            DestroyImmediate(collider);
    }
}
