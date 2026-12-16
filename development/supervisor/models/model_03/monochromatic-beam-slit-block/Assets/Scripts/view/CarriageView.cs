using UnityEngine;

namespace BeamSlitBlockMonochromaticBeam
{
    public class CarriageView : MonoBehaviour
    {
        public void ApplyLocalPosition(Transform target, Vector3 localPosition)
        {
            if (target == null)
            {
                return;
            }

            target.localPosition = localPosition;
        }
    }
}