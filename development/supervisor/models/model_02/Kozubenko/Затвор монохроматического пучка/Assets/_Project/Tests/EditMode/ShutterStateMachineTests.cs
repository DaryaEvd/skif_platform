using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

// EditMode-набор проверяет предметную FSM без запуска реальной сцены и визуального движения.
public class ShutterStateMachineTests
{
    private GameObject gameObject;
    private ShutterStateMachine stateMachine;

    [SetUp]
    public void SetUp()
    {
        gameObject = new GameObject("StateMachineTest");
        stateMachine = gameObject.AddComponent<ShutterStateMachine>();
    }

    [TearDown]
    public void TearDown()
    {
        if (gameObject != null)
            Object.DestroyImmediate(gameObject);
    }

    [Test]
    public void InitialState_IsClosed()
    {
        Assert.AreEqual(ShutterState.Closed, stateMachine.currentState);
    }

    [Test]
    public void CanOpen_OnlyFromClosedWithoutBlockAndFault()
    {
        stateMachine.currentState = ShutterState.Closed;
        Assert.IsTrue(stateMachine.CanOpen());

        stateMachine.currentState = ShutterState.Opened;
        Assert.IsFalse(stateMachine.CanOpen());

        stateMachine.currentState = ShutterState.Closed;
        stateMachine.isBlocked = true;
        Assert.IsFalse(stateMachine.CanOpen());

        stateMachine.isBlocked = false;
        stateMachine.hasFault = true;
        Assert.IsFalse(stateMachine.CanOpen());
    }

    [Test]
    public void CanClose_OnlyFromOpenedWithoutBlockAndFault()
    {
        stateMachine.currentState = ShutterState.Opened;
        Assert.IsTrue(stateMachine.CanClose());

        stateMachine.currentState = ShutterState.Closed;
        Assert.IsFalse(stateMachine.CanClose());

        stateMachine.currentState = ShutterState.Opened;
        stateMachine.isBlocked = true;
        Assert.IsFalse(stateMachine.CanClose());

        stateMachine.isBlocked = false;
        stateMachine.hasFault = true;
        Assert.IsFalse(stateMachine.CanClose());
    }

    [Test]
    public void CommandOpen_ChangesClosedToOpening()
    {
        stateMachine.currentState = ShutterState.Closed;

        stateMachine.CommandOpen();

        Assert.AreEqual(ShutterState.Opening, stateMachine.currentState);
    }

    [Test]
    public void CommandClose_ChangesOpenedToClosing()
    {
        stateMachine.currentState = ShutterState.Opened;

        stateMachine.CommandClose();

        Assert.AreEqual(ShutterState.Closing, stateMachine.currentState);
    }

    [Test]
    public void SetOpened_UpdatesStateAndSensors()
    {
        stateMachine.SetOpened();

        Assert.AreEqual(ShutterState.Opened, stateMachine.currentState);
        Assert.IsTrue(stateMachine.openSensor);
        Assert.IsFalse(stateMachine.closedSensor);
    }

    [Test]
    public void SetClosed_UpdatesStateAndSensors()
    {
        stateMachine.SetClosed();

        Assert.AreEqual(ShutterState.Closed, stateMachine.currentState);
        Assert.IsFalse(stateMachine.openSensor);
        Assert.IsTrue(stateMachine.closedSensor);
    }

    [Test]
    public void ToggleBlock_ChangesStateToBlockedAndBlocksMotionCommands()
    {
        stateMachine.ToggleBlock();

        Assert.IsTrue(stateMachine.isBlocked);
        Assert.AreEqual(ShutterState.Blocked, stateMachine.currentState);
        Assert.IsFalse(stateMachine.CanOpen());
        Assert.IsFalse(stateMachine.CanClose());
    }

    [Test]
    public void TriggerFault_ChangesStateToFault()
    {
        stateMachine.TriggerFault();

        Assert.IsTrue(stateMachine.hasFault);
        Assert.AreEqual(ShutterState.Fault, stateMachine.currentState);
    }

    [Test]
    public void Fault_HasPriorityOverBlocked()
    {
        stateMachine.ToggleBlock();
        stateMachine.TriggerFault();
        stateMachine.ToggleBlock();

        Assert.IsTrue(stateMachine.hasFault);
        Assert.AreEqual(ShutterState.Fault, stateMachine.currentState);
    }

    [Test]
    public void ResetState_ClearsFaultAndBlockAndRestoresStateFromOpenSensor()
    {
        stateMachine.openSensor = true;
        stateMachine.closedSensor = false;
        stateMachine.SetBlocked(true);
        stateMachine.TriggerFault();

        stateMachine.ResetState();

        Assert.IsFalse(stateMachine.hasFault);
        Assert.IsFalse(stateMachine.isBlocked);
        Assert.AreEqual(ShutterState.Opened, stateMachine.currentState);
    }

    [Test]
    public void ResetState_RestoresClosedWhenClosedSensorIsActive()
    {
        stateMachine.openSensor = false;
        stateMachine.closedSensor = true;
        stateMachine.TriggerFault();

        stateMachine.ResetState();

        Assert.AreEqual(ShutterState.Closed, stateMachine.currentState);
    }

    [Test]
    public void HasResetCondition_IsTrueForFaultOrBlocked()
    {
        Assert.IsFalse(stateMachine.HasResetCondition);

        stateMachine.ToggleBlock();
        Assert.IsTrue(stateMachine.HasResetCondition);

        stateMachine.ResetState();
        stateMachine.TriggerFault();
        Assert.IsTrue(stateMachine.HasResetCondition);
    }
}
