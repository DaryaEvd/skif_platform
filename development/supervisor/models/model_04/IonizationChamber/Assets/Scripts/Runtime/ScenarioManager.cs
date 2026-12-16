using UnityEngine;
using UnityEngine.UI;

public class ScenarioManager : MonoBehaviour
{
    public enum ScenarioMode
    {
        Inspect,
        Decompose,
        Navigate
    }

    public Text scenarioText;

    public SelectionManager selectionManager;
    public DecompositionManager decompositionManager;
    public ObjectManipulator objectManipulator;
    public SceneCameraController cameraController;

    public ScenarioMode CurrentMode { get; private set; }

    // Starts the scene in inspect mode.
    private void Start()
    {
        SetInspectMode();
    }

    // Enables inspection controls without exploding the model.
    public void SetInspectMode()
    {
        CurrentMode = ScenarioMode.Inspect;

        selectionManager.inputEnabled = true;
        objectManipulator.inputEnabled = true;
        cameraController.autoFocusSelection = true;
        decompositionManager.SetExploded(false);

        UpdateLabel();
    }

    // Enables exploded view while keeping object interaction active.
    public void SetDecomposeMode()
    {
        CurrentMode = ScenarioMode.Decompose;

        selectionManager.inputEnabled = true;
        objectManipulator.inputEnabled = true;
        cameraController.autoFocusSelection = true;
        decompositionManager.SetExploded(true);

        UpdateLabel();
    }

    // Switches to camera-only navigation mode.
    public void SetNavigateMode()
    {
        CurrentMode = ScenarioMode.Navigate;

        selectionManager.inputEnabled = true;
        objectManipulator.inputEnabled = false;
        cameraController.autoFocusSelection = false;
        decompositionManager.SetExploded(false);

        UpdateLabel();
    }

    // Shows the current mode in the on-screen label.
    private void UpdateLabel()
    {
        if (scenarioText != null)
            scenarioText.text = "Mode: " + CurrentMode;
    }
}
