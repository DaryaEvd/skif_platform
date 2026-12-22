using UnityEngine;

namespace BeamSlitBlockMonochromaticBeam
{
    public static class RotatingMechanismConstants
    {
        public const string DefaultComponentId = "RotatingMechanism";
        public const float DefaultSmoothing = 20f;
    }

    public class RotatingMechanism : MonoBehaviour
    {
        [SerializeField] private string componentId = RotatingMechanismConstants.DefaultComponentId;

        [SerializeField] private StepperMotor motor;
        [SerializeField] private Transform rotatingPart;

        [SerializeField] private Vector3 rotationAxis = Vector3.forward;
        [SerializeField] private float visualSmoothing = RotatingMechanismConstants.DefaultSmoothing;

        public System.Action<float> OnAngleChanged;
        public System.Action<RotatingMechanismStateDto> OnStateChanged;

        private RotatingMechanismModel model;
        private RotatingMechanismView view;

        private void Start()
        {
            if (rotatingPart == null)
                rotatingPart = transform;

            RotatingMechanismConfigDto config = new RotatingMechanismConfigDto
            {
                rotationAxis = rotationAxis,
                visualSmoothing = visualSmoothing
            };

            model = new RotatingMechanismModel(config);

            view = GetComponent<RotatingMechanismView>();
            if (view == null)
            {
                view = gameObject.AddComponent<RotatingMechanismView>();
            }

            view.Initialize(rotatingPart);

            if (motor != null)
            {
                motor.OnAngleChanged += OnMotorAngleChanged;
            }
        }

        private void OnMotorAngleChanged(float targetAngle)
        {
            if (model == null || view == null)
                return;

            float visualAngle = model.UpdateAngle(targetAngle, Time.deltaTime);

            view.Apply(rotatingPart, rotationAxis, visualAngle);

            OnAngleChanged?.Invoke(visualAngle);

            OnStateChanged?.Invoke(new RotatingMechanismStateDto
            {
                componentId = componentId,
                visualAngleDeg = visualAngle
            });
        }

        private void OnDestroy()
        {
            if (motor != null)
            {
                motor.OnAngleChanged -= OnMotorAngleChanged;
            }
        }
    }
}