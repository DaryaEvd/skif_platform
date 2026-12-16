using UnityEngine;

/// <summary>
/// Описывает отдельную конструктивную часть затвора, участвующую в режиме декомпозиции.
/// Хранит исходный локальный Transform и индивидуальные параметры визуального разлета.
/// </summary>
/// <remarks>
/// Компонент относится только к режиму просмотра конструкции и не меняет состояние FSM затвора.
/// Для выбора детали на объекте или дочерних объектах должен быть Collider.
/// TODO: Добавить единый objectId для связи детали с metadata asset цифрового двойника.
/// </remarks>
public class ExplodablePart : MonoBehaviour
{
    [Header("Описание детали")]
    /// <summary>
    /// Отображаемое имя детали для панели декомпозиции.
    /// </summary>
    public string displayName;

    [TextArea(3, 6)]
    /// <summary>
    /// Краткое описание назначения детали или узла.
    /// </summary>
    public string description;

    [Header("Декомпозиция")]
    /// <summary>
    /// Индивидуальное локальное смещение детали в разобранном виде.
    /// Задается в Inspector для каждой группы модели.
    /// </summary>
    public Vector3 decompositionOffset;

    /// <summary>
    /// Дополнительный локальный поворот детали в разобранном виде, градусы Эйлера.
    /// </summary>
    public Vector3 decompositionRotation;

    /// <summary>
    /// Множитель локального масштаба в разобранном виде.
    /// Обычно оставляется равным Vector3.one.
    /// </summary>
    public Vector3 explodedScaleMultiplier = Vector3.one;

    [Header("Подсветка")]
    /// <summary>
    /// Разрешает простую подсветку детали при выборе.
    /// </summary>
    public bool enableHighlight = true;

    /// <summary>
    /// Если включено, подсветка применяется ко всем дочерним Renderer детали.
    /// </summary>
    public bool includeChildRenderers = true;

    /// <summary>
    /// Цвет демонстрационной подсветки выбранной детали.
    /// </summary>
    public Color highlightColor = new Color(1f, 0.85f, 0.15f, 1f);

    /// <summary>
    /// Возвращает true, если деталь или ее дочерние объекты имеют Collider для Raycast-выбора.
    /// </summary>
    public bool HasCollider => GetComponentInChildren<Collider>() != null;

    /// <summary>
    /// Текущий прогресс визуальной декомпозиции: 0 - собранное положение, 1 - разнесенное положение.
    /// </summary>
    public float CurrentProgress { get; private set; }

    private Vector3 originalLocalPosition;
    private Quaternion originalLocalRotation;
    private Vector3 originalLocalScale;

    private Renderer[] cachedRenderers;
    private Material[][] cachedMaterials;
    private Color[][] originalColors;
    private Color[][] originalEmissionColors;
    private bool initialTransformCached;
    private bool highlightInitialized;
    private bool isHighlighted;

    private const string BaseColorProperty = "_BaseColor";
    private const string ColorProperty = "_Color";
    private const string EmissionColorProperty = "_EmissionColor";

    private void Awake()
    {
        CacheInitialTransform();
        CacheRenderers();
    }

    private void Reset()
    {
        displayName = gameObject.name;
    }

    /// <summary>
    /// Запоминает исходное локальное положение, поворот и масштаб детали.
    /// Эти данные используются для обратной сборки модели.
    /// </summary>
    public void CacheInitialTransform()
    {
        originalLocalPosition = transform.localPosition;
        originalLocalRotation = transform.localRotation;
        originalLocalScale = transform.localScale;
        initialTransformCached = true;
    }

    /// <summary>
    /// Мгновенно переводит деталь в разнесенное положение.
    /// </summary>
    public void MoveToExploded()
    {
        SetExplodedProgress(1f);
    }

    /// <summary>
    /// Мгновенно возвращает деталь в исходное положение.
    /// </summary>
    public void MoveToOriginal()
    {
        SetExplodedProgress(0f);
    }

    /// <summary>
    /// Применяет промежуточное положение декомпозиции.
    /// </summary>
    /// <param name="progress">Значение 0..1 между исходным и разнесенным Transform.</param>
    public void SetExplodedProgress(float progress)
    {
        if (!initialTransformCached)
            CacheInitialTransform();

        CurrentProgress = Mathf.Clamp01(progress);

        Vector3 targetPosition = originalLocalPosition + decompositionOffset;
        Quaternion targetRotation = originalLocalRotation * Quaternion.Euler(decompositionRotation);
        Vector3 targetScale = Vector3.Scale(originalLocalScale, explodedScaleMultiplier);

        transform.localPosition = Vector3.Lerp(originalLocalPosition, targetPosition, CurrentProgress);
        transform.localRotation = Quaternion.Slerp(originalLocalRotation, targetRotation, CurrentProgress);
        transform.localScale = Vector3.Lerp(originalLocalScale, targetScale, CurrentProgress);
    }

