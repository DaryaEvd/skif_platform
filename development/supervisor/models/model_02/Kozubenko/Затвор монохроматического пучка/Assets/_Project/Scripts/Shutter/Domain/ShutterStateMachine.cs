using UnityEngine;

/// <summary>
/// Формальная модель состояний затвора.
/// Отвечает за допустимость переходов, состояние датчиков и приоритеты отказов.
/// Не перемещает 3D-объекты сцены: визуальное движение выполняет <see cref="BladeController"/>.
/// </summary>
/// <remarks>
/// Приоритет состояний: Fault > Blocked > рабочее состояние по датчикам.
/// Этот класс представляет предметную логику оборудования и не должен зависеть от UI.
/// </remarks>
public class ShutterStateMachine : MonoBehaviour
{
    [Header("Текущее состояние")]
    /// <summary>
    /// Текущее предметное состояние затвора.
    /// </summary>
    public ShutterState currentState = ShutterState.Closed;

    [Header("Датчики")]
    /// <summary>
    /// Состояние датчика открытого положения.
    /// </summary>
    public bool openSensor;

    /// <summary>
    /// Состояние датчика закрытого положения.
    /// </summary>
    public bool closedSensor;

    [Header("Флаги")]
    /// <summary>
    /// Признак штатной блокировки управления затвором.
    /// </summary>
    public bool isBlocked;

    /// <summary>
    /// Признак аварийного состояния.
    /// </summary>
    public bool hasFault;

    /// <summary>
    /// Показывает, что доступна команда сброса аварии или блокировки.
    /// </summary>
    public bool HasResetCondition => isBlocked || hasFault;

    /// <summary>
    /// UI-признак доступности кнопки открытия.
    /// </summary>
    public bool CanPressOpenButton =>
        !isBlocked &&
        !hasFault &&
        currentState == ShutterState.Closed;

    /// <summary>
    /// UI-признак доступности кнопки закрытия.
    /// </summary>
    public bool CanPressCloseButton =>
        !isBlocked &&
        !hasFault &&
        currentState == ShutterState.Opened;

    /// <summary>
    /// Возвращает, можно ли начать открытие затвора.
    /// Открытие разрешено только из состояния Closed без блокировки и аварии.
    /// </summary>
    public bool CanOpen()
    {
        return !isBlocked &&
               !hasFault &&
               currentState == ShutterState.Closed;
    }

    /// <summary>
    /// Возвращает, можно ли начать закрытие затвора.
    /// Закрытие разрешено только из состояния Opened без блокировки и аварии.
    /// </summary>
    public bool CanClose()
    {
        return !isBlocked &&
               !hasFault &&
               currentState == ShutterState.Opened;
    }

    /// <summary>
    /// Принимает команду открытия на уровне FSM.
    /// При допустимом переходе переводит состояние Closed -> Opening.
    /// Физическое перемещение запускается отдельно в <see cref="BladeController"/>.
    /// </summary>
    public void CommandOpen()
    {
        if (CanOpen())
            currentState = ShutterState.Opening;
    }

    /// <summary>
    /// Принимает команду закрытия на уровне FSM.
    /// При допустимом переходе переводит состояние Opened -> Closing.
    /// Физическое перемещение запускается отдельно в <see cref="BladeController"/>.
    /// </summary>
    public void CommandClose()
    {
        if (CanClose())
            currentState = ShutterState.Closing;
    }

    /// <summary>
    /// Фиксирует достижение открытого положения по виртуальному датчику.
    /// Если активны Fault или Blocked, итоговое состояние сохраняет их приоритет.
    /// </summary>
    public void SetOpened()
    {
        openSensor = true;
        closedSensor = false;

        if (hasFault)
        {
            currentState = ShutterState.Fault;
            return;
        }

        if (isBlocked)
        {
            currentState = ShutterState.Blocked;
            return;
        }

        currentState = ShutterState.Opened;
    }

    /// <summary>
    /// Фиксирует достижение закрытого положения по виртуальному датчику.
    /// Если активны Fault или Blocked, итоговое состояние сохраняет их приоритет.
    /// </summary>
    public void SetClosed()
    {
        openSensor = false;
        closedSensor = true;

        if (hasFault)
        {
            currentState = ShutterState.Fault;
            return;
        }

        if (isBlocked)
        {
            currentState = ShutterState.Blocked;
            return;
        }

        currentState = ShutterState.Closed;
    }

    /// <summary>
    /// Устанавливает или снимает штатную блокировку.
    /// Блокировка запрещает команды движения, но не должна затирать аварийное состояние.
    /// </summary>
    public void SetBlocked(bool value)
    {
        isBlocked = value;

        if (hasFault)
        {
            currentState = ShutterState.Fault;
            return;
        }

        if (isBlocked)
        {
            currentState = ShutterState.Blocked;
        }
        else
        {
            RestoreStateFromSensors();
        }
    }

    /// <summary>
    /// Устанавливает или снимает аварийное состояние.
    /// Fault имеет наивысший приоритет и блокирует рабочие переходы до сброса.
    /// </summary>
    public void SetFault(bool value)
    {
        hasFault = value;

        if (hasFault)
        {
            currentState = ShutterState.Fault;
        }
        else
        {
            RestoreStateFromSensors();
        }
    }

    /// <summary>
    /// Переключает штатную блокировку.
    /// Метод предназначен для демонстрационного UI и имитации дискретного сигнала блокировки.
    /// </summary>
    public void ToggleBlock()
    {
        SetBlocked(!isBlocked);
    }

    /// <summary>
    /// Переводит затвор в аварийное состояние.
    /// Метод используется демонстрационным UI как имитация внешнего сигнала Fault.
    /// </summary>
    public void TriggerFault()
    {
        SetFault(true);
    }

    /// <summary>
    /// Сбрасывает аварию и блокировку, затем восстанавливает состояние по датчикам положения.
    /// Используется только для управляющего режима, а не для режима декомпозиции.
    /// </summary>
    public void ResetState()
    {
        hasFault = false;
        isBlocked = false;
        RestoreStateFromSensors();
    }

    /// <summary>
    /// Восстанавливает рабочее состояние по датчикам с учетом приоритетов Fault и Blocked.
    /// При неоднозначных датчиках прототип консервативно возвращает Closed.
    /// </summary>
    private void RestoreStateFromSensors()
    {
        if (hasFault)
        {
            currentState = ShutterState.Fault;
            return;
        }

        if (isBlocked)
        {
            currentState = ShutterState.Blocked;
            return;
        }

        if (openSensor && !closedSensor)
        {
            currentState = ShutterState.Opened;
        }
        else if (!openSensor && closedSensor)
        {
            currentState = ShutterState.Closed;
        }
        else
        {
            currentState = ShutterState.Closed;
        }
    }
}
