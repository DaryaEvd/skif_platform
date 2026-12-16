using System;

namespace BeamSlitBlockMonochromaticBeam
{
    [Serializable]
    public class EquipmentCommandDto
    {
        public string commandName;
        public int motorId;
        public float targetPositionMm;
        public string source;
        public string timestampUtc;
        public EquipmentCommandResult result;
        public string details;
    }
    }