using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Центральный контроллер режима декомпозиции затвора.
/// Управляет визуальной разборкой/сборкой конструктивных частей и выбором детали.
/// </summary>
/// <remarks>
/// Контроллер не отправляет команды в FSM и не меняет рабочее состояние затвора.
/// Переключение между Control Mode и Decomposition Mode выполняет ShutterModeController.
/// </remarks>
public class ShutterDecompositionController : MonoBehaviour
{
    [Header("Детали")]
    /// <summary>
    /// Список деталей, участвующих в декомпозиции.
    /// Каждая деталь хранит собственные исходные координаты и смещение разлета.
    /// </summary>
    public List<ExplodablePart> parts = new List<ExplodablePart>();

    /// <summary>
    /// Разрешает автоматический сбор ExplodablePart из дочерних объектов при старте.
    /// </summary>
    public bool autoCollectPartsFromChildren = true;

    /// <summary>
    /// Выводит предупреждения для деталей без Collider, которые нельзя выбрать Raycast-ом.
    /// </summary>
    public bool warnAboutMissingColliders = true;

    [Header("Анимация")]
    /// <summary>
    /// Длительность анимации разлета или сборки, секунды.
    /// </summary>
    public float animationDuration = 1.2f;

    /// <summary>
    /// Кривая плавности для Transform-анимации деталей.
    /// </summary>
    public AnimationCurve animationCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Камера")]
    /// <summary>
    /// Орбитальная камера, target которой переключается на выбранную деталь.
    /// </summary>
    public OrbitCameraInputSystem orbitCamera;

    /// <summary>
    /// Общая точка фокуса затвора для возврата камеры после выхода из декомпозиции.
    /// </summary>
    public Transform defaultCameraTarget;

    /// <summary>
    /// Специальная точка фокуса выбранной детали.
    /// Используется, чтобы панорамирование камеры не двигало саму деталь.
    /// </summary>
    public Transform focusTarget;

    /// <summary>
    /// Если включено, камера фокусируется на отдельной точке FocusTarget, а не на Transform детали.
    /// </summary>
    public bool useFocusTarget = true;

    /// <summary>
    /// Признак активного разнесенного состояния модели.
    /// </summary>
    public bool IsDecomposed { get; private set; }

    /// <summary>
    /// Признак выполняющейся анимации разборки или сборки.
    /// </summary>
    public bool IsAnimating { get; private set; }

    /// <summary>
    /// Текущая выбранная деталь в режиме декомпозиции.
    /// </summary>
    public ExplodablePart SelectedPart { get; private set; }

    /// <summary>
    /// Событие изменения состояния декомпозиции: true - модель разнесена, false - собрана.
    /// </summary>
    public event Action<bool> DecompositionModeChanged;

    /// <summary>
    /// Событие изменения выбранной детали. Null означает, что выбор снят.
    /// </summary>
    public event Action<ExplodablePart> SelectionChanged;

    private Coroutine animationCoroutine;
    private float currentProgress;
    private bool initialPartTransformsCached;

    private void Awake()
    {
        CollectPartsIfNeeded();
        CacheInitialPartTransformsOnce();

        if (orbitCamera != null && defaultCameraTarget == null)
            defaultCameraTarget = orbitCamera.target;

        if (focusTarget == null && useFocusTarget)
            focusTarget = CreateRuntimeFocusTarget();
    }

    private void Start()
    {
        WarnAboutMissingColliders();
        DecompositionModeChanged?.Invoke(IsDecomposed);
        SelectionChanged?.Invoke(SelectedPart);
    }

    /// <summary>
    /// Переключает визуальную декомпозицию между разнесенным и собранным состоянием.
    /// Для режима приложения предпочтительно использовать ShutterModeController.ToggleDecompositionMode().
    /// </summary>
    public void ToggleDecomposition()
    {
        if (IsDecomposed)
            Assemble();
        else
            Explode();
    }

    /// <summary>
    /// Запускает визуальный разлет деталей по их индивидуальным смещениям.
    /// Не меняет FSM и не отправляет команды управления затвором.
    /// </summary>
    public void Explode()
    {
        CollectPartsIfNeeded();
        CachePartTransformsForNewExplosion();

        IsDecomposed = true;
        DecompositionModeChanged?.Invoke(IsDecomposed);
        StartAnimation(1f);
    }

    /// <summary>
    /// Возвращает все детали в исходные локальные положения и снимает выбор.
    /// </summary>
    public void Assemble()
    {
        ClearSelection();
        RestoreDefaultCameraTarget();

        IsDecomposed = false;
        DecompositionModeChanged?.Invoke(IsDecomposed);
        StartAnimation(0f);
    }

