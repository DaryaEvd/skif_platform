using UnityEngine;
using System;

namespace BeamSlitBlockMonochromaticBeam
{
    public static class StepperMotorConstants
    {
        public const string DefaultComponentId = "StepperMotor";
        public const int DefaultStepsPerRevolution = 200;
        public const float DefaultStepFrequency = 1000f;

        public const int DefaultMotorIndexOnPort = 0;

        public const string ErrorConnectedPortNull = "StepperMotor: ConnectedPort is NULL";
    }

    public class StepperMotor : MonoBehaviour
    {
        [SerializeField] private string componentId = StepperMotorConstants.DefaultComponentId;
        [SerializeField] private int stepsPerRevolution = StepperMotorConstants.DefaultStepsPerRevolution;
        [SerializeField] private float stepFrequency = StepperMotorConstants.DefaultStepFrequency;

        [SerializeField] private SubD15Port connectedPort;
        [SerializeField] private int motorIndexOnPort = StepperMotorConstants.DefaultMotorIndexOnPort;

        [SerializeField] private float currentAngle = 0f;
        [SerializeField] private float currentRPM = 0f;
        [SerializeField] private bool isMoving = false;

        private StepperMotorModel model;
        private StepperMotorView view;

        public Action<float> OnAngleChanged;
        public Action<float> OnSpeedChanged;
        public Action<bool> OnMotionStateChanged;
        public Action<StepperMotorStateDto> OnStateChanged;

        private void Start()
        {
            StepperMotorConfigDto config = new StepperMotorConfigDto
            {
                stepsPerRevolution = stepsPerRevolution,
                motorIndexOnPort = motorIndexOnPort,
                stepFrequency = stepFrequency
            };

            model = new StepperMotorModel(config);

            view = GetComponent<StepperMotorView>();
            if (view == null)
            {
                view = gameObject.AddComponent<StepperMotorView>();
            }

            if (connectedPort != null)
            {
                connectedPort.OnPhaseChanged += OnPhaseChangedHandler;
                PublishState();
            }
            else
            {
                Debug.LogError(StepperMotorConstants.ErrorConnectedPortNull);
            }
        }

        private void OnDestroy()
        {
            if (connectedPort != null)
            {
                connectedPort.OnPhaseChanged -= OnPhaseChangedHandler;
            }
        }

        private void OnPhaseChangedHandler(int motorIndex, int newPhase)
        {
            if (model == null)
                return;

            if (!model.TryApplyPhase(
                motorIndex,
                newPhase,
                out float angle,
                out float rpm,
                out bool motionChanged,
                out bool speedChanged))
            {
                return;
            }

            currentAngle = angle;
            currentRPM = rpm;
            isMoving = model.IsMoving;

            view?.Apply(currentAngle, currentRPM, isMoving);

            OnAngleChanged?.Invoke(currentAngle);
            PublishState();

            if (speedChanged)
            {
                OnSpeedChanged?.Invoke(currentRPM);
            }

            if (motionChanged)
            {
                OnMotionStateChanged?.Invoke(isMoving);
            }
        }

        public void StopMotion()
        {
            if (model != null && model.StopMotion(out bool speedChanged))
            {
                isMoving = false;
                currentRPM = 0f;

                view?.Apply(currentAngle, currentRPM, isMoving);

                OnMotionStateChanged?.Invoke(false);

                if (speedChanged)
                {
                    OnSpeedChanged?.Invoke(currentRPM);
                }

                PublishState();
            }
        }

        public StepperMotorStateDto GetStateSnapshot()
        {
            return new StepperMotorStateDto
            {
                componentId = componentId,
                currentAngleDeg = currentAngle,
                currentRpm = currentRPM,
                isMoving = isMoving
            };
        }

        private void PublishState()
        {
            OnStateChanged?.Invoke(GetStateSnapshot());
        }
    }
}