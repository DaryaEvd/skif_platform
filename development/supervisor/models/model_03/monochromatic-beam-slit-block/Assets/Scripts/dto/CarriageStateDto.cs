using System;
using UnityEngine;

namespace BeamSlitBlockMonochromaticBeam
{
    [Serializable]
    public class CarriageStateDto
    {
        public string componentId;
        public Vector3 localPosition;
        public Vector3 delta;
    }
}
