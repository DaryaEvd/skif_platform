using System;

namespace BeamSlitBlockMonochromaticBeam
{
    public static class StepperMotorModelConstants
    {
        public const float FullCircleDeg = 360f;
        public const float PhaseDivisor = 4f;

        public const int PhaseForwardWrapFrom = 3;
        public const int PhaseForwardWrapTo = 0;

        public const int PhaseBackwardWrapFrom = 0;
        public const int PhaseBackwardWrapTo = 3;
    }

    public class StepperMotorModel
    {
        private readonly StepperMotorConfigDto config;

        private int currentPhase = -1;
        private int stepCounter = 0;
        private bool isMoving;

        public StepperMotorModel(StepperMotorConfigDto config)
        {
            this.config = config ?? new StepperMotorConfigDto();
        }

        public bool IsMoving => isMoving;

        public bool TryApplyPhase(
            int motorIndex,
            int newPhase,
            out float angle,
            out float rpm,
            out bool motionChanged,
            out bool speedChanged)
        {
            angle = 0f;
            rpm = 0f;
            motionChanged = false;
            speedChanged = false;

            if (motorIndex != config.motorIndexOnPort)
                return false;

            if (currentPhase != -1)
            {
                if (currentPhase == StepperMotorModelConstants.PhaseForwardWrapFrom &&
                    newPhase == StepperMotorModelConstants.PhaseForwardWrapTo)
                {
                    stepCounter++;
                }
                else if (currentPhase == StepperMotorModelConstants.PhaseBackwardWrapFrom &&
                         newPhase == StepperMotorModelConstants.PhaseBackwardWrapTo)
                {
                    stepCounter--;
                }
            }

            currentPhase = newPhase;

            angle = NormalizeAngle(
                stepCounter *
                (StepperMotorModelConstants.FullCircleDeg /
                 Math.Max(1, config.stepsPerRevolution))
            );

            if (!isMoving)
            {
                isMoving = true;
                motionChanged = true;
                speedChanged = true;
            }

            rpm = ComputeNominalRpm();
            return true;
        }

        public bool StopMotion(out bool speedChanged)
        {
            speedChanged = isMoving;

            if (!isMoving)
                return false;

            isMoving = false;
            return true;
        }

        private float ComputeNominalRpm()
        {
            if (!isMoving || config.stepFrequency <= 0f)
                return 0f;

            float stepsPerSecond =
                config.stepFrequency / StepperMotorModelConstants.PhaseDivisor;

            return (stepsPerSecond * 60f) /
                   Math.Max(1, config.stepsPerRevolution);
        }

        private static float NormalizeAngle(float angle)
        {
            angle %= StepperMotorModelConstants.FullCircleDeg;

            if (angle < 0f)
                angle += StepperMotorModelConstants.FullCircleDeg;

            return angle;
        }
    }
}