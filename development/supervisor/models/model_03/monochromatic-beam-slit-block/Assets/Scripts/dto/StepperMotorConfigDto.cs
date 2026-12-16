using System;

namespace BeamSlitBlockMonochromaticBeam
{
    [Serializable]
    public class StepperMotorConfigDto
    {
        public int stepsPerRevolution = 200;
        public int motorIndexOnPort = 0;
        public float stepFrequency = 1000f;
    }
}