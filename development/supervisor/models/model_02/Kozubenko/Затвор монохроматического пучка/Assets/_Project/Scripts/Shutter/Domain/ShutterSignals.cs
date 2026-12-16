using System;

/// <summary>
/// Транспортная структура сигналов затвора.
/// Используется как простой слой обмена между UI, демонстрационным источником команд,
/// координатором и панелью состояния цифрового двойника.
/// </summary>
/// <remarks>
/// Поля <c>cmd*</c> являются одноразовыми командами и должны очищаться после обработки.
/// Поля телеметрии описывают последнее опубликованное состояние оборудования и не очищаются
/// методом <see cref="ClearCommands"/>.
/// </remarks>
[Serializable]
public class ShutterSignals
{
    /// <summary>
    /// Одноразовая команда на открытие затвора.
    /// </summary>
    public bool cmdOpen;

    /// <summary>
    /// Одноразовая команда на закрытие затвора.
    /// </summary>
    public bool cmdClose;

    /// <summary>
    /// Одноразовая команда сброса аварии и блокировки.
    /// </summary>
    public bool cmdReset;

    /// <summary>
    /// Одноразовая команда переключения штатной блокировки.
    /// </summary>
    public bool cmdToggleBlock;

    /// <summary>
    /// Одноразовая команда имитации аварийного состояния.
    /// </summary>
    public bool cmdFault;

    /// <summary>
    /// Телеметрический признак открытого положения.
    /// </summary>
    public bool opened;

    /// <summary>
    /// Телеметрический признак закрытого положения.
    /// </summary>
    public bool closed;

    /// <summary>
    /// Телеметрический признак движения подвижного элемента.
    /// </summary>
    public bool moving;

    /// <summary>
    /// Телеметрический признак активной блокировки.
    /// </summary>
    public bool blocked;

    /// <summary>
    /// Телеметрический признак аварийного состояния.
    /// </summary>
    public bool fault;

    /// <summary>
    /// Демонстрационный признак допустимого состояния вакуума.
    /// </summary>
    public bool vacuumOk = true;

    /// <summary>
    /// Демонстрационная температура узла, градусы Цельсия.
    /// </summary>
    public float temperature = 25f;

    /// <summary>
    /// Демонстрационное давление пневмосистемы, bar.
    /// </summary>
    public float pressure = 6f;

    /// <summary>
    /// Сбрасывает только одноразовые команды пользовательского или внешнего управления.
    /// Телеметрия не изменяется, чтобы UI и внешние адаптеры продолжали видеть
    /// последнее опубликованное состояние затвора.
    /// </summary>
    public void ClearCommands()
    {
        cmdOpen = false;
        cmdClose = false;
        cmdReset = false;
        cmdToggleBlock = false;
        cmdFault = false;
    }
}
