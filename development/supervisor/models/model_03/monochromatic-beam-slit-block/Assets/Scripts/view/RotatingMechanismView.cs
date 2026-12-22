using UnityEngine;

namespace BeamSlitBlockMonochromaticBeam
{
    public static class RotatingMechanismViewConstants
    {
        public const float DefaultAngle = 0f;
    }

    public class RotatingMechanismView : MonoBehaviour
    {
        private Quaternion initialRotation;
        private Vector3 rotationCenter;
        private Vector3 baseOffset;
        private bool initialized;

        public void Initialize(Transform rotatingPart)
        {
            if (rotatingPart == null)
                return;

            rotationCenter = CalculateGeometricCenter(rotatingPart);
            initialRotation = rotatingPart.rotation;
            baseOffset = rotatingPart.position - rotationCenter;
            initialized = true;
        }

        public void Apply(Transform rotatingPart, Vector3 localAxis, float angle)
        {
            if (rotatingPart == null)
                return;

            if (!initialized)
                Initialize(rotatingPart);

            Quaternion rot = Quaternion.AngleAxis(
                angle,
                rotatingPart.TransformDirection(localAxis)
            );

            Vector3 offset = rot * baseOffset;

            rotatingPart.position = rotationCenter + offset;
            rotatingPart.rotation = initialRotation * rot;
        }

        private static Vector3 CalculateGeometricCenter(Transform target)
        {
            Renderer[] renderers = target.GetComponentsInChildren<Renderer>();

            if (renderers.Length == 0)
                return target.position;

            Bounds bounds = renderers[0].bounds;

            foreach (Renderer renderer in renderers)
            {
                bounds.Encapsulate(renderer.bounds);
            }

            return bounds.center;
        }
    }
}