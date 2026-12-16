using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// UI-панель состояния затвора.
/// Отображает состояние FSM, датчики, демонстрационную телеметрию и журнал событий.
/// </summary>
/// <remarks>
/// Компонент только читает ShutterStateMachine, StubShutterSignalSource и ShutterEventLog.
/// Он не принимает предметных решений и не должен напрямую менять состояние затвора.
/// </remarks>
public class ShutterStatusPanelUI : MonoBehaviour
{
    [Header("Links")]
    /// <summary>
    /// Формальная модель состояния затвора.
    /// </summary>
    public ShutterStateMachine stateMachine;

    /// <summary>
    /// Источник опубликованных сигналов и телеметрии.
    /// </summary>
    public StubShutterSignalSource signalSource;

    /// <summary>
    /// Демонстрационный журнал событий управления.
    /// </summary>
    public ShutterEventLog eventLog;

    [Header("Status texts")]
    /// <summary>
    /// Текст текущего состояния FSM.
    /// </summary>
    public TMP_Text stateText;

    /// <summary>
    /// Текст состояния датчика открытого положения.
    /// </summary>
    public TMP_Text openSensorText;

    /// <summary>
    /// Текст состояния датчика закрытого положения.
    /// </summary>
    public TMP_Text closedSensorText;

    /// <summary>
    /// Текст признака блокировки.
    /// </summary>
    public TMP_Text blockedText;

    /// <summary>
    /// Текст признака аварии.
    /// </summary>
    public TMP_Text faultText;

    /// <summary>
    /// Текст признака движения.
    /// </summary>
    public TMP_Text movingText;

    /// <summary>
    /// Текст демонстрационного состояния вакуума.
    /// </summary>
    public TMP_Text vacuumText;

    /// <summary>
    /// Текст демонстрационной температуры.
    /// </summary>
    public TMP_Text temperatureText;

    /// <summary>
    /// Текст демонстрационного давления.
    /// </summary>
    public TMP_Text pressureText;

    /// <summary>
    /// Текстовое поле журнала событий.
    /// </summary>
    public TMP_Text eventLogText;

    [Header("Control button texts")]
    /// <summary>
    /// Текст кнопки блокировки, меняющийся между Block и Unblock.
    /// </summary>
    public TMP_Text blockButtonText;

    [Header("Buttons")]
    /// <summary>
    /// Кнопка открытия, интерактивность которой отражает состояние FSM.
    /// </summary>
    public Button openButton;

    /// <summary>
    /// Кнопка закрытия, интерактивность которой отражает состояние FSM.
    /// </summary>
    public Button closeButton;

    /// <summary>
    /// Кнопка сброса, доступная при Fault или Blocked.
    /// </summary>
    public Button resetButton;

    /// <summary>
    /// Обновляет визуальное представление статуса и телеметрии.
    /// Метод не исполняет команды управления.
    /// </summary>
    private void Update()
    {
        if (stateMachine == null) return;

        if (stateText != null)
        {
            stateText.text = $"State: {stateMachine.currentState}";

            switch (stateMachine.currentState)
            {
                case ShutterState.Opened:
                    stateText.color = new Color(0.2f, 0.65f, 0.25f);
                    break;

                case ShutterState.Closed:
                    stateText.color = new Color(0.2f, 0.4f, 0.8f);
                    break;

                case ShutterState.Opening:
                case ShutterState.Closing:
                    stateText.color = new Color(0.95f, 0.6f, 0.15f);
                    break;

                case ShutterState.Blocked:
                    stateText.color = new Color(0.9f, 0.75f, 0.1f);
                    break;

                case ShutterState.Fault:
                    stateText.color = new Color(0.85f, 0.2f, 0.2f);
                    break;
            }
        }

        if (openButton != null)
            openButton.interactable = stateMachine.CanPressOpenButton;

        if (closeButton != null)
            closeButton.interactable = stateMachine.CanPressCloseButton;

        if (openSensorText != null)
            openSensorText.text = $"Open sensor: {(stateMachine.openSensor ? "ON" : "OFF")}";

        if (closedSensorText != null)
            closedSensorText.text = $"Closed sensor: {(stateMachine.closedSensor ? "ON" : "OFF")}";

        if (blockedText != null)
            blockedText.text = $"Blocked: {(stateMachine.isBlocked ? "YES" : "NO")}";

        if (faultText != null)
            faultText.text = $"Fault: {(stateMachine.hasFault ? "YES" : "NO")}";

        if (blockButtonText != null)
            blockButtonText.text = stateMachine.isBlocked ? "Unblock" : "Block";

        if (resetButton != null)
            resetButton.interactable = stateMachine.HasResetCondition;

        if (signalSource != null)
        {
            if (movingText != null)
                movingText.text = $"Moving: {(signalSource.signals.moving ? "YES" : "NO")}";

            if (vacuumText != null)
            {
                vacuumText.text = $"Vacuum: {(signalSource.signals.vacuumOk ? "OK" : "FAIL")}";
                vacuumText.color = signalSource.signals.vacuumOk
                    ? new Color(0.2f, 0.65f, 0.25f)
                    : new Color(0.85f, 0.2f, 0.2f);
            }

            if (temperatureText != null)
                temperatureText.text = $"Temperature: {signalSource.signals.temperature:F1} В°C";

            if (pressureText != null)
                pressureText.text = $"Pressure: {signalSource.signals.pressure:F1} bar";
        }

        if (eventLog != null && eventLogText != null)
            eventLogText.text = eventLog.GetText();
    }
}
