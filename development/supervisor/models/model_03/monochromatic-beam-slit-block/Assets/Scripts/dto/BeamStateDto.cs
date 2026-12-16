using System;

namespace BeamSlitBlockMonochromaticBeam
{
    [Serializable]
    public class BeamStateDto
    {
        public bool hasBeam = true;
        public float intensity = 1f;
        public float lower = 0f;
        public float upper = 0f;
        public float left = 0f;
        public float right = 0f;
        public float length = 2f;
        public float width = 0f;
        public float height = 0f;
        public float centerOffsetX = 0f;
        public float centerOffsetZ = 0f;
    }
}
