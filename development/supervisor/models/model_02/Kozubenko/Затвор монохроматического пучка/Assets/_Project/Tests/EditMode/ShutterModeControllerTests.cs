using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// EditMode-набор проверяет разделение Control Mode и Decomposition Mode на уровне UI/сцены.
public class ShutterModeControllerTests
{
    private readonly List<GameObject> createdObjects = new List<GameObject>();

    [TearDown]
    public void TearDown()
    {
        for (int i = createdObjects.Count - 1; i >= 0; i--)
        {
            if (createdObjects[i] != null)
                Object.DestroyImmediate(createdObjects[i]);
        }

        createdObjects.Clear();
    }

    [Test]
    public void InitialModeControl_AppliesControlMode()
    {
        ModeSetup setup = CreateModeSetup();

        setup.controller.initialMode = ShutterViewMode.Control;
        InvokeStart(setup.controller);

        Assert.AreEqual(ShutterViewMode.Control, setup.controller.CurrentMode);
        Assert.IsTrue(setup.statusPanel.activeSelf);
        Assert.IsTrue(setup.eventLogPanel.activeSelf);
        Assert.IsFalse(setup.partInfoPanel.activeSelf);
        Assert.IsTrue(setup.controlButtonsRoot.activeSelf);
        Assert.IsFalse(setup.partSelector.enabled);
        AssertControlButtonsInteractable(setup, true);
    }

    [Test]
    public void SetDecompositionMode_SwitchesPanelsAndDisablesControlCommands()
    {
        ModeSetup setup = CreateModeSetup();
        setup.signalSource.signals.cmdOpen = true;
        setup.signalSource.signals.cmdFault = true;

        InvokeStart(setup.controller);
        setup.controller.SetDecompositionMode();

        Assert.AreEqual(ShutterViewMode.Decomposition, setup.controller.CurrentMode);
        Assert.IsFalse(setup.statusPanel.activeSelf);
        Assert.IsFalse(setup.eventLogPanel.activeSelf);
        Assert.IsTrue(setup.partInfoPanel.activeSelf);
        Assert.IsFalse(setup.controlButtonsRoot.activeSelf);
        Assert.IsTrue(setup.partSelector.enabled);
        AssertControlButtonsInteractable(setup, false);
        Assert.IsFalse(setup.signalSource.signals.cmdOpen);
        Assert.IsFalse(setup.signalSource.signals.cmdFault);
    }

    [Test]
    public void SetControlMode_RestoresControlPanelsAndDisablesPartSelection()
    {
        ModeSetup setup = CreateModeSetup();

        InvokeStart(setup.controller);
        setup.controller.SetDecompositionMode();
        setup.controller.SetControlMode();

        Assert.AreEqual(ShutterViewMode.Control, setup.controller.CurrentMode);
        Assert.IsFalse(setup.partInfoPanel.activeSelf);
        Assert.IsTrue(setup.statusPanel.activeSelf);
        Assert.IsTrue(setup.eventLogPanel.activeSelf);
        Assert.IsTrue(setup.controlButtonsRoot.activeSelf);
        Assert.IsFalse(setup.partSelector.enabled);
        AssertControlButtonsInteractable(setup, true);
    }

    [Test]
    public void ToggleDecompositionMode_SwitchesControlToDecompositionAndBack()
    {
        ModeSetup setup = CreateModeSetup();

        InvokeStart(setup.controller);

        setup.controller.ToggleDecompositionMode();
        Assert.AreEqual(ShutterViewMode.Decomposition, setup.controller.CurrentMode);

        setup.controller.ToggleDecompositionMode();
        Assert.AreEqual(ShutterViewMode.Control, setup.controller.CurrentMode);
    }

    [Test]
    public void ModeChanged_IsRaisedWhenModeChanges()
    {
        ModeSetup setup = CreateModeSetup();
        int eventCount = 0;
        ShutterViewMode lastMode = ShutterViewMode.Control;
        setup.controller.ModeChanged += mode =>
        {
            eventCount++;
            lastMode = mode;
        };

        InvokeStart(setup.controller);
        setup.controller.SetDecompositionMode();

        Assert.GreaterOrEqual(eventCount, 1);
        Assert.AreEqual(ShutterViewMode.Decomposition, lastMode);
    }

    private ModeSetup CreateModeSetup()
    {
        ModeSetup setup = new ModeSetup();

        setup.controlButtonsRoot = CreateGameObject("ControlButtonsRoot");
        setup.statusPanel = CreateGameObject("StatusPanel");
        setup.eventLogPanel = CreateGameObject("EventLogPanel");
        setup.partInfoPanel = CreateGameObject("PartInfoPanel");

        setup.openButton = CreateButton("OpenButton");
        setup.closeButton = CreateButton("CloseButton");
        setup.blockButton = CreateButton("BlockButton");
        setup.faultButton = CreateButton("FaultButton");
        setup.resetButton = CreateButton("ResetButton");

        setup.signalSource = CreateGameObject("SignalSource").AddComponent<StubShutterSignalSource>();
        setup.decompositionController = CreateGameObject("DecompositionController").AddComponent<ShutterDecompositionController>();
        setup.decompositionController.warnAboutMissingColliders = false;
        setup.partSelector = CreateGameObject("PartSelector").AddComponent<ShutterPartSelector>();

        GameObject controllerObject = CreateGameObject("ModeController");
        setup.controller = controllerObject.AddComponent<ShutterModeController>();
        setup.controller.controlButtonsRoot = setup.controlButtonsRoot;
        setup.controller.statusPanel = setup.statusPanel;
        setup.controller.eventLogPanel = setup.eventLogPanel;
        setup.controller.partInfoPanel = setup.partInfoPanel;
        setup.controller.openButton = setup.openButton;
        setup.controller.closeButton = setup.closeButton;
        setup.controller.blockButton = setup.blockButton;
        setup.controller.faultButton = setup.faultButton;
        setup.controller.resetButton = setup.resetButton;
        setup.controller.signalSource = setup.signalSource;
        setup.controller.decompositionController = setup.decompositionController;
        setup.controller.partSelector = setup.partSelector;

        return setup;
    }

    private GameObject CreateGameObject(string name)
    {
        GameObject go = new GameObject(name);
        createdObjects.Add(go);
        return go;
    }

    private Button CreateButton(string name)
    {
        GameObject go = CreateGameObject(name);
        return go.AddComponent<Button>();
    }

    private void InvokeStart(ShutterModeController controller)
    {
        MethodInfo start = typeof(ShutterModeController).GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic);
        start.Invoke(controller, null);
    }

    private void AssertControlButtonsInteractable(ModeSetup setup, bool expected)
    {
        Assert.AreEqual(expected, setup.openButton.interactable);
        Assert.AreEqual(expected, setup.closeButton.interactable);
        Assert.AreEqual(expected, setup.blockButton.interactable);
        Assert.AreEqual(expected, setup.faultButton.interactable);
        Assert.AreEqual(expected, setup.resetButton.interactable);
    }

    private class ModeSetup
    {
        public ShutterModeController controller;
        public GameObject controlButtonsRoot;
        public GameObject statusPanel;
        public GameObject eventLogPanel;
        public GameObject partInfoPanel;
        public Button openButton;
        public Button closeButton;
        public Button blockButton;
        public Button faultButton;
        public Button resetButton;
        public StubShutterSignalSource signalSource;
        public ShutterDecompositionController decompositionController;
        public ShutterPartSelector partSelector;
    }
}
