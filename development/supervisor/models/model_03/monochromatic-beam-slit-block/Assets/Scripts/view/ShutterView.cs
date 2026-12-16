using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace BeamSlitBlockMonochromaticBeam
{
    public static class ShutterViewConstants
    {
        public const string ValueM1 = "valueM1";
        public const string ValueM2 = "valueM2";
        public const string ValueM3 = "valueM3";
        public const string ValueM4 = "valueM4";

        public const string BtnWriteM1 = "btnWriteM1";
        public const string BtnWriteM2 = "btnWriteM2";
        public const string BtnWriteM3 = "btnWriteM3";
        public const string BtnWriteM4 = "btnWriteM4";

        public const string TextWrite = "WRITE";
        public const string TextMoving = "MOVING...";

        public static readonly Color MovingColor = new(0.8f, 0.4f, 0.2f);
        public static readonly Color IdleColor = new(0.2f, 0.4f, 0.8f);
    }

    public class ShutterView : MonoBehaviour
    {
        private UIDocument uiDocument;

        private TextField inputM1;
        private TextField inputM2;
        private TextField inputM3;
        private TextField inputM4;

        private Button btnWriteM1;
        private Button btnWriteM2;
        private Button btnWriteM3;
        private Button btnWriteM4;

        public bool IsInitialized { get; private set; }

        public void Initialize(UIDocument sourceDocument, Action<int> onWriteClicked)
        {
            uiDocument = sourceDocument;
            IsInitialized = false;

            if (uiDocument == null)
                return;

            VisualElement root = uiDocument.rootVisualElement;

            inputM1 = root.Q<TextField>(ShutterViewConstants.ValueM1);
            inputM2 = root.Q<TextField>(ShutterViewConstants.ValueM2);
            inputM3 = root.Q<TextField>(ShutterViewConstants.ValueM3);
            inputM4 = root.Q<TextField>(ShutterViewConstants.ValueM4);

            btnWriteM1 = root.Q<Button>(ShutterViewConstants.BtnWriteM1);
            btnWriteM2 = root.Q<Button>(ShutterViewConstants.BtnWriteM2);
            btnWriteM3 = root.Q<Button>(ShutterViewConstants.BtnWriteM3);
            btnWriteM4 = root.Q<Button>(ShutterViewConstants.BtnWriteM4);

            if (btnWriteM1 != null) btnWriteM1.clicked += () => onWriteClicked?.Invoke(1);
            if (btnWriteM2 != null) btnWriteM2.clicked += () => onWriteClicked?.Invoke(2);
            if (btnWriteM3 != null) btnWriteM3.clicked += () => onWriteClicked?.Invoke(3);
            if (btnWriteM4 != null) btnWriteM4.clicked += () => onWriteClicked?.Invoke(4);

            IsInitialized = true;
        }

        public bool TryGetTargetPositionMm(int motorId, out float value)
        {
            value = -1f;

            TextField input = GetInputField(motorId);
            if (input == null)
                return false;

            return float.TryParse(input.value, out value);
        }

        public void SetMotorMoving(int motorId, bool moving)
        {
            Button button = GetButton(motorId);
            if (button == null)
                return;

            if (moving)
            {
                button.text = ShutterViewConstants.TextMoving;
                button.style.backgroundColor = ShutterViewConstants.MovingColor;
            }
            else
            {
                button.text = ShutterViewConstants.TextWrite;
                button.style.backgroundColor = ShutterViewConstants.IdleColor;
            }
        }

        private TextField GetInputField(int motorId)
        {
            return motorId switch
            {
                1 => inputM1,
                2 => inputM2,
                3 => inputM3,
                4 => inputM4,
                _ => null
            };
        }

        private Button GetButton(int motorId)
        {
            return motorId switch
            {
                1 => btnWriteM1,
                2 => btnWriteM2,
                3 => btnWriteM3,
                4 => btnWriteM4,
                _ => null
            };
        }
    }
}