using UnityEngine;
using UnityEngine.UIElements;

namespace BeamSlitBlockMonochromaticBeam
{
    public static class ExpandControllerConstants
    {
        public const string ToggleButtonName = "btnToggleExpand";
        public const string ExpandText = "Развернуть";
        public const string CollapseText = "Свернуть";
    }

    public class ExpandController : MonoBehaviour
    {
        [Header("Objects to control")]
        public ExpandAndReturn[] objects;

        private Button btnToggle;
        private bool isExpanded = false;

        public bool IsExpanded => isExpanded;

        void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;

            btnToggle = root.Q<Button>(ExpandControllerConstants.ToggleButtonName);

            if (btnToggle == null)
            {
                Debug.LogError($"Button '{ExpandControllerConstants.ToggleButtonName}' not found in UI Document!");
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
            isExpanded = !isExpanded;

            foreach (var obj in objects)
            {
                if (obj == null) continue;

                if (isExpanded)
                    obj.Expand();
                else
                    obj.ReturnToOriginal();
            }

            UpdateUI();
        }

        private void UpdateUI()
        {
            if (btnToggle != null)
            {
                btnToggle.text = isExpanded
                    ? ExpandControllerConstants.CollapseText
                    : ExpandControllerConstants.ExpandText;
            }
        }
    }
}