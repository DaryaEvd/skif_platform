using UnityEngine;
using UnityEngine.UIElements;

namespace BeamSlitBlockMonochromaticBeam
{
    public static class CameraSwitcherConstants
    {
        public const string BtnMainCam = "btnMainCam";
        public const string BtnFrontCam = "btnFrontCam";
        public const string BtnBackCam = "btnBackCam";
        public const string BtnBeamCam = "btnBeamCam";
    }

    public class CameraSwitcher : MonoBehaviour
    {
        [Header("Cameras")]
        public Camera mainCamera;
        public Camera frontCamera;
        public Camera backCamera;
        public Camera beamCamera;

        [Header("Objects to Hide")]
        public GameObject frontObject;
        public GameObject backObject;

        [Header("Beams to Hide")]
        public GameObject[] beams;

        private Button btnMain;
        private Button btnFront;
        private Button btnBack;
        private Button btnBeam;

        private Camera[] allCameras;
        private Button[] allButtons;

        private Button activeButton;

        public static Camera CurrentActiveCamera { get; private set; }

        void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;

            btnMain = root.Q<Button>(CameraSwitcherConstants.BtnMainCam);
            btnFront = root.Q<Button>(CameraSwitcherConstants.BtnFrontCam);
            btnBack = root.Q<Button>(CameraSwitcherConstants.BtnBackCam);
            btnBeam = root.Q<Button>(CameraSwitcherConstants.BtnBeamCam);

            allCameras = new Camera[] { mainCamera, frontCamera, backCamera, beamCamera };
            allButtons = new Button[] { btnMain, btnFront, btnBack, btnBeam };

            btnMain.clicked += () => SwitchCamera(mainCamera, btnMain);
            btnFront.clicked += () => SwitchCamera(frontCamera, btnFront);
            btnBack.clicked += () => SwitchCamera(backCamera, btnBack);
            btnBeam.clicked += () => SwitchCamera(beamCamera, btnBeam);

            SwitchCamera(mainCamera, btnMain);
        }

        private void SwitchCamera(Camera camToEnable, Button clickedButton)
        {
            if (camToEnable == null)
                return;

            foreach (var cam in allCameras)
            {
                if (cam != null)
                    cam.enabled = false;
            }

            camToEnable.enabled = true;
            CurrentActiveCamera = camToEnable;

            if (camToEnable == frontCamera)
            {
                if (frontObject != null) frontObject.SetActive(true);
                if (backObject != null) backObject.SetActive(false);

                foreach (var beam in beams)
                    beam.SetActive(false);
            }
            else if (camToEnable == backCamera)
            {
                if (frontObject != null) frontObject.SetActive(false);
                if (backObject != null) backObject.SetActive(true);

                foreach (var beam in beams)
                    beam.SetActive(false);
            }
            else
            {
                if (frontObject != null) frontObject.SetActive(true);
                if (backObject != null) backObject.SetActive(true);

                foreach (var beam in beams)
                    beam.SetActive(true);
            }

            if (activeButton != null)
                activeButton.SetEnabled(true);

            clickedButton.SetEnabled(false);
            activeButton = clickedButton;
        }
    }
}