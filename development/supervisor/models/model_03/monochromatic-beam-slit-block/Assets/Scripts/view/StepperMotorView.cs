using UnityEngine;

namespace BeamSlitBlockMonochromaticBeam
{
    public class StepperMotorView : MonoBehaviour
    {
        [SerializeField] private float currentAngle;
        [SerializeField] private float currentRpm;
        [SerializeField] private bool isMoving;

        public void Apply(float angle, float rpm, bool moving)
        {
            currentAngle = angle;
            currentRpm = rpm;
            isMoving = moving;
        }
    }
}