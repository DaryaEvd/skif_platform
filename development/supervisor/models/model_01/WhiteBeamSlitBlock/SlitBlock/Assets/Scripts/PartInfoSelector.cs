using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Selects model parts under the pointer, highlights them, and forwards descriptive data to the information panel.
/// </summary>
[DefaultExecutionOrder(50)]
public class PartInfoSelector : MonoBehaviour
{
    [SerializeField] private Camera selectionCamera;
    [SerializeField] private PartInfoPanel infoPanel;
    [SerializeField] private LayerMask selectableLayers = ~0;
    [SerializeField] private float maxDistance = 500f;
    [SerializeField] private Color highlightColor = new Color(1f, 0.72f, 0.18f, 1f);
    [SerializeField] private bool hidePanelOnEmptyClick;
    [SerializeField] private bool autoConfigureCommonParts = true;

    private readonly List<RendererState> highlightedRenderers = new List<RendererState>();
    private PartInfo hoveredInfo;
    private Collider hoveredCollider;
    private bool commonPartsConfigured;

    private struct RendererState
    {
        public Renderer Renderer;
        public MaterialPropertyBlock OriginalBlock;
    }

    private void Awake()
    {
        ResolveReferences();
        ConfigureCommonPartsOnce();
    }

    private void OnEnable()
    {
        ResolveReferences();
        Debug.Log(selectionCamera != null
            ? $"PartInfoSelector enabled on '{gameObject.name}', camera='{selectionCamera.name}'"
            : $"PartInfoSelector enabled on '{gameObject.name}', camera not found");
    }

    private void OnDisable()
    {
        ClearHighlight();
    }

    private void Update()
    {
        ResolveReferences();
        UpdateHover();

        if (!Input.GetMouseButtonDown(0))
            return;

        Debug.Log("PartInfoSelector click");

        bool pointerOverButton = IsPointerOverButton();
        if (pointerOverButton)
        {
            Debug.Log("PartInfoSelector: pointer is over UI Button, click does not change InfoPanel.");
            return;
        }

        if (hoveredInfo != null)
        {
            if (infoPanel == null)
                infoPanel = FindFirstObjectByType<PartInfoPanel>();

            if (infoPanel != null)
            {
                infoPanel.ShowPart(hoveredInfo);
                Debug.Log($"PartInfoSelector click: selected part='{hoveredInfo.PartName}'.");
            }
            else
                Debug.LogWarning("PartInfoSelector: PartInfoPanel was not found.");
        }
        else if (hidePanelOnEmptyClick && infoPanel != null)
        {
            infoPanel.ShowDefault();
            Debug.Log("PartInfoSelector click: empty space, InfoPanel reset.");
        }
        else
        {
            Debug.Log("PartInfoSelector click: no hovered PartInfo.");
        }
    }

    private void ResolveReferences()
    {
        if (selectionCamera == null || !selectionCamera.isActiveAndEnabled)
        {
            Camera ownCamera = GetComponent<Camera>();
            if (ownCamera != null && ownCamera.isActiveAndEnabled)
                selectionCamera = ownCamera;
        }

        if (selectionCamera == null || !selectionCamera.isActiveAndEnabled)
        {
            Camera mainCamera = Camera.main;
            if (mainCamera != null && mainCamera.isActiveAndEnabled)
                selectionCamera = mainCamera;
        }

        if (selectionCamera == null || !selectionCamera.isActiveAndEnabled)
        {
            Camera[] cameras = FindObjectsByType<Camera>(FindObjectsSortMode.None);
            foreach (Camera camera in cameras)
            {
                if (camera != null && camera.isActiveAndEnabled)
                {
                    selectionCamera = camera;
                    break;
                }
            }
        }

        if (infoPanel == null)
            infoPanel = FindFirstObjectByType<PartInfoPanel>();

        ConfigureCommonPartsOnce();
    }

