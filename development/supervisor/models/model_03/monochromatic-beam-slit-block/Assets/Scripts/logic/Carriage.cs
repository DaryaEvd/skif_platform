using UnityEngine;

namespace BeamSlitBlockMonochromaticBeam
{
    public static class CarriageConstants
    {
        public const string DefaultComponentId = "Carriage";
        public const float DefaultMmPerRevolution = 0.4f;
        public const float AcceleratedMmPerRevolution = 2.4f;
        public const float DefaultStartAngleOffset = 0f;
    }

    public class Carriage : MonoBehaviour
    {
        [SerializeField] private string componentId = CarriageConstants.DefaultComponentId;
        [SerializeField] private RotatingMechanism mechanism;

        [SerializeField] private float mmPerRevolution = CarriageConstants.DefaultMmPerRevolution;
        [SerializeField] private float startAngleOffset = CarriageConstants.DefaultStartAngleOffset;

        [SerializeField] private Vector3 moveAxis = Vector3.right;

        public System.Action<Vector3> OnPositionDelta;
        public System.Action<CarriageStateDto> OnStateChanged;

        private CarriageModel model;
        private CarriageView view;
        private float lastMechanismAngle;

        public float MmPerRevolution => mmPerRevolution;

        private void Start()
        {
            CarriageConfigDto config = new CarriageConfigDto
            {
                mmPerRevolution = mmPerRevolution,
                startAngleOffset = startAngleOffset,
                moveAxis = moveAxis
            };

            model = new CarriageModel(config);
            model.Initialize(transform.localPosition);

            view = GetComponent<CarriageView>();
            if (view == null)
                view = gameObject.AddComponent<CarriageView>();

            if (mechanism != null)
                mechanism.OnAngleChanged += OnAngleChanged;
        }

        private void OnDestroy()
        {
            if (mechanism != null)
                mechanism.OnAngleChanged -= OnAngleChanged;
        }

        public void SetAcceleratedMode(bool accelerated)
        {
            float targetMm = accelerated
                ? CarriageConstants.AcceleratedMmPerRevolution
                : CarriageConstants.DefaultMmPerRevolution;

            if (Mathf.Approximately(mmPerRevolution, targetMm))
                return;

            mmPerRevolution = targetMm;

            if (model == null)
                return;

            model.SetMmPerRevolution(mmPerRevolution);
            model.Initialize(transform.localPosition);
            model.SetStartAngleOffset(-lastMechanismAngle);
        }

        private void OnAngleChanged(float angle)
        {
            if (model == null || view == null)
                return;

            lastMechanismAngle = angle;

            if (!model.TryCompute(angle, out Vector3 newPosition, out Vector3 delta))
                return;

            view.ApplyLocalPosition(transform, newPosition);

            OnPositionDelta?.Invoke(delta);

            OnStateChanged?.Invoke(new CarriageStateDto
            {
                componentId = componentId,
                localPosition = newPosition,
                delta = delta
            });
        }
    }
}