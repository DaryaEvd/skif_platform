using System;

namespace BeamSlitBlockMonochromaticBeam
{
    [Serializable]
    public class ShutterAxisState
    {
        public int motorId;
        public float minPositionMm;
        public float maxPositionMm;
        public float targetPositionMm;
        public float actualPositionMm;
        public bool isMoving;

        public bool IsInsideRange(float value)
        {
            return value >= minPositionMm && value <= maxPositionMm;
        }
    }
}
