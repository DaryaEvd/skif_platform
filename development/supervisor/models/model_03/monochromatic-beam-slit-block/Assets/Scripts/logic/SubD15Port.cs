using UnityEngine;

namespace BeamSlitBlockMonochromaticBeam
{
    public static class SubD15PortConstants
    {
        public const int PinCount = 15;
        public const int MinPin = 1;
        public const int MaxPin = 15;

        public const int Motor0BasePin = 1;
        public const int Motor1BasePin = 5;

        public const int MinPhase = 0;
        public const int MaxPhase = 3;
    }

    public class SubD15Port : MonoBehaviour
    {
        [SerializeField] private bool[] pins = new bool[SubD15PortConstants.PinCount];

        public System.Action<int, int> OnPhaseChanged;

        private static readonly int[,] phases = new int[,]
        {
            {1, 0, 1, 0},
            {0, 1, 1, 0},
            {0, 1, 0, 1},
            {1, 0, 0, 1}
        };

        public void SetMotorPhase(int motorIndex, int phase)
        {
            if (phase < SubD15PortConstants.MinPhase || phase > SubD15PortConstants.MaxPhase)
                return;

            int basePin =
                motorIndex == 0
                    ? SubD15PortConstants.Motor0BasePin
                    : SubD15PortConstants.Motor1BasePin;

            pins[basePin - 1] = phases[phase, 0] == 1;
            pins[basePin + 0] = phases[phase, 1] == 1;
            pins[basePin + 1] = phases[phase, 2] == 1;
            pins[basePin + 2] = phases[phase, 3] == 1;

            OnPhaseChanged?.Invoke(motorIndex, phase);
        }

        public void SetPin(int pinNumber, bool state)
        {
            if (pinNumber < SubD15PortConstants.MinPin || pinNumber > SubD15PortConstants.MaxPin)
                return;

            pins[pinNumber - 1] = state;
        }

        public bool GetPin(int pinNumber)
        {
            if (pinNumber < SubD15PortConstants.MinPin || pinNumber > SubD15PortConstants.MaxPin)
                return false;

            return pins[pinNumber - 1];
        }
    }
}