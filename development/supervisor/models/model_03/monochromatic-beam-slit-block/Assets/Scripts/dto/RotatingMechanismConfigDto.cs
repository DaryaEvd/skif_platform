using System;
using UnityEngine;

namespace BeamSlitBlockMonochromaticBeam
{
    [Serializable]
    public class RotatingMechanismConfigDto
    {
        public Vector3 rotationAxis = Vector3.forward;
        public float visualSmoothing = 20f;
    }
}
