using UnityEngine;

namespace BeamSlitBlockMonochromaticBeam
{
    public static class LimitSwitchConstants
    {
        public const int DefaultPinNumber = 11;
        public const string DefaultSwitchId = "SW M1";

        public const bool DefaultActiveOnEnter = false;

        public const float DistanceEpsilonMultiplier = 1f;
    }

    public class LimitSwitch : MonoBehaviour
    {
        [SerializeField] private SubD15Port subDPort;
        [SerializeField] private int pinNumber = LimitSwitchConstants.DefaultPinNumber;
        [SerializeField] private GameObject targetObject;
        [SerializeField] private string switchId = LimitSwitchConstants.DefaultSwitchId;
        [SerializeField] private bool activeOnEnter = LimitSwitchConstants.DefaultActiveOnEnter;

        private bool isActivated;
        private Collider myCollider;

        public bool IsActivated => isActivated;

        private void Start()
        {
            myCollider = GetComponent<Collider>();

            if (myCollider == null)
            {
                Debug.LogError($"{switchId}: No Collider");
            }

            if (targetObject == null)
            {
                Debug.LogError($"{switchId}: targetObject not assigned");
            }
        }

        private void Update()
        {
            if (targetObject == null || myCollider == null)
                return;

            bool isIntersecting = CheckIntersection();

            if (isIntersecting != isActivated)
            {
                SetActivated(isIntersecting);
            }
        }

        private bool CheckIntersection()
        {
            Collider targetCollider = targetObject.GetComponent<Collider>();

            if (targetCollider == null)
                return false;

            if (!myCollider.bounds.Intersects(targetCollider.bounds))
                return false;

            Vector3 direction = targetCollider.bounds.center - myCollider.bounds.center;
            float distance = direction.magnitude;

            float threshold =
                myCollider.bounds.extents.magnitude +
                targetCollider.bounds.extents.magnitude;

            return distance < threshold * LimitSwitchConstants.DistanceEpsilonMultiplier;
        }

        private void SetActivated(bool activated)
        {
            isActivated = activated;
            bool signal = activeOnEnter ? isActivated : !isActivated;

            if (subDPort != null)
            {
                subDPort.SetPin(pinNumber, signal);
                Debug.Log($"{switchId}: {(isActivated ? "ACTIVATED" : "DEACTIVATED")} -> Pin {pinNumber} = {(signal ? "HIGH" : "LOW")}");
            }
        }

        private void OnDestroy()
        {
            if (subDPort != null)
            {
                subDPort.SetPin(pinNumber, false);
            }
        }
    }
}