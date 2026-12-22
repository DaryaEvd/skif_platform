using System;

namespace BeamSlitBlockMonochromaticBeam
{
    [Serializable]
    public class ShutterStateSnapshotDto
    {
        public EquipmentState equipmentState;
        public EquipmentPositionState positionState;

        public float m1ActualPositionMm;
        public float m2ActualPositionMm;
        public float m3ActualPositionMm;
        public float m4ActualPositionMm;

        public bool m1IsMoving;
        public bool m2IsMoving;
        public bool m3IsMoving;
        public bool m4IsMoving;
    }
    }