    private void ConfigureCommonPartsOnce()
    {
        if (!autoConfigureCommonParts || commonPartsConfigured)
            return;

        commonPartsConfigured = true;
        int configured = 0;

        configured += ConfigureExact("Beam_In", "Белый пучок",
            "Немонохроматизированный пучок синхротронного излучения, проходящий через блок щелей.",
            "Используется для визуальной демонстрации направления прохождения излучения и изменения апертуры.", 100);
        configured += ConfigureExact("Beam_Out", "Выходной пучок",
            "Часть пучка после прохождения через рабочее окно блока щелей.",
            "Изменяет видимую ширину и высоту в зависимости от положения шторок.", 100);

        configured += ConfigureExact("Top_Shutter", "Верхняя шторка",
            "Подвижный элемент, ограничивающий апертуру сверху.",
            "При перемещении изменяет верхнюю границу выходного пучка.", 95);
        configured += ConfigureExact("Top_Shutter_Mover", "Верхняя шторка",
            "Приводимая верхняя шторка в составе mover-узла.",
            "При перемещении изменяет верхнюю границу апертуры и выходного пучка.", 95);
        configured += ConfigureExact("Bottom_Shutter", "Нижняя шторка",
            "Подвижный элемент, ограничивающий апертуру снизу.",
            "При перемещении изменяет нижнюю границу выходного пучка.", 95);
        configured += ConfigureExact("Bottom_Shutter_Mover", "Нижняя шторка",
            "Приводимая нижняя шторка в составе mover-узла.",
            "При перемещении изменяет нижнюю границу апертуры и выходного пучка.", 95);
        configured += ConfigureExact("Left_Shutter", "Левая шторка",
            "Подвижный элемент, ограничивающий апертуру слева.",
            "При перемещении изменяет ширину выходного пучка.", 95);
        configured += ConfigureExact("Left_Shutter_Mover", "Левая шторка",
            "Приводимая левая шторка в составе mover-узла.",
            "При перемещении изменяет левую границу апертуры и ширину пучка.", 95);
        configured += ConfigureExact("Right_Shutter", "Правая шторка",
            "Подвижный элемент, ограничивающий апертуру справа.",
            "При перемещении изменяет ширину выходного пучка.", 95);
        configured += ConfigureExact("Right_Shutter_Mover", "Правая шторка",
            "Приводимая правая шторка в составе mover-узла.",
            "При перемещении изменяет правую границу апертуры и ширину пучка.", 95);

        configured += ConfigurePrefix("0907000c0", "Корпус блока щелей",
            "Крупная несущая часть конструкции, внутри которой расположены подвижные элементы.",
            "Формирует основу модели и показывает общий вид узла.", 10);
        configured += ConfigurePrefix("0907000d0", "Корпус блока щелей",
            "Крупная корпусная часть блока щелей.",
            "Помогает показать конструкцию прибора в собранном и разобранном виде.", 10);

        configured += ConfigurePrefix("Motor_Decomposition_Group", "Шаговый двигатель",
            "Приводной узел со шаговым двигателем и креплением.",
            "Показывает связь между системой управления и механическим перемещением шторки.", 90);
        configured += ConfigurePrefix("Nema 17 motor", "Шаговый двигатель",
            "Приводной элемент, обеспечивающий перемещение соответствующей шторки.",
            "Показывает связь между системой управления и механическим перемещением.", 90);
        configured += ConfigurePrefix("skalaknap", "Приводной узел",
            "Крепление и элементы передачи движения от двигателя к подвижной части.",
            "Используется для объяснения механической связи привода и шторки.", 80);
        configured += ConfigurePrefix("Dsub", "Крепёжные и разъёмные элементы",
            "Вспомогательные элементы конструкции и подключения.",
            "Повышают конструктивную достоверность демонстрационной модели.", 75);
        configured += ConfigurePrefix("09070011a4", "Крепёжные элементы",
            "Малые элементы, обеспечивающие соединение частей конструкции.",
            "Используются для повышения конструктивной достоверности модели.", 70);
        configured += ConfigurePrefix("KF Claw grip", "Крепёжные элементы",
            "Зажимные и крепёжные элементы корпуса.",
            "Показывают, как отдельные части узла соединяются между собой.", 70);
        configured += ConfigureExact("BaseFrame", "Подставка",
            "Опорная рама, на которой установлен демонстрационный блок щелей.",
            "Убирает ощущение подвешенной модели и показывает монтажную основу.", 65);
        configured += ConfigureExact("MountPlate", "Монтажная плита",
            "Плита основания для крепления блока и вспомогательных элементов.",
            "Показывает, как узел может быть установлен на стенде.", 65);
        configured += ConfigureExact("Mechanical_HousingMounts", "Опоры корпуса",
            "Крепления, связывающие корпус блока щелей с монтажной конструкцией.",
            "Делают модель конструктивно завершённой.", 65);

        Debug.Log($"PartInfoSelector: configured {configured} common interactive parts.");
    }

    private void UpdateHover()
    {
        if (selectionCamera == null)
        {
            Debug.LogWarning("PartInfoSelector: active camera was not found. Assign Main Camera or tag the camera as MainCamera.");
            SetHoveredInfo(null, null);
            return;
        }

        Ray ray = selectionCamera.ScreenPointToRay(Input.mousePosition);
        if (!IsValidRay(ray))
        {
            Debug.LogWarning($"PartInfoSelector: invalid ray from camera '{selectionCamera.name}'. Raycast skipped.");
            SetHoveredInfo(null, null);
            return;
        }

        RaycastHit[] hits = Physics.RaycastAll(ray, maxDistance, selectableLayers, QueryTriggerInteraction.Ignore);
        if (hits.Length == 0)
        {
            SetHoveredInfo(null, null);
            return;
        }

        if (TryPickBestPartInfo(hits, out PartInfo bestInfo, out Collider bestCollider))
            SetHoveredInfo(bestInfo, bestCollider);
        else
            SetHoveredInfo(null, null);
    }

