using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.InputSystem;

namespace BeamSlitBlockMonochromaticBeam
{
    public class ShowInfoPanelOnClick : MonoBehaviour
    {
        private UIDocument uiDocument;

        private VisualElement infoPanel;
        private Label infoText;

        [TextArea]
        [SerializeField] private string textToShow = ShowInfoPanelConstants.DefaultText;

        private Camera cam;

        void Awake()
        {
            uiDocument = FindFirstObjectByType<UIDocument>();

            if (uiDocument == null)
            {
                Debug.LogError("UIDocument не найден в сцене!");
            }
        }

        void OnEnable()
        {
            cam = CameraSwitcher.CurrentActiveCamera;

            if (uiDocument == null) return;

            var root = uiDocument.rootVisualElement;

            infoPanel = root.Q<VisualElement>(ShowInfoPanelConstants.InfoPanelName);
            infoText = root.Q<Label>(ShowInfoPanelConstants.InfoTextName);

            HidePanel();
        }

        void Update()
        {
            cam = CameraSwitcher.CurrentActiveCamera;
            if (Mouse.current == null) return;

            if (Mouse.current.leftButton.wasPressedThisFrame)
            {
                Ray ray = cam.ScreenPointToRay(Mouse.current.position.ReadValue());

                if (Physics.Raycast(ray, out RaycastHit hit))
                {
                    if (hit.collider.gameObject == gameObject)
                    {
                        ShowPanel(textToShow);
                    }
                }
            }
        }

        void ShowPanel(string text)
        {
            if (infoText == null) return;

            infoText.text = text;
        }

        void HidePanel()
        {
            if (infoText == null) return;

            infoText.text = "";
        }
    }

        public static class ShowInfoPanelConstants
    {
        public const string InfoPanelName = "infoPanel";
        public const string InfoTextName = "infoText";
        public const string DefaultText = "Привет!";
    }
}