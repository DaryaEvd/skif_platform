using System;
using System.Collections.Generic;

namespace BeamSlitBlockMonochromaticBeam
{
    [Serializable]
    public class EquipmentSystemSnapshotDto
    {
        public ShutterStateSnapshotDto shutter;
        public List<StepperMotorStateDto> stepperMotors = new List<StepperMotorStateDto>();
        public List<RotatingMechanismStateDto> rotatingMechanisms = new List<RotatingMechanismStateDto>();
        public List<CarriageStateDto> carriages = new List<CarriageStateDto>();
        public List<BeamComponentStateDto> beams = new List<BeamComponentStateDto>();
    }
}
