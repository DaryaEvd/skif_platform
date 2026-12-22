using System;

namespace BeamSlitBlockMonochromaticBeam
{
    [Serializable]
    public class BeamComponentStateDto
    {
        public string componentId;
        public float lower;
        public float upper;
        public float left;
        public float right;
        public float length;
        public float width;
        public float height;
    }
}