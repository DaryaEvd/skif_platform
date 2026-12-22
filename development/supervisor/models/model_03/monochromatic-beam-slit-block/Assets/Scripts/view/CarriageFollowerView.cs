using UnityEngine;

namespace BeamSlitBlockMonochromaticBeam
{
    public class CarriageFollowerView : MonoBehaviour
    {
        public void ApplyWorldDelta(Transform target, Vector3 worldDelta)
        {
            if (target == null)
            {
                return;
            }

            target.position += worldDelta;
        }
    }
}