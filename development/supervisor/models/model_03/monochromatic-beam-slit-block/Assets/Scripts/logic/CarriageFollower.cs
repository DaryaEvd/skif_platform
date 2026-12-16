using UnityEngine;

namespace BeamSlitBlockMonochromaticBeam
{
    public static class CarriageFollowerConstants
    {
        public const float DefaultFollowerUnitToMm = 1000f;

        public const float ZeroThreshold = 0f;
    }

    public class CarriageFollower : MonoBehaviour
    {
        [SerializeField] private Carriage carriage;
        [SerializeField] private MonoBehaviour stateWriterBehaviour;
        [SerializeField] private int motorId = 4;
        [SerializeField] private BeamApertureSide apertureSide = BeamApertureSide.Right;
        [SerializeField] private float followerUnitToMm = CarriageFollowerConstants.DefaultFollowerUnitToMm;

        private CarriageFollowerModel model;
        private CarriageFollowerView view;
        private IShutterStateWriter stateWriter;

        private void Awake()
        {
            model = new CarriageFollowerModel();

            view = GetComponent<CarriageFollowerView>();
            if (view == null)
                view = gameObject.AddComponent<CarriageFollowerView>();

            stateWriter = stateWriterBehaviour as IShutterStateWriter;

            if (stateWriter == null)
                stateWriter = FindFirstObjectByType<ShutterController>();
        }

        private void Start()
        {
            if (carriage == null)
                return;

            carriage.OnPositionDelta += OnCarriageMoved;
        }

        private void OnDestroy()
        {
            if (carriage != null)
                carriage.OnPositionDelta -= OnCarriageMoved;
        }

        private void OnCarriageMoved(Vector3 delta)
        {
            if (model == null || view == null)
                return;

            Vector3 followerDelta = model.ComputeFollowerDelta(delta);
            view.ApplyWorldDelta(transform, followerDelta);

            if (stateWriter == null)
                return;

            float axisDelta =
                apertureSide == BeamApertureSide.Left || apertureSide == BeamApertureSide.Right
                    ? apertureSide == BeamApertureSide.Left ? followerDelta.x : -followerDelta.x
                    : apertureSide == BeamApertureSide.Down ? -followerDelta.y : followerDelta.y;

            float deltaMm = axisDelta * followerUnitToMm;

            if (deltaMm == CarriageFollowerConstants.ZeroThreshold)
                return;

            stateWriter.ApplyDelta(motorId, deltaMm);
        }
    }
}