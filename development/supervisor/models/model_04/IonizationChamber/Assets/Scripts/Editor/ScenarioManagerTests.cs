using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

public class ScenarioManagerTests
{
    [Test]
    // Verifies decompose mode enables explosion and interaction.
    public void SetDecomposeMode_EnablesExplodedInteractiveState()
    {
        GameObject root = new GameObject("Test_ScenarioManager");

        try
        {
            SelectionManager selectionManager;
            DecompositionManager decompositionManager;
            ObjectManipulator objectManipulator;
            SceneCameraController cameraController;
            Text label;
            ScenarioManager manager = CreateManager(root, out selectionManager, out decompositionManager, out objectManipulator, out cameraController, out label);

            manager.SetDecomposeMode();

            Assert.That(manager.CurrentMode, Is.EqualTo(ScenarioManager.ScenarioMode.Decompose));
            Assert.That(selectionManager.inputEnabled, Is.True);
            Assert.That(objectManipulator.inputEnabled, Is.True);
            Assert.That(cameraController.autoFocusSelection, Is.True);
            Assert.That(decompositionManager.Exploded, Is.True);
            Assert.That(label.text, Is.EqualTo("Mode: Decompose"));
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    [Test]
    // Verifies navigate mode disables manipulation and resets explosion.
    public void SetNavigateMode_DisablesManipulationAndExplosion()
    {
        GameObject root = new GameObject("Test_ScenarioManager");

        try
        {
            SelectionManager selectionManager;
            DecompositionManager decompositionManager;
            ObjectManipulator objectManipulator;
            SceneCameraController cameraController;
            Text label;
            ScenarioManager manager = CreateManager(root, out selectionManager, out decompositionManager, out objectManipulator, out cameraController, out label);

            decompositionManager.SetExploded(true);
            objectManipulator.inputEnabled = true;
            cameraController.autoFocusSelection = true;

            manager.SetNavigateMode();

            Assert.That(manager.CurrentMode, Is.EqualTo(ScenarioManager.ScenarioMode.Navigate));
            Assert.That(selectionManager.inputEnabled, Is.True);
            Assert.That(objectManipulator.inputEnabled, Is.False);
            Assert.That(cameraController.autoFocusSelection, Is.False);
            Assert.That(decompositionManager.Exploded, Is.False);
            Assert.That(label.text, Is.EqualTo("Mode: Navigate"));
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // Creates a fully wired manager for mode-switching tests.
    private static ScenarioManager CreateManager(
        GameObject root,
        out SelectionManager selectionManager,
        out DecompositionManager decompositionManager,
        out ObjectManipulator objectManipulator,
        out SceneCameraController cameraController,
        out Text label)
    {
        selectionManager = root.AddComponent<SelectionManager>();
        decompositionManager = root.AddComponent<DecompositionManager>();
        objectManipulator = root.AddComponent<ObjectManipulator>();
        cameraController = root.AddComponent<SceneCameraController>();
        decompositionManager.selectionManager = selectionManager;
        decompositionManager.root = root.transform;
        objectManipulator.selectionManager = selectionManager;
        objectManipulator.decompositionManager = decompositionManager;
        cameraController.selectionManager = selectionManager;
        cameraController.sceneRoot = root.transform;

        GameObject labelObject = new GameObject("ScenarioLabel");
        labelObject.transform.SetParent(root.transform, false);
        label = labelObject.AddComponent<Text>();

        ScenarioManager manager = root.AddComponent<ScenarioManager>();
        manager.selectionManager = selectionManager;
        manager.decompositionManager = decompositionManager;
        manager.objectManipulator = objectManipulator;
        manager.cameraController = cameraController;
        manager.scenarioText = label;

        return manager;
    }
}
