using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Центральный контроллер режимов просмотра цифрового двойника затвора.
/// Разделяет Control Mode и Decomposition Mode, управляя панелями UI, кнопками и выбором деталей.
/// </summary>
/// <remarks>
/// Этот компонент не реализует FSM и не перемещает шторку. Его задача - не допустить пересечения
/// пользовательского управления затвором и режима просмотра конструкции.
/// </remarks>
public class ShutterModeController : MonoBehaviour
{
    [Header("Режим")]
    /// <summary>
    /// Режим, который применяется при старте сцены.
    /// </summary>
    public ShutterViewMode initialMode = ShutterViewMode.Control;

    /// <summary>
    /// Объекты сцены.
    /// </summary>
    [Header("Scene objects")]
    public GameObject beamRoot;

    /// <summary>
    /// Визуальный исполнитель диска/шторки, который синхронизируется после сборки декомпозиции.
    /// </summary>
    public BladeController bladeController;

    [Header("UI панели")]
    /// <summary>
    /// Корневой объект группы кнопок Open/Close/Block/Fault/Reset.
    /// </summary>
    public GameObject controlButtonsRoot;

    /// <summary>
    /// Панель текущего состояния и телеметрии затвора.
    /// </summary>
    public GameObject statusPanel;

    /// <summary>
    /// Панель демонстрационного журнала событий управления.
    /// </summary>
    public GameObject eventLogPanel;

    /// <summary>
    /// Панель информации о выбранной детали в режиме декомпозиции.
    /// </summary>
    public GameObject partInfoPanel;

    [Header("Кнопки управления затвором")]
    /// <summary>
    /// Кнопка команды открытия.
    /// </summary>
    public Button openButton;

    /// <summary>
    /// Кнопка команды закрытия.
    /// </summary>
    public Button closeButton;

    /// <summary>
    /// Кнопка переключения блокировки.
    /// </summary>
    public Button blockButton;

    /// <summary>
    /// Кнопка имитации аварии.
    /// </summary>
    public Button faultButton;

    /// <summary>
    /// Кнопка сброса аварии и блокировки.
    /// </summary>
    public Button resetButton;

    [Header("Декомпозиция")]
    /// <summary>
    /// Контроллер визуальной декомпозиции конструкции.
    /// </summary>
    public ShutterDecompositionController decompositionController;

    /// <summary>
    /// Компонент выбора деталей Raycast-ом.
    /// </summary>
    public ShutterPartSelector partSelector;

    /// <summary>
    /// UI-представление выбранной детали и кнопки декомпозиции.
    /// </summary>
    public ShutterDecompositionUI decompositionUI;

    [Header("Сигналы")]
    /// <summary>
    /// Источник команд, в котором очищаются одноразовые команды при смене режима.
    /// </summary>
    public StubShutterSignalSource signalSource;

    [Header("Поведение UI")]
    /// <summary>
    /// Если включено, панели статуса и журнала скрываются в Decomposition Mode.
    /// </summary>
    public bool hideControlPanelsInDecomposition = true;

    /// <summary>
    /// Если включено, корень кнопок управления скрывается в Decomposition Mode.
    /// Кнопки также принудительно переводятся в interactable = false.
    /// </summary>
    public bool hideControlButtonsInDecomposition = true;

    /// <summary>
    /// Если включено, панель информации о детали скрывается в Control Mode.
    /// </summary>
    public bool hidePartInfoInControl = true;

    /// <summary>
    /// Текущий взаимоисключающий режим работы UI и сцены.
    /// </summary>
    public ShutterViewMode CurrentMode { get; private set; }

    /// <summary>
    /// Событие смены режима просмотра.
    /// Используется UI-компонентами для обновления надписей и видимости панелей.
    /// </summary>
    public event Action<ShutterViewMode> ModeChanged;

    private Coroutine syncBladeCoroutine;

    private void Awake()
    {
        // Fallback нужен только для прототипа. В готовой сцене ссылки лучше назначать в Inspector.
        if (decompositionController == null)
            decompositionController = FindFirstObjectByType<ShutterDecompositionController>();

        if (partSelector == null)
            partSelector = FindFirstObjectByType<ShutterPartSelector>();

        if (decompositionUI == null)
            decompositionUI = FindFirstObjectByType<ShutterDecompositionUI>();

        if (signalSource == null)
            signalSource = FindFirstObjectByType<StubShutterSignalSource>();

        if (bladeController == null)
            bladeController = FindFirstObjectByType<BladeController>();
    }

    private void Start()
    {
        SetMode(initialMode, true);
    }

    private void LateUpdate()
    {
        // ShutterStatusPanelUI может обновлять interactable каждый кадр.
        // Поэтому в Decomposition Mode удерживаем кнопки управления выключенными.
        if (CurrentMode == ShutterViewMode.Decomposition)
            SetControlButtonsInteractable(false);
    }

    /// <summary>
    /// Переключает приложение в режим управления затвором.
    /// В этом режиме доступны команды управления, статус и журнал событий.
    /// </summary>
    public void SetControlMode()
    {
        SetMode(ShutterViewMode.Control, false);
    }

