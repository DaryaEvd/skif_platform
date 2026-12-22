using UnityEngine;

/// <summary>
/// Демонстрационный источник команд и сигналов затвора.
/// Имитирует будущий внешний адаптер обмена данными общего цифрового двойника.
/// </summary>
/// <remarks>
/// UI должен обращаться к этому компоненту, а не напрямую к FSM или BladeController.
/// В дальнейшем заглушку можно заменить реальным SignalAdapter без изменения доменной логики.
/// TODO: Заменить демонстрационный источник сигналов на внешний адаптер.
/// </remarks>
public class StubShutterSignalSource : MonoBehaviour
{
    [Header("Сигналы-заглушки")]
    /// <summary>
    /// Контейнер одноразовых команд, состояний и демонстрационной телеметрии затвора.
    /// </summary>
    public ShutterSignals signals = new ShutterSignals();

    /// <summary>
    /// Запрашивает открытие затвора через сигнальный слой.
    /// Команда будет обработана координатором только в Control Mode.
    /// </summary>
    public void RequestOpen()
    {
        signals.cmdOpen = true;
    }

    /// <summary>
    /// Запрашивает закрытие затвора через сигнальный слой.
    /// Команда будет обработана координатором только в Control Mode.
    /// </summary>
    public void RequestClose()
    {
        signals.cmdClose = true;
    }

    /// <summary>
    /// Запрашивает сброс аварии и блокировки.
    /// </summary>
    public void RequestReset()
    {
        signals.cmdReset = true;
    }

    /// <summary>
    /// Запрашивает переключение штатной блокировки.
    /// </summary>
    public void RequestToggleBlock()
    {
        signals.cmdToggleBlock = true;
    }

    /// <summary>
    /// Запрашивает имитацию аварийного состояния.
    /// </summary>
    public void RequestFault()
    {
        signals.cmdFault = true;
    }
}
