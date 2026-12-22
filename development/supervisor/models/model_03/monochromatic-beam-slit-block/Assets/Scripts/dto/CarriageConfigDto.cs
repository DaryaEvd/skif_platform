using System;
using UnityEngine;

namespace BeamSlitBlockMonochromaticBeam
{
    [Serializable]
    public class CarriageConfigDto
    {
        public float mmPerRevolution = 0.4f;
        public float startAngleOffset = 0f;
        public Vector3 moveAxis = Vector3.right;
    }
}