    /// <summary>
    /// Переключает приложение в режим декомпозиции конструкции.
    /// В этом режиме команды управления затвором отключаются и очищаются.
    /// </summary>
    public void SetDecompositionMode()
    {
        SetMode(ShutterViewMode.Decomposition, false);
    }

    /// <summary>
    /// Переключает Control Mode и Decomposition Mode.
    /// Метод предназначен для привязки к кнопке UI.
    /// </summary>
    public void ToggleDecompositionMode()
    {
        if (CurrentMode == ShutterViewMode.Decomposition)
            SetControlMode();
        else
            SetDecompositionMode();
    }

    private void SetMode(ShutterViewMode mode, bool force)
    {
        if (!force && CurrentMode == mode)
            return;

        CurrentMode = mode;

        if (CurrentMode == ShutterViewMode.Control)
            ApplyControlMode();
        else
            ApplyDecompositionMode();

        ModeChanged?.Invoke(CurrentMode);
    }

    /// <summary>
    /// Применяет видимость UI и состояние интерактивности для режима управления.
    /// При входе в этот режим модель собирается, выбор детали снимается, команды очищаются.
    /// </summary>
    private void ApplyControlMode()
    {
        ClearInputCommands();

        if (partSelector != null)
            partSelector.enabled = false;

        if (decompositionController != null)
        {
            decompositionController.ClearSelection();

            if (decompositionController.IsDecomposed)
                decompositionController.Assemble();
        }

        ScheduleBladeVisualSync();

        SetActiveIfNeeded(partInfoPanel, !hidePartInfoInControl);
        SetActiveIfNeeded(statusPanel, true);
        SetActiveIfNeeded(eventLogPanel, true);
        SetActiveIfNeeded(controlButtonsRoot, true);
        SetActiveIfNeeded(beamRoot, true);
        SetControlButtonsInteractable(true);
    }

    /// <summary>
    /// Применяет видимость UI и состояние интерактивности для режима декомпозиции.
    /// Управляющие команды очищаются и становятся недоступными.
    /// </summary>
    private void ApplyDecompositionMode()
    {
        ClearInputCommands();

        if (syncBladeCoroutine != null)
        {
            StopCoroutine(syncBladeCoroutine);
            syncBladeCoroutine = null;
        }

        if (decompositionController != null)
        {
            decompositionController.ClearSelection();

            if (!decompositionController.IsDecomposed)
                decompositionController.Explode();
        }

        if (partSelector != null)
            partSelector.enabled = true;

        SetActiveIfNeeded(partInfoPanel, true);

        if (hideControlPanelsInDecomposition)
        {
            SetActiveIfNeeded(statusPanel, false);
            SetActiveIfNeeded(eventLogPanel, false);
        }

        if (hideControlButtonsInDecomposition)
            SetActiveIfNeeded(controlButtonsRoot, false);

        SetActiveIfNeeded(beamRoot, false);
        SetControlButtonsInteractable(false);
    }

    /// <summary>
    /// Очищает одноразовые команды, чтобы смена режима не исполнила старый UI-ввод.
    /// </summary>
    private void ClearInputCommands()
    {
        if (signalSource != null && signalSource.signals != null)
            signalSource.signals.ClearCommands();
    }

    /// <summary>
    /// Включает или отключает интерактивность всех кнопок управления затвором.
    /// </summary>
    private void SetControlButtonsInteractable(bool interactable)
    {
        SetButtonInteractable(openButton, interactable);
        SetButtonInteractable(closeButton, interactable);
        SetButtonInteractable(blockButton, interactable);
        SetButtonInteractable(faultButton, interactable);
        SetButtonInteractable(resetButton, interactable);
    }

    private void SetButtonInteractable(Button button, bool interactable)
    {
        if (button != null)
            button.interactable = interactable;
    }

    private void SetActiveIfNeeded(GameObject target, bool active)
    {
        if (target != null && target.activeSelf != active)
            target.SetActive(active);
    }

    /// <summary>
    /// Планирует синхронизацию визуального положения диска после завершения сборки декомпозиции.
    /// Это нужно, чтобы Transform детали соответствовал текущему состоянию FSM.
    /// </summary>
    private void ScheduleBladeVisualSync()
    {
        if (bladeController == null)
            return;

        if (!Application.isPlaying || decompositionController == null)
        {
            bladeController.SyncVisualWithState();
            return;
        }

        if (syncBladeCoroutine != null)
            StopCoroutine(syncBladeCoroutine);

        syncBladeCoroutine = StartCoroutine(SyncBladeVisualAfterAssembly());
    }

    /// <summary>
    /// Ждет окончания анимации сборки и затем возвращает диск в положение Closed или Opened по FSM.
    /// </summary>
    private IEnumerator SyncBladeVisualAfterAssembly()
    {
        while (decompositionController != null && decompositionController.IsAnimating)
            yield return null;

        if (bladeController != null)
            bladeController.SyncVisualWithState();

        syncBladeCoroutine = null;
    }
}
