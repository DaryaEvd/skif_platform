using UnityEngine;
using UnityEngine.UIElements;

namespace BeamSlitBlockMonochromaticBeam
{
    public static class SidebarToggleConstants
    {
        public const string LeftClass = "left";
        public const string RightClass = "right";

        public const string HiddenClass = "hidden";

        public const string BtnHideLeft = "btnHideLeft";
        public const string BtnHideRight = "btnHideRight";
        public const string BtnShowLeft = "btnShowLeft";
        public const string BtnShowRight = "btnShowRight";
    }

    public class SidebarToggle : MonoBehaviour
    {
        private VisualElement leftSidebar;
        private VisualElement rightSidebar;

        private Button btnHideLeft;
        private Button btnHideRight;
        private Button btnShowLeft;
        private Button btnShowRight;

        void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;

            leftSidebar = root.Q<VisualElement>(className: SidebarToggleConstants.LeftClass);
            rightSidebar = root.Q<VisualElement>(className: SidebarToggleConstants.RightClass);

            btnHideLeft = root.Q<Button>(SidebarToggleConstants.BtnHideLeft);
            btnHideRight = root.Q<Button>(SidebarToggleConstants.BtnHideRight);

            btnShowLeft = root.Q<Button>(SidebarToggleConstants.BtnShowLeft);
            btnShowRight = root.Q<Button>(SidebarToggleConstants.BtnShowRight);

            btnHideLeft.clicked += HideLeft;
            btnHideRight.clicked += HideRight;
            btnShowLeft.clicked += ShowLeft;
            btnShowRight.clicked += ShowRight;

            UpdateUI();
        }

        void HideLeft()
        {
            leftSidebar.AddToClassList(SidebarToggleConstants.HiddenClass);
            btnShowLeft.BringToFront();
            UpdateUI();
        }

        void HideRight()
        {
            rightSidebar.AddToClassList(SidebarToggleConstants.HiddenClass);
            UpdateUI();
        }

        void ShowLeft()
        {
            leftSidebar.RemoveFromClassList(SidebarToggleConstants.HiddenClass);
            UpdateUI();
        }

        void ShowRight()
        {
            rightSidebar.RemoveFromClassList(SidebarToggleConstants.HiddenClass);
            UpdateUI();
        }

        void UpdateUI()
        {
            btnShowLeft.style.display =
                leftSidebar.ClassListContains(SidebarToggleConstants.HiddenClass)
                    ? DisplayStyle.Flex
                    : DisplayStyle.None;

            btnShowRight.style.display =
                rightSidebar.ClassListContains(SidebarToggleConstants.HiddenClass)
                    ? DisplayStyle.Flex
                    : DisplayStyle.None;
        }
    }
}