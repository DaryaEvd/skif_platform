using System;

namespace BeamSlitBlockMonochromaticBeam
{
    [Serializable]
    public class StepperMotorStateDto
    {
        public string componentId;
        public float currentAngleDeg;
        public float currentRpm;
        public bool isMoving;
    }
}