    /// <summary>
    /// Включает или снимает демонстрационную подсветку выбранной детали.
    /// Подсветка выполняется через экземпляры материалов Renderer.
    /// </summary>
    public void SetHighlighted(bool highlighted)
    {
        if (!enableHighlight)
            return;

        if (!highlightInitialized)
            CacheRenderers();

        if (cachedRenderers == null || cachedRenderers.Length == 0)
            return;

        if (isHighlighted == highlighted)
            return;

        isHighlighted = highlighted;

        for (int rendererIndex = 0; rendererIndex < cachedRenderers.Length; rendererIndex++)
        {
            Renderer cachedRenderer = cachedRenderers[rendererIndex];
            if (cachedRenderer == null)
                continue;

            Material[] materials = cachedMaterials[rendererIndex];

            for (int materialIndex = 0; materialIndex < materials.Length; materialIndex++)
            {
                Material material = materials[materialIndex];
                if (material == null)
                    continue;

                if (highlighted)
                {
                    SetMaterialColor(material, highlightColor);
                    SetMaterialEmission(material, highlightColor);
                }
                else
                {
                    SetMaterialColor(material, originalColors[rendererIndex][materialIndex]);
                    SetMaterialEmission(material, originalEmissionColors[rendererIndex][materialIndex]);
                }
            }
        }
    }

    /// <summary>
    /// Возвращает точку фокусировки камеры по центру bounds Renderer детали.
    /// Если Renderer отсутствует, используется позиция Transform.
    /// </summary>
    public Vector3 GetFocusPoint()
    {
        Bounds bounds = new Bounds(transform.position, Vector3.zero);
        bool hasBounds = false;

        if (!highlightInitialized)
            CacheRenderers();

        if (cachedRenderers != null)
        {
            foreach (Renderer cachedRenderer in cachedRenderers)
            {
                if (cachedRenderer == null)
                    continue;

                if (!hasBounds)
                {
                    bounds = cachedRenderer.bounds;
                    hasBounds = true;
                }
                else
                {
                    bounds.Encapsulate(cachedRenderer.bounds);
                }
            }
        }

        return hasBounds ? bounds.center : transform.position;
    }

    private void CacheRenderers()
    {
        cachedRenderers = includeChildRenderers
            ? GetComponentsInChildren<Renderer>(true)
            : GetComponents<Renderer>();

        cachedMaterials = new Material[cachedRenderers.Length][];
        originalColors = new Color[cachedRenderers.Length][];
        originalEmissionColors = new Color[cachedRenderers.Length][];

        for (int rendererIndex = 0; rendererIndex < cachedRenderers.Length; rendererIndex++)
        {
            Renderer cachedRenderer = cachedRenderers[rendererIndex];
            cachedMaterials[rendererIndex] = cachedRenderer.materials;
            originalColors[rendererIndex] = new Color[cachedMaterials[rendererIndex].Length];
            originalEmissionColors[rendererIndex] = new Color[cachedMaterials[rendererIndex].Length];

            for (int materialIndex = 0; materialIndex < cachedMaterials[rendererIndex].Length; materialIndex++)
            {
                Material material = cachedMaterials[rendererIndex][materialIndex];
                originalColors[rendererIndex][materialIndex] = GetMaterialColor(material);
                originalEmissionColors[rendererIndex][materialIndex] = GetMaterialEmission(material);
            }
        }

        highlightInitialized = true;
    }

    private Color GetMaterialColor(Material material)
    {
        if (material == null)
            return Color.white;

        if (material.HasProperty(BaseColorProperty))
            return material.GetColor(BaseColorProperty);

        if (material.HasProperty(ColorProperty))
            return material.GetColor(ColorProperty);

        return Color.white;
    }

    private void SetMaterialColor(Material material, Color color)
    {
        if (material.HasProperty(BaseColorProperty))
            material.SetColor(BaseColorProperty, color);

        if (material.HasProperty(ColorProperty))
            material.SetColor(ColorProperty, color);
    }

    private Color GetMaterialEmission(Material material)
    {
        if (material != null && material.HasProperty(EmissionColorProperty))
            return material.GetColor(EmissionColorProperty);

        return Color.black;
    }

    private void SetMaterialEmission(Material material, Color color)
    {
        if (material == null || !material.HasProperty(EmissionColorProperty))
            return;

        if (color.maxColorComponent > 0.001f)
            material.EnableKeyword("_EMISSION");

        material.SetColor(EmissionColorProperty, color);
    }
}
