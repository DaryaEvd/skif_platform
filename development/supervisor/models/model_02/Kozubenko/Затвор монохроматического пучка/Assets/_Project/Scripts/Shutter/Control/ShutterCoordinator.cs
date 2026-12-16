using UnityEngine;

/// <summary>
/// Центральный обработчик сигнального pipeline затвора.
/// Связывает UI и демонстрационный источник сигналов с FSM, визуальным исполнителем и телеметрией.
/// </summary>
/// <remarks>
/// Поток данных: UI -> StubShutterSignalSource -> ShutterCoordinator -> ShutterStateMachine/BladeController
/// -> ShutterSignals -> UI. Команды исполняются только в Control Mode; в Decomposition Mode они очищаются
/// и не меняют состояние оборудования.
/// </remarks>
public class ShutterCoordinator : MonoBehaviour
{
    [Header("Ссылки")]
    /// <summary>
    /// Источник команд и контейнер текущих сигналов.
    /// </summary>
    public StubShutterSignalSource signalSource;

    /// <summary>
    /// Предметная FSM затвора.
    /// </summary>
    public ShutterStateMachine stateMachine;

    /// <summary>
    /// Визуально-исполнительный компонент подвижной шторки.
    /// </summary>
    public BladeController bladeController;

    /// <summary>
    /// Демонстрационный журнал событий.
    /// </summary>
    public ShutterEventLog eventLog;

    /// <summary>
    /// Контроллер режимов просмотра, разделяющий управление и декомпозицию.
    /// </summary>
    public ShutterModeController modeController;

    [Header("Заглушки параметров")]
    /// <summary>
    /// Демонстрационная температура в штатном режиме.
    /// </summary>
    public float normalTemperature = 25f;

    /// <summary>
    /// Демонстрационная температура при аварии.
    /// </summary>
    public float faultTemperature = 60f;

    /// <summary>
    /// Демонстрационное давление в штатном режиме.
    /// </summary>
    public float normalPressure = 6f;

    /// <summary>
    /// Демонстрационное давление при блокировке.
    /// </summary>
    public float blockedPressure = 0f;

    /// <summary>
    /// Демонстрационный признак вакуума в штатном режиме.
    /// </summary>
    public bool vacuumOkNormal = true;

    /// <summary>
    /// Демонстрационный признак вакуума при аварии.
    /// </summary>
    public bool vacuumOkInFault = false;

    private void Awake()
    {
        if (modeController == null)
            modeController = FindFirstObjectByType<ShutterModeController>();
    }

    /// <summary>
    /// Обрабатывает одноразовые команды, запускает переходы FSM и публикует телеметрию.
    /// </summary>
    private void Update()
    {
        if (signalSource == null || stateMachine == null || bladeController == null)
            return;

        ShutterSignals s = signalSource.signals;

        if (s == null)
            return;

        if (modeController != null && modeController.CurrentMode != ShutterViewMode.Control)
        {
            s.ClearCommands();
            PublishSignals(s);
            return;
        }

        // Аварийные и служебные команды имеют приоритет над командами движения.
        if (s.cmdFault)
        {
            stateMachine.TriggerFault();
            bladeController.StopMotion();

            if (eventLog != null)
                eventLog.Add("Fault triggered");
        }

        if (s.cmdToggleBlock)
        {
            bool willBlock = !stateMachine.isBlocked;
            stateMachine.ToggleBlock();

            if (willBlock)
                bladeController.StopMotion();

            if (eventLog != null)
                eventLog.Add(willBlock ? "Block enabled" : "Block disabled");
        }

        if (s.cmdReset)
        {
            stateMachine.ResetState();

            if (eventLog != null)
                eventLog.Add("Reset executed");
        }

        // Одновременные Open/Close считаются конфликтом команд демонстрационного источника.
        if (s.cmdOpen && s.cmdClose)
        {
            if (eventLog != null)
                eventLog.Add("Conflict: Open and Close requested simultaneously");
        }
        else
        {
            if (s.cmdOpen)
            {
                if (eventLog != null)
                    eventLog.Add("Open request received");

                bladeController.Open();
            }

            if (s.cmdClose)
            {
                if (eventLog != null)
                    eventLog.Add("Close request received");

                bladeController.Close();
            }
        }

        PublishSignals(s);
        s.ClearCommands();
    }

    /// <summary>
    /// Публикует актуальное состояние FSM, движения и демонстрационной телеметрии в <see cref="ShutterSignals"/>.
    /// Метод не исполняет команды и не меняет режим работы затвора.
    /// </summary>
    /// <param name="s">Контейнер сигналов, который читает UI и потенциальный внешний адаптер.</param>
    private void PublishSignals(ShutterSignals s)
    {
        if (s == null || stateMachine == null || bladeController == null)
            return;

        s.opened = stateMachine.currentState == ShutterState.Opened;
        s.closed = stateMachine.currentState == ShutterState.Closed;
        s.moving = bladeController.IsMoving;
        s.blocked = stateMachine.isBlocked;
        s.fault = stateMachine.hasFault;

        s.temperature = s.fault ? faultTemperature : normalTemperature;
        s.pressure = s.blocked ? blockedPressure : normalPressure;
        s.vacuumOk = s.fault ? vacuumOkInFault : vacuumOkNormal;
    }
}
