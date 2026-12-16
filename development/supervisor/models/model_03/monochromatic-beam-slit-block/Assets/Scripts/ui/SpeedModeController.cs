using UnityEngine;
using UnityEngine.UIElements;

namespace BeamSlitBlockMonochromaticBeam
{
    public static class SpeedModeControllerConstants
    {
        public const string ToggleButtonName = "btnToggleSpeedMode";
        public const string NormalModeText = "Ускоренный режим";
        public const string AcceleratedModeText = "Обычный режим";
    }

    public class SpeedModeController : MonoBehaviour
    {
        [SerializeField] private Carriage[] carriages;
        [SerializeField] private ShutterController shutterController;

        private Button btnToggle;
        private bool isAccelerated;

        public bool IsAccelerated => isAccelerated;

        void OnEnable()
        {
            if (carriages == null || carriages.Length == 0)
                carriages = FindObjectsByType<Carriage>(FindObjectsSortMode.None);

            if (shutterController == null)
                shutterController = FindFirstObjectByType<ShutterController>();

            var root = GetComponent<UIDocument>().rootVisualElement;
            btnToggle = root.Q<Button>(SpeedModeControllerConstants.ToggleButtonName);

            if (btnToggle == null)
            {
                Debug.LogError(
                    $"Button '{SpeedModeControllerConstants.ToggleButtonName}' not found in UI Document!");
                return;
            }

            btnToggle.clicked += OnToggleClicked;
            UpdateUI();
        }

        void OnDisable()
        {
            if (btnToggle != null)
                btnToggle.clicked -= OnToggleClicked;
        }

        private void OnToggleClicked()
        {
            isAccelerated = !isAccelerated;
            ApplyMode();
            UpdateUI();
        }

        private void ApplyMode()
        {
            shutterController?.SetAcceleratedMode(isAccelerated);

            foreach (var carriage in carriages)
            {
                if (carriage == null)
                    continue;

                carriage.SetAcceleratedMode(isAccelerated);
            }
        }

        private void UpdateUI()
        {
            if (btnToggle == null)
                return;

            btnToggle.text = isAccelerated
                ? SpeedModeControllerConstants.AcceleratedModeText
                : SpeedModeControllerConstants.NormalModeText;
        }
    }
}
