using NUnit.Framework;

// EditMode-набор проверяет транспортную структуру сигналов и сброс одноразовых команд.
public class ShutterSignalsTests
{
    [Test]
    public void ClearCommands_ClearsOnlyCommandFlags()
    {
        ShutterSignals signals = new ShutterSignals
        {
            cmdOpen = true,
            cmdClose = true,
            cmdReset = true,
            cmdToggleBlock = true,
            cmdFault = true,
            opened = true,
            closed = true,
            moving = true,
            blocked = true,
            fault = true,
            vacuumOk = false,
            temperature = 77.5f,
            pressure = 3.2f
        };

        signals.ClearCommands();

        Assert.IsFalse(signals.cmdOpen);
        Assert.IsFalse(signals.cmdClose);
        Assert.IsFalse(signals.cmdReset);
        Assert.IsFalse(signals.cmdToggleBlock);
        Assert.IsFalse(signals.cmdFault);

        // Телеметрия должна пережить сброс одноразовых команд.
        Assert.IsTrue(signals.opened);
        Assert.IsTrue(signals.closed);
        Assert.IsTrue(signals.moving);
        Assert.IsTrue(signals.blocked);
        Assert.IsTrue(signals.fault);
        Assert.IsFalse(signals.vacuumOk);
        Assert.AreEqual(77.5f, signals.temperature);
        Assert.AreEqual(3.2f, signals.pressure);
    }
}