    /// <summary>
    /// Выбирает деталь в режиме декомпозиции, включает подсветку и фокусирует камеру.
    /// В собранном режиме выбор игнорируется.
    /// </summary>
    public void SelectPart(ExplodablePart part)
    {
        if (!IsDecomposed || part == null)
            return;

        if (SelectedPart == part)
            return;

        ClearSelection();

        SelectedPart = part;
        SelectedPart.SetHighlighted(true);
        FocusCameraOnPart(SelectedPart);

        SelectionChanged?.Invoke(SelectedPart);
    }

    /// <summary>
    /// Снимает текущий выбор детали и выключает подсветку.
    /// </summary>
    public void ClearSelection()
    {
        if (SelectedPart != null)
            SelectedPart.SetHighlighted(false);

        SelectedPart = null;
        SelectionChanged?.Invoke(SelectedPart);
    }

    private void StartAnimation(float targetProgress)
    {
        if (!Application.isPlaying)
        {
            currentProgress = targetProgress;
            ApplyProgressToParts(currentProgress);
            IsAnimating = false;
            animationCoroutine = null;
            return;
        }

        if (animationCoroutine != null)
            StopCoroutine(animationCoroutine);

        animationCoroutine = StartCoroutine(AnimateParts(targetProgress));
    }

    private IEnumerator AnimateParts(float targetProgress)
    {
        IsAnimating = true;

        float startProgress = currentProgress;
        float progressDistance = Mathf.Abs(targetProgress - startProgress);
        float duration = Mathf.Max(0.05f, animationDuration * progressDistance);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float normalizedTime = Mathf.Clamp01(elapsed / duration);
            float easedTime = animationCurve != null
                ? animationCurve.Evaluate(normalizedTime)
                : Mathf.SmoothStep(0f, 1f, normalizedTime);

            currentProgress = Mathf.Lerp(startProgress, targetProgress, easedTime);
            ApplyProgressToParts(currentProgress);

            yield return null;
        }

        currentProgress = targetProgress;
        ApplyProgressToParts(currentProgress);

        IsAnimating = false;
        animationCoroutine = null;
    }

    private void ApplyProgressToParts(float progress)
    {
        foreach (ExplodablePart part in parts)
        {
            if (part != null)
                part.SetExplodedProgress(progress);
        }

        if (SelectedPart != null && useFocusTarget && focusTarget != null)
            focusTarget.position = SelectedPart.GetFocusPoint();
    }

    private void FocusCameraOnPart(ExplodablePart part)
    {
        if (orbitCamera == null || part == null)
            return;

        if (useFocusTarget)
        {
            if (focusTarget == null)
                focusTarget = CreateRuntimeFocusTarget();

            focusTarget.position = part.GetFocusPoint();
            orbitCamera.target = focusTarget;
        }
        else
        {
            orbitCamera.target = part.transform;
        }
    }

    private void RestoreDefaultCameraTarget()
    {
        if (orbitCamera != null && defaultCameraTarget != null)
            orbitCamera.target = defaultCameraTarget;
    }

    private Transform CreateRuntimeFocusTarget()
    {
        GameObject targetObject = new GameObject("DecompositionFocusTarget");
        targetObject.transform.SetParent(transform);
        targetObject.transform.position = transform.position;
        return targetObject.transform;
    }

    private void CollectPartsIfNeeded()
    {
        if (!autoCollectPartsFromChildren || parts.Count > 0)
            return;

        parts.AddRange(GetComponentsInChildren<ExplodablePart>(true));
    }

    private void CacheInitialPartTransformsOnce()
    {
        if (initialPartTransformsCached)
            return;

        foreach (ExplodablePart part in parts)
        {
            if (part != null)
                part.CacheInitialTransform();
        }

        initialPartTransformsCached = parts.Count > 0;
    }

    private void CachePartTransformsForNewExplosion()
    {
        if (IsAnimating || currentProgress > 0.001f)
        {
            CacheInitialPartTransformsOnce();
            return;
        }

        foreach (ExplodablePart part in parts)
        {
            if (part != null)
                part.CacheInitialTransform();
        }

        initialPartTransformsCached = parts.Count > 0;
    }

    private void WarnAboutMissingColliders()
    {
        if (!warnAboutMissingColliders)
            return;

        foreach (ExplodablePart part in parts)
        {
            if (part != null && !part.HasCollider)
                Debug.LogWarning($"Для выбора детали '{part.name}' нужен Collider на ней или на дочернем объекте.", part);
        }
    }
}
