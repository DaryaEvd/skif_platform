using UnityEngine;

namespace BeamSlitBlockMonochromaticBeam
{
    public static class CarriageModelConstants
    {
        public const float FullRotationDeg = 360f;
        public const float MmToMeters = 1000f;
    }

    public class CarriageModel
    {
        private readonly CarriageConfigDto config;
        private Vector3 startLocalPosition;
        private Vector3 lastPosition;
        private bool initialized;

        public CarriageModel(CarriageConfigDto config)
        {
            this.config = config ?? new CarriageConfigDto();
        }

        public void Initialize(Vector3 initialLocalPosition)
        {
            startLocalPosition = initialLocalPosition;
            lastPosition = initialLocalPosition;
            initialized = true;
        }

        public void SetMmPerRevolution(float mmPerRevolution)
        {
            config.mmPerRevolution = mmPerRevolution;
        }

        public void SetStartAngleOffset(float startAngleOffset)
        {
            config.startAngleOffset = startAngleOffset;
        }

        public bool TryCompute(float mechanismAngle, out Vector3 newPosition, out Vector3 delta)
        {
            newPosition = Vector3.zero;
            delta = Vector3.zero;

            if (!initialized)
                return false;

            float corrected = mechanismAngle + config.startAngleOffset;
            float turns = corrected / CarriageModelConstants.FullRotationDeg;

            float distance =
                turns * config.mmPerRevolution / CarriageModelConstants.MmToMeters;

            newPosition =
                startLocalPosition + config.moveAxis.normalized * distance;

            delta = newPosition - lastPosition;
            lastPosition = newPosition;

            return true;
        }
    }
}
