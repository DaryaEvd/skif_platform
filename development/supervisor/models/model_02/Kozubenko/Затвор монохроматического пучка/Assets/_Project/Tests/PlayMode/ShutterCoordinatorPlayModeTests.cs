using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

// PlayMode-набор проверяет полный pipeline команд: источник сигналов -> координатор -> FSM/исполнитель -> телеметрия.
public class ShutterCoordinatorPlayModeTests
{
    private readonly List<GameObject> createdObjects = new List<GameObject>();

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        foreach (GameObject go in createdObjects)
        {
            if (go != null)
                Object.Destroy(go);
        }

        createdObjects.Clear();
        yield return null;
    }

    [UnityTest]
    public IEnumerator RequestOpen_IsProcessedAndCommandIsCleared()
    {
        CoordinatorSetup setup = CreateCoordinatorSetup();
        yield return null;

        setup.signalSource.RequestOpen();
        Assert.IsTrue(setup.signalSource.signals.cmdOpen);

        yield return null;

        Assert.IsFalse(setup.signalSource.signals.cmdOpen);
        Assert.AreEqual(ShutterState.Opening, setup.stateMachine.currentState);
        Assert.IsTrue(setup.signalSource.signals.moving);
    }

    [UnityTest]
    public IEnumerator RequestClose_WorksFromOpened()
    {
        CoordinatorSetup setup = CreateCoordinatorSetup();
        yield return null;

        setup.stateMachine.SetOpened();
        setup.blade.position = setup.openPoint.position;

        setup.signalSource.RequestClose();
        yield return null;

        Assert.IsFalse(setup.signalSource.signals.cmdClose);
        Assert.AreEqual(ShutterState.Closing, setup.stateMachine.currentState);
    }

    [UnityTest]
    public IEnumerator BlockFaultReset_CommandsUpdateStateAndTelemetry()
    {
        CoordinatorSetup setup = CreateCoordinatorSetup();
        yield return null;

        setup.signalSource.RequestToggleBlock();
        yield return null;

        Assert.IsFalse(setup.signalSource.signals.cmdToggleBlock);
        Assert.AreEqual(ShutterState.Blocked, setup.stateMachine.currentState);
        Assert.IsTrue(setup.signalSource.signals.blocked);
        Assert.AreEqual(setup.coordinator.blockedPressure, setup.signalSource.signals.pressure);

        setup.signalSource.RequestFault();
        yield return null;

        Assert.IsFalse(setup.signalSource.signals.cmdFault);
        Assert.AreEqual(ShutterState.Fault, setup.stateMachine.currentState);
        Assert.IsTrue(setup.signalSource.signals.fault);
        Assert.AreEqual(setup.coordinator.faultTemperature, setup.signalSource.signals.temperature);
        Assert.AreEqual(setup.coordinator.vacuumOkInFault, setup.signalSource.signals.vacuumOk);

        setup.signalSource.RequestReset();
        yield return null;

        Assert.IsFalse(setup.signalSource.signals.cmdReset);
        Assert.IsFalse(setup.stateMachine.isBlocked);
        Assert.IsFalse(setup.stateMachine.hasFault);
    }

    [UnityTest]
    public IEnumerator Signals_ArePublishedFromCurrentState()
    {
        CoordinatorSetup setup = CreateCoordinatorSetup();
        yield return null;

        setup.stateMachine.SetClosed();
        yield return null;

        Assert.IsTrue(setup.signalSource.signals.closed);
        Assert.IsFalse(setup.signalSource.signals.opened);

        setup.stateMachine.SetOpened();
        yield return null;

        Assert.IsTrue(setup.signalSource.signals.opened);
        Assert.IsFalse(setup.signalSource.signals.closed);
    }

    [UnityTest]
    public IEnumerator DecompositionMode_ClearsCommandsAndDoesNotChangeState()
    {
        CoordinatorSetup setup = CreateCoordinatorSetup();
        ShutterModeController modeController = CreateGameObject("ModeController").AddComponent<ShutterModeController>();
        modeController.initialMode = ShutterViewMode.Decomposition;
        modeController.signalSource = setup.signalSource;
        setup.coordinator.modeController = modeController;

        yield return null;

        setup.signalSource.RequestOpen();
        setup.signalSource.RequestToggleBlock();
        setup.signalSource.RequestFault();

        yield return null;

        Assert.IsFalse(setup.signalSource.signals.cmdOpen);
        Assert.IsFalse(setup.signalSource.signals.cmdToggleBlock);
        Assert.IsFalse(setup.signalSource.signals.cmdFault);
        Assert.AreEqual(ShutterState.Closed, setup.stateMachine.currentState);
        Assert.IsFalse(setup.stateMachine.isBlocked);
        Assert.IsFalse(setup.stateMachine.hasFault);
    }

    private CoordinatorSetup CreateCoordinatorSetup()
    {
        GameObject root = CreateGameObject("BladeAssembly");
        StubShutterSignalSource signalSource = root.AddComponent<StubShutterSignalSource>();
        ShutterStateMachine stateMachine = root.AddComponent<ShutterStateMachine>();
        ShutterEventLog eventLog = root.AddComponent<ShutterEventLog>();
        BladeController bladeController = root.AddComponent<BladeController>();
        ShutterCoordinator coordinator = root.AddComponent<ShutterCoordinator>();

        Transform blade = CreateGameObject("Blade").transform;
        Transform closedPoint = CreateGameObject("ClosedPoint").transform;
        Transform openPoint = CreateGameObject("OpenPoint").transform;

        closedPoint.position = Vector3.zero;
        openPoint.position = Vector3.right;
        blade.position = Vector3.zero;

        bladeController.blade = blade;
        bladeController.closedPoint = closedPoint;
        bladeController.openPoint = openPoint;
        bladeController.stateMachine = stateMachine;
        bladeController.eventLog = eventLog;
        bladeController.moveTime = 1f;

        coordinator.signalSource = signalSource;
        coordinator.stateMachine = stateMachine;
        coordinator.bladeController = bladeController;
        coordinator.eventLog = eventLog;
        coordinator.blockedPressure = 0f;
        coordinator.normalPressure = 6f;
        coordinator.faultTemperature = 60f;
        coordinator.normalTemperature = 25f;
        coordinator.vacuumOkInFault = false;

        return new CoordinatorSetup
        {
            signalSource = signalSource,
            stateMachine = stateMachine,
            bladeController = bladeController,
            coordinator = coordinator,
            blade = blade,
            closedPoint = closedPoint,
            openPoint = openPoint
        };
    }

    private GameObject CreateGameObject(string name)
    {
        GameObject go = new GameObject(name);
        createdObjects.Add(go);
        return go;
    }

    private class CoordinatorSetup
    {
        public StubShutterSignalSource signalSource;
        public ShutterStateMachine stateMachine;
        public BladeController bladeController;
        public ShutterCoordinator coordinator;
        public Transform blade;
        public Transform closedPoint;
        public Transform openPoint;
    }
}
