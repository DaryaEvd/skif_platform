using UnityEngine;

namespace BeamSlitBlockMonochromaticBeam
{
    public class RotatingMechanismModel
    {
        private readonly RotatingMechanismConfigDto config;
        private float currentVisualAngle;

        public RotatingMechanismModel(RotatingMechanismConfigDto config)
        {
            this.config = config ?? new RotatingMechanismConfigDto();
        }

        public float UpdateAngle(float targetAngle, float deltaTime)
        {
            float delta = Mathf.DeltaAngle(currentVisualAngle, targetAngle);
            float step = delta * deltaTime * config.visualSmoothing;
            currentVisualAngle += step;
            return currentVisualAngle;
        }
    }
}