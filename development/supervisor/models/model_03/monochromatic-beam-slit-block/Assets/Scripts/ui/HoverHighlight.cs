using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace BeamSlitBlockMonochromaticBeam
{
    public class HoverMaterialSwap : MonoBehaviour
    {
        [SerializeField] private Material hoverMaterial;

        private Material defaultMaterial;
        private Renderer rend;
        private Camera cam;

        private bool isHovering = false;

        private UIDocument uiDocument;
        private Label infoText;


        void Awake()
        {
            uiDocument = FindFirstObjectByType<UIDocument>();
        }

        void Start()
        {
            cam =  CameraSwitcher.CurrentActiveCamera;
            rend = GetComponentInChildren<Renderer>();

            if (rend != null)
            {
                defaultMaterial = rend.material;
            }

            if (uiDocument != null)
            {
                var root = uiDocument.rootVisualElement;

                infoText = root.Q<Label>("infoText");

                HideUI();
            }
        }

        void Update()
        {
            cam =  CameraSwitcher.CurrentActiveCamera;
            if (rend == null || cam == null || Mouse.current == null)
                return;

            Ray ray = cam.ScreenPointToRay(Mouse.current.position.ReadValue());

            bool hitSelf = false;

            if (Physics.Raycast(ray, out RaycastHit hit))
            {
                hitSelf = hit.collider.gameObject == gameObject;
            }

            SetHover(hitSelf);
        }

        void SetHover(bool hover)
        {
            if (isHovering == hover) return;

            isHovering = hover;
            rend.material = hover ? hoverMaterial : defaultMaterial;
            
            if (!hover)
            {
                HideUI();
            }
        }
        void HideUI()
        {
            var root = uiDocument.rootVisualElement;

            infoText = root.Q<Label>("infoText");
            if (infoText == null) return;

            infoText.text = "";
        }
    }
}