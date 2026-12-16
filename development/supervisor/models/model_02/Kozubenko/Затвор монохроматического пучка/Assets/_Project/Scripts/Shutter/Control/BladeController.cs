using UnityEngine;

/// <summary>
/// Визуально-исполнительный компонент затвора.
/// Перемещает подвижный элемент модели между точками Closed и Opened,
/// сверяясь с <see cref="ShutterStateMachine"/> перед запуском движения.
/// </summary>
/// <remarks>
/// Компонент не является источником предметных решений: допустимость открытия и закрытия
/// задает FSM. Этот класс отвечает за отображение движения в 3D-сцене цифрового двойника.
/// TODO: Вынести параметры движения в ScriptableObject или metadata asset оборудования.
/// </remarks>
public class BladeController : MonoBehaviour
{
    [Header("What to move")]
    /// <summary>
    /// Transform подвижной шторки, диска или другого исполнительного элемента модели.
    /// </summary>
    public Transform blade;

    /// <summary>
    /// Точка закрытого положения. При старте прототипа шторка устанавливается сюда.
    /// </summary>
    public Transform closedPoint;

    /// <summary>
    /// Точка открытого положения.
    /// </summary>
    public Transform openPoint;

    [Header("State machine")]
    /// <summary>
    /// Формальная модель состояний, определяющая допустимость переходов.
    /// </summary>
    public ShutterStateMachine stateMachine;

    /// <summary>
    /// Демонстрационный журнал событий управления.
    /// </summary>
    public ShutterEventLog eventLog;

    [Header("Motion")]
    /// <summary>
    /// Базовое время перемещения между закрытым и открытым положением, секунды.
    /// </summary>
    public float moveTime = 1.0f;

    /// <summary>
    /// Демонстрационный множитель скорости движения.
    /// </summary>
    public float speedMultiplier = 1.0f;

    /// <summary>
    /// Нормализованное положение подвижного элемента: 0 соответствует Closed, 1 соответствует Opened.
    /// Используется визуализацией и расчетом видимой части пучка.
    /// </summary>
    public float Openness01 { get; private set; }

    /// <summary>
    /// Внешний признак активного визуального движения шторки.
    /// </summary>
    public bool IsMoving => moving;

    private bool moving;
    private float t;
    private Vector3 fromPos;
    private Vector3 toPos;
    private bool targetIsOpen;

    private void Start()
    {
        if (blade == null || closedPoint == null || openPoint == null)
            return;

        // В прототипе стартовая конфигурация затвора считается закрытой.
        blade.position = closedPoint.position;

        if (stateMachine != null)
            stateMachine.SetClosed();

        if (eventLog != null)
            eventLog.Add("System started in Closed state");

        UpdateOpenness();
    }

    private void Update()
    {
        if (stateMachine != null && (stateMachine.hasFault || stateMachine.isBlocked))
        {
            moving = false;
        }

        if (moving)
        {
            t += (Time.deltaTime * speedMultiplier) / Mathf.Max(0.001f, moveTime);
            float k = Mathf.Clamp01(t);

            blade.position = Vector3.Lerp(fromPos, toPos, k);

            if (k >= 1f)
            {
                moving = false;

                if (stateMachine != null)
                {
                    if (targetIsOpen) stateMachine.SetOpened();
                    else stateMachine.SetClosed();
                }

                if (eventLog != null)
                {
                    if (targetIsOpen)
                        eventLog.Add("Reached Opened state");
                    else
                        eventLog.Add("Reached Closed state");
                }
            }
        }

        UpdateOpenness();
    }

    /// <summary>
    /// Запрашивает визуальное открытие затвора.
    /// Команда будет выполнена только если FSM разрешит переход в Opening.
    /// </summary>
    public void Open()
    {
        if (blade == null || openPoint == null) return;

        if (stateMachine != null)
        {
            if (stateMachine.currentState == ShutterState.Opening ||
                stateMachine.currentState == ShutterState.Opened)
                return;

            stateMachine.CommandOpen();

            if (stateMachine.currentState != ShutterState.Opening)
                return;
        }

        if (eventLog != null)
            eventLog.Add("Open command accepted");

        StartMove(openPoint.position, true);
    }

    /// <summary>
    /// Запрашивает визуальное закрытие затвора.
    /// Команда будет выполнена только если FSM разрешит переход в Closing.
    /// </summary>
    public void Close()
    {
        if (blade == null || closedPoint == null) return;

        if (stateMachine != null)
        {
            if (stateMachine.currentState == ShutterState.Closing ||
                stateMachine.currentState == ShutterState.Closed)
                return;

            stateMachine.CommandClose();

            if (stateMachine.currentState != ShutterState.Closing)
                return;
        }

        if (eventLog != null)
            eventLog.Add("Close command accepted");

        StartMove(closedPoint.position, false);
    }

    /// <summary>
    /// Переключает демонстрационную скорость движения между x1 и x2.
    /// Может быть привязан к UI-кнопке без изменения логики FSM.
    /// </summary>
    public void ToggleX2()
    {
        speedMultiplier = (Mathf.Abs(speedMultiplier - 1f) < 0.01f) ? 2f : 1f;
    }

    private void StartMove(Vector3 target, bool isOpenTarget)
    {
        if (blade == null) return;

        if (moving && toPos == target)
            return;

        moving = true;
        t = 0f;
        fromPos = blade.position;
        toPos = target;
        targetIsOpen = isOpenTarget;
    }

    private void UpdateOpenness()
    {
        if (blade == null || closedPoint == null || openPoint == null)
        {
            Openness01 = 0f;
            return;
        }

        Vector3 a = closedPoint.position;
        Vector3 b = openPoint.position;
        Vector3 ab = b - a;

        float abLen2 = ab.sqrMagnitude;
        if (abLen2 < 1e-9f)
        {
            Openness01 = 0f;
            return;
        }

        float proj = Vector3.Dot(blade.position - a, ab) / abLen2;
        Openness01 = Mathf.Clamp01(proj);
    }

    /// <summary>
    /// Немедленно останавливает визуальное движение.
    /// Используется при аварии, блокировке и других сценариях, где команды движения должны быть прерваны.
    /// </summary>
    public void StopMotion()
    {
        moving = false;
    }

    /// <summary>
    /// Синхронизирует визуальное положение подвижного элемента с текущим состоянием FSM и датчиков.
    /// Используется после выхода из режима декомпозиции, когда Transform мог быть изменен сборкой модели.
    /// </summary>
    public void SyncVisualWithState()
    {
        if (blade == null || closedPoint == null || openPoint == null)
            return;

        if (stateMachine == null)
        {
            UpdateOpenness();
            return;
        }

        bool shouldBeClosed =
            stateMachine.currentState == ShutterState.Closed ||
            (!stateMachine.openSensor && stateMachine.closedSensor);

        bool shouldBeOpened =
            stateMachine.currentState == ShutterState.Opened ||
            (stateMachine.openSensor && !stateMachine.closedSensor);

        if (shouldBeClosed)
        {
            moving = false;
            blade.position = closedPoint.position;
        }
        else if (shouldBeOpened)
        {
            moving = false;
            blade.position = openPoint.position;
        }

        UpdateOpenness();
    }
}
