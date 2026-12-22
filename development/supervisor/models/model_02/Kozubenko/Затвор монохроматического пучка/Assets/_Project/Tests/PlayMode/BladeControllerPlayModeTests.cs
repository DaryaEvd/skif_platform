using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

// PlayMode-набор проверяет визуальное движение шторки во времени без реальной сцены.
public class BladeControllerPlayModeTests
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
    public IEnumerator Start_PutsBladeToClosedPointAndSetsClosedState()
    {
        BladeSetup setup = CreateBladeSetup();

        yield return null;

        Assert.AreEqual(setup.closedPoint.position, setup.blade.position);
        Assert.AreEqual(ShutterState.Closed, setup.stateMachine.currentState);
        Assert.IsTrue(setup.stateMachine.closedSensor);
        Assert.IsFalse(setup.stateMachine.openSensor);
    }

    [UnityTest]
    public IEnumerator Open_FromClosed_MovesBladeAndEndsOpened()
    {
        BladeSetup setup = CreateBladeSetup();
        yield return null;

        setup.controller.Open();

        Assert.IsTrue(setup.controller.IsMoving);
        Assert.AreEqual(ShutterState.Opening, setup.stateMachine.currentState);

        yield return new WaitForSeconds(setup.controller.moveTime + 0.1f);

        Assert.IsFalse(setup.controller.IsMoving);
        Assert.AreEqual(ShutterState.Opened, setup.stateMachine.currentState);
        Assert.That(setup.controller.Openness01, Is.EqualTo(1f).Within(0.01f));
    }

    [UnityTest]
    public IEnumerator Close_FromOpened_MovesBladeBackAndEndsClosed()
    {
        BladeSetup setup = CreateBladeSetup();
        yield return null;

        setup.stateMachine.SetOpened();
        setup.blade.position = setup.openPoint.position;

        setup.controller.Close();

        Assert.IsTrue(setup.controller.IsMoving);
        Assert.AreEqual(ShutterState.Closing, setup.stateMachine.currentState);

        yield return new WaitForSeconds(setup.controller.moveTime + 0.1f);

        Assert.IsFalse(setup.controller.IsMoving);
        Assert.AreEqual(ShutterState.Closed, setup.stateMachine.currentState);
        Assert.That(setup.controller.Openness01, Is.EqualTo(0f).Within(0.01f));
    }

    [UnityTest]
    public IEnumerator RepeatedOpen_DuringOpening_DoesNotBreakState()
    {
        BladeSetup setup = CreateBladeSetup();
        yield return null;

        setup.controller.Open();
        yield return null;

        setup.controller.Open();

        Assert.IsTrue(setup.controller.IsMoving);
        Assert.AreEqual(ShutterState.Opening, setup.stateMachine.currentState);

        yield return new WaitForSeconds(setup.controller.moveTime + 0.1f);

        Assert.AreEqual(ShutterState.Opened, setup.stateMachine.currentState);
    }

    [UnityTest]
    public IEnumerator Open_DoesNotStartWhenBlocked()
    {
        BladeSetup setup = CreateBladeSetup();
        yield return null;

        setup.stateMachine.SetBlocked(true);
        setup.controller.Open();

        Assert.IsFalse(setup.controller.IsMoving);
        Assert.AreEqual(ShutterState.Blocked, setup.stateMachine.currentState);
    }

    [UnityTest]
    public IEnumerator Open_DoesNotStartWhenFaulted()
    {
        BladeSetup setup = CreateBladeSetup();
        yield return null;

        setup.stateMachine.TriggerFault();
        setup.controller.Open();

        Assert.IsFalse(setup.controller.IsMoving);
        Assert.AreEqual(ShutterState.Fault, setup.stateMachine.currentState);
    }

    [UnityTest]
    public IEnumerator StopMotion_StopsCurrentMovement()
    {
        BladeSetup setup = CreateBladeSetup();
        yield return null;

        setup.controller.Open();
        yield return null;

        setup.controller.StopMotion();

        Assert.IsFalse(setup.controller.IsMoving);
    }

    [UnityTest]
    public IEnumerator SyncVisualWithState_ReturnsBladeToClosedPointWhenFsmIsClosed()
    {
        BladeSetup setup = CreateBladeSetup();
        yield return null;

        setup.blade.position = setup.openPoint.position;
        setup.stateMachine.SetClosed();

        setup.controller.SyncVisualWithState();

        Assert.AreEqual(setup.closedPoint.position, setup.blade.position);
        Assert.That(setup.controller.Openness01, Is.EqualTo(0f).Within(0.01f));
    }

    private BladeSetup CreateBladeSetup()
    {
        GameObject root = CreateGameObject("BladeAssembly");
        ShutterStateMachine stateMachine = root.AddComponent<ShutterStateMachine>();
        ShutterEventLog eventLog = root.AddComponent<ShutterEventLog>();
        BladeController controller = root.AddComponent<BladeController>();

        Transform blade = CreateGameObject("Blade").transform;
        Transform closedPoint = CreateGameObject("ClosedPoint").transform;
        Transform openPoint = CreateGameObject("OpenPoint").transform;

        closedPoint.position = Vector3.zero;
        openPoint.position = Vector3.right;
        blade.position = new Vector3(10f, 0f, 0f);

        controller.blade = blade;
        controller.closedPoint = closedPoint;
        controller.openPoint = openPoint;
        controller.stateMachine = stateMachine;
        controller.eventLog = eventLog;
        controller.moveTime = 0.05f;

        return new BladeSetup
        {
            controller = controller,
            stateMachine = stateMachine,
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

    private class BladeSetup
    {
        public BladeController controller;
        public ShutterStateMachine stateMachine;
        public Transform blade;
        public Transform closedPoint;
        public Transform openPoint;
    }
}