    private bool IsValidRay(Ray ray)
    {
        Vector3 direction = ray.direction;
        if (float.IsNaN(direction.x) || float.IsNaN(direction.y) || float.IsNaN(direction.z) ||
            float.IsInfinity(direction.x) || float.IsInfinity(direction.y) || float.IsInfinity(direction.z))
            return false;

        float sqrMagnitude = direction.sqrMagnitude;
        return sqrMagnitude > 0.000001f && Mathf.Abs(1f - sqrMagnitude) <= 0.01f;
    }

    private PartInfo FindPartInfo(Collider targetCollider)
    {
        if (targetCollider == null)
            return null;

        PartInfo info = targetCollider.GetComponent<PartInfo>();
        if (info == null)
            info = targetCollider.GetComponentInChildren<PartInfo>();
        if (info == null)
            info = targetCollider.GetComponentInParent<PartInfo>();

        return info;
    }

    private bool TryPickBestPartInfo(RaycastHit[] hits, out PartInfo bestInfo, out Collider bestCollider)
    {
        bestInfo = null;
        bestCollider = null;
        float bestScore = float.MinValue;

        foreach (RaycastHit hit in hits)
        {
            PartInfo info = FindPartInfo(hit.collider);
            if (info == null)
                continue;

            // Priority lets precise parts win over large body colliders that may sit in front.
            float score = info.SelectionPriority * 1000f - hit.distance;
            if (score <= bestScore)
                continue;

            bestScore = score;
            bestInfo = info;
            bestCollider = hit.collider;
        }

        return bestInfo != null;
    }

    private void SetHoveredInfo(PartInfo info, Collider sourceCollider)
    {
        if (hoveredInfo == info && hoveredCollider == sourceCollider)
            return;

        ClearHighlight();
        hoveredInfo = info;
        hoveredCollider = sourceCollider;

        if (hoveredInfo == null)
        {
            Debug.Log("PartInfoSelector hover: none");
            return;
        }

        ApplyHighlight(hoveredInfo);
        string colliderName = hoveredCollider != null ? hoveredCollider.gameObject.name : "none";
        Debug.Log($"PartInfoSelector hover: collider='{colliderName}', part='{hoveredInfo.PartName}'");
    }

    private void ApplyHighlight(PartInfo info)
    {
        Renderer[] renderers = info.GetComponentsInChildren<Renderer>(true);
        foreach (Renderer targetRenderer in renderers)
        {
            if (targetRenderer == null)
                continue;

            MaterialPropertyBlock originalBlock = new MaterialPropertyBlock();
            targetRenderer.GetPropertyBlock(originalBlock);

            MaterialPropertyBlock highlightBlock = new MaterialPropertyBlock();
            targetRenderer.GetPropertyBlock(highlightBlock);
            highlightBlock.SetColor("_BaseColor", highlightColor);
            highlightBlock.SetColor("_Color", highlightColor);
            highlightBlock.SetColor("_EmissionColor", highlightColor * 0.75f);
            targetRenderer.SetPropertyBlock(highlightBlock);

            highlightedRenderers.Add(new RendererState
            {
                Renderer = targetRenderer,
                OriginalBlock = originalBlock
            });
        }
    }

    private void ClearHighlight()
    {
        foreach (RendererState state in highlightedRenderers)
        {
            if (state.Renderer != null)
                state.Renderer.SetPropertyBlock(state.OriginalBlock);
        }

        highlightedRenderers.Clear();
    }

    private bool IsPointerOverButton()
    {
        if (EventSystem.current == null)
            return false;

        PointerEventData eventData = new PointerEventData(EventSystem.current)
        {
            position = Input.mousePosition
        };

        List<RaycastResult> results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(eventData, results);

        foreach (RaycastResult result in results)
        {
            if (result.gameObject.GetComponentInParent<Button>() != null)
                return true;
        }

        return false;
    }

    private int ConfigureExact(string objectName, string partName, string description, string role, int priority)
    {
        GameObject target = GameObject.Find(objectName);
        return ConfigureTarget(target != null ? target.transform : null, partName, description, role, priority);
    }

    private int ConfigurePrefix(string namePrefix, string partName, string description, string role, int priority)
    {
        int count = 0;
        foreach (Transform target in FindTransformsByPrefix(namePrefix))
            count += ConfigureTarget(target, partName, description, role, priority);

        return count;
    }

    private int ConfigureTarget(Transform target, string partName, string description, string role, int priority)
    {
        if (target == null)
            return 0;

        PartInfo info = target.GetComponent<PartInfo>();
        if (info == null)
            info = target.gameObject.AddComponent<PartInfo>();

        info.Configure(partName, description, role, priority);
        info.EnsureSelectableCollider();
        return 1;
    }

    private List<Transform> FindTransformsByPrefix(string namePrefix)
    {
        List<Transform> results = new List<Transform>();
        if (string.IsNullOrWhiteSpace(namePrefix))
            return results;

        Transform[] transforms = FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Transform target in transforms)
        {
            if (target != null && target.name.StartsWith(namePrefix, StringComparison.Ordinal))
                results.Add(target);
        }

        return results;
    }
}
