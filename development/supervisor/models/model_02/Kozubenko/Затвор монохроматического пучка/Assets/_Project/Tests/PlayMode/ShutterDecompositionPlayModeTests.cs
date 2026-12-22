using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

// PlayMode-набор проверяет Transform-декомпозицию, выбор деталей и базовый Raycast без реальной сцены.
public class ShutterDecompositionPlayModeTests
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
    public IEnumerator ExplodeAndAssemble_MovePartsBetweenOriginalAndOffsetPositions()
    {
        DecompositionSetup setup = CreateDecompositionSetup();
        yield return null;

        Vector3 originalA = setup.partA.transform.localPosition;
        Vector3 originalB = setup.partB.transform.localPosition;

        setup.controller.Explode();
        Assert.IsTrue(setup.controller.IsDecomposed);

        yield return new WaitForSeconds(setup.controller.animationDuration + 0.1f);

        Assert.That(setup.partA.transform.localPosition.x, Is.EqualTo(originalA.x + setup.partA.decompositionOffset.x).Within(0.01f));
        Assert.That(setup.partB.transform.localPosition.y, Is.EqualTo(originalB.y + setup.partB.decompositionOffset.y).Within(0.01f));

        setup.controller.Assemble();
        Assert.IsFalse(setup.controller.IsDecomposed);

        yield return new WaitForSeconds(setup.controller.animationDuration + 0.1f);

        Assert.That(setup.partA.transform.localPosition.x, Is.EqualTo(originalA.x).Within(0.01f));
        Assert.That(setup.partB.transform.localPosition.y, Is.EqualTo(originalB.y).Within(0.01f));
    }

    [UnityTest]
    public IEnumerator SelectPartAndClearSelection_UpdateSelectedPartAndRaiseEvent()
    {
        DecompositionSetup setup = CreateDecompositionSetup();
        yield return null;

        int selectionEvents = 0;
        ExplodablePart lastSelectedPart = null;
        setup.controller.SelectionChanged += part =>
        {
            selectionEvents++;
            lastSelectedPart = part;
        };

        setup.controller.Explode();
        yield return new WaitForSeconds(setup.controller.animationDuration + 0.1f);

        setup.controller.SelectPart(setup.partA);

        Assert.AreEqual(setup.partA, setup.controller.SelectedPart);
        Assert.AreEqual(setup.partA, lastSelectedPart);

        setup.controller.ClearSelection();

        Assert.IsNull(setup.controller.SelectedPart);
        Assert.IsNull(lastSelectedPart);
        Assert.GreaterOrEqual(selectionEvents, 2);
    }

    [UnityTest]
    public IEnumerator DecompositionModeChanged_IsRaisedForExplodeAndAssemble()
    {
        DecompositionSetup setup = CreateDecompositionSetup();
        yield return null;

        int modeEvents = 0;
        bool lastMode = false;
        setup.controller.DecompositionModeChanged += isDecomposed =>
        {
            modeEvents++;
            lastMode = isDecomposed;
        };

        setup.controller.Explode();
        Assert.IsTrue(lastMode);

        setup.controller.Assemble();
        Assert.IsFalse(lastMode);
        Assert.GreaterOrEqual(modeEvents, 2);

        yield return null;
    }

    [UnityTest]
    public IEnumerator RepeatedExplodeAndAssemble_DoNotBreakState()
    {
        DecompositionSetup setup = CreateDecompositionSetup();
        yield return null;

        setup.controller.Explode();
        setup.controller.Explode();
        yield return new WaitForSeconds(setup.controller.animationDuration + 0.1f);

        Assert.IsTrue(setup.controller.IsDecomposed);

        setup.controller.Assemble();
        setup.controller.Assemble();
        yield return new WaitForSeconds(setup.controller.animationDuration + 0.1f);

        Assert.IsFalse(setup.controller.IsDecomposed);
        Assert.IsNull(setup.controller.SelectedPart);
    }

    [UnityTest]
    public IEnumerator Explode_UsesCurrentAssembledPoseAsReturnPose()
    {
        DecompositionSetup setup = CreateDecompositionSetup();
        yield return null;

        Vector3 currentAssembledPosition = new Vector3(3f, 0f, 0f);
        setup.partA.transform.localPosition = currentAssembledPosition;

        setup.controller.Explode();
        yield return new WaitForSeconds(setup.controller.animationDuration + 0.1f);

        setup.controller.Assemble();
        yield return new WaitForSeconds(setup.controller.animationDuration + 0.1f);

        Assert.That(setup.partA.transform.localPosition.x, Is.EqualTo(currentAssembledPosition.x).Within(0.01f));
        Assert.That(setup.partA.transform.localPosition.y, Is.EqualTo(currentAssembledPosition.y).Within(0.01f));
        Assert.That(setup.partA.transform.localPosition.z, Is.EqualTo(currentAssembledPosition.z).Within(0.01f));
    }

    [UnityTest]
    public IEnumerator PartSelector_RaycastSelectsPartAndMissCanKeepSelection()
    {
        DecompositionSetup setup = CreateDecompositionSetup();
        Camera camera = CreateGameObject("RaycastCamera").AddComponent<Camera>();
        camera.transform.position = new Vector3(0f, 0f, -5f);
        camera.transform.rotation = Quaternion.identity;

        ShutterPartSelector selector = CreateGameObject("PartSelector").AddComponent<ShutterPartSelector>();
        selector.decompositionController = setup.controller;
        selector.raycastCamera = camera;
        selector.clearSelectionWhenClickingEmptySpace = false;

        yield return null;
        yield return new WaitForFixedUpdate();

        setup.controller.Explode();
        yield return new WaitForSeconds(setup.controller.animationDuration + 0.1f);
        Physics.SyncTransforms();

        Vector3 screenPosition = camera.WorldToScreenPoint(setup.partA.transform.position);
        selector.TrySelectPart(new Vector2(screenPosition.x, screenPosition.y));

        Assert.AreEqual(setup.partA, setup.controller.SelectedPart);

        selector.TrySelectPart(new Vector2(-1000f, -1000f));

        // Сложную эмуляцию InputSystem не делаем: публичный Raycast-метод проверяет интеграционную часть выбора.
        Assert.AreEqual(setup.partA, setup.controller.SelectedPart);
    }

    private DecompositionSetup CreateDecompositionSetup()
    {
        GameObject root = CreateGameObject("DecompositionRoot");
        ShutterDecompositionController controller = root.AddComponent<ShutterDecompositionController>();
        controller.autoCollectPartsFromChildren = false;
        controller.warnAboutMissingColliders = false;
        controller.animationDuration = 0.05f;
        controller.useFocusTarget = false;

        ExplodablePart partA = CreatePart("PartA", root.transform, Vector3.zero, new Vector3(1f, 0f, 0f));
        ExplodablePart partB = CreatePart("PartB", root.transform, new Vector3(0f, 1f, 0f), new Vector3(0f, 1f, 0f));

        controller.parts.Add(partA);
        controller.parts.Add(partB);

        return new DecompositionSetup
        {
            controller = controller,
            partA = partA,
            partB = partB
        };
    }

    private ExplodablePart CreatePart(string name, Transform parent, Vector3 localPosition, Vector3 offset)
    {
        GameObject go = CreateGameObject(name);
        go.transform.SetParent(parent);
        go.transform.localPosition = localPosition;

        ExplodablePart part = go.AddComponent<ExplodablePart>();
        part.decompositionOffset = offset;
        part.displayName = name;
        part.enableHighlight = false;
        go.AddComponent<BoxCollider>();

        return part;
    }

    private GameObject CreateGameObject(string name)
    {
        GameObject go = new GameObject(name);
        createdObjects.Add(go);
        return go;
    }

    private class DecompositionSetup
    {
        public ShutterDecompositionController controller;
        public ExplodablePart partA;
        public ExplodablePart partB;
    }
}
