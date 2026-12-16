using UnityEngine;

namespace BeamSlitBlockMonochromaticBeam
{
    public static class BeamViewConstants
    {
        public const float DefaultScale = 1f;
        public const float MinIntensity = 0f;
    }

    public class BeamView : MonoBehaviour
    {
        private Vector3 basePosition;
        private bool initialized;

        private void Awake()
        {
            InitializeBasePosition();
        }

        public void InitializeBasePosition()
        {
            basePosition = transform.localPosition;
            initialized = true;
        }

        public void Apply(BeamStateDto state)
        {
            if (state == null)
                return;

            if (!initialized)
                InitializeBasePosition();

            transform.localScale = new Vector3(state.width, state.length, state.height);

            Vector3 position = basePosition;
            position.x += state.centerOffsetX;
            position.z += state.centerOffsetZ;
            transform.localPosition = position;

            gameObject.SetActive(state.hasBeam && state.intensity > BeamViewConstants.MinIntensity);
        }
    }
}