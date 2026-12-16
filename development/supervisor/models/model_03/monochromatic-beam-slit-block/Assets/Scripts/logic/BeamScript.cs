using UnityEngine;

namespace BeamSlitBlockMonochromaticBeam
{
    public static class BeamScriptConstants
    {
        public const string DefaultComponentId = "Beam";
        public const float DefaultSideValue = 0.01f;
        public const float DefaultLength = 2f;
        public const float DefaultBaseApertureMeters = 0f;
    }

    public class BeamScript : MonoBehaviour
    {
        [SerializeField] private string componentId = BeamScriptConstants.DefaultComponentId;

        [SerializeField] private float lower = BeamScriptConstants.DefaultSideValue;
        [SerializeField] private float upper = BeamScriptConstants.DefaultSideValue;
        [SerializeField] private float left = BeamScriptConstants.DefaultSideValue;
        [SerializeField] private float right = BeamScriptConstants.DefaultSideValue;

        [SerializeField] private float length = BeamScriptConstants.DefaultLength;

        [SerializeField] private BeamScript limitBeam;

        [SerializeField] private float baseApertureMeters = BeamScriptConstants.DefaultBaseApertureMeters;

        private BeamModel model;
        private BeamView view;

        public System.Action<BeamComponentStateDto> OnStateChanged;

        public float Lower => lower;
        public float Upper => upper;
        public float Left => left;
        public float Right => right;

        private void Awake()
        {
            model = new BeamModel(lower, upper, left, right, length);

            view = GetComponent<BeamView>();
            if (view == null)
                view = gameObject.AddComponent<BeamView>();

            ApplyModelToView();
        }

        public void SetFromMotorStatesMm(float m1Mm, float m2Mm, float m3Mm, float m4Mm)
        {
            model.SetFromMotorStatesMm(m1Mm, m2Mm, m3Mm, m4Mm, baseApertureMeters);
            ApplyLimit();
            ApplyModelToView();
        }

        public void ApplyFollowerDelta(BeamApertureSide side, Vector3 delta)
        {
            float scalar =
                side == BeamApertureSide.Left || side == BeamApertureSide.Right
                    ? delta.x
                    : delta.y;

            model.ApplyFollowerDelta(side, scalar);
            ApplyLimit();
            ApplyModelToView();
        }

        public BeamStateDto GetStateSnapshot()
        {
            return model.GetStateSnapshot();
        }

        private void ApplyLimit()
        {
            if (limitBeam == null)
                return;

            model.ApplyLimit(limitBeam.GetStateSnapshot());
        }

        private void ApplyModelToView()
        {
            BeamStateDto state = model.GetStateSnapshot();

            lower = state.lower;
            upper = state.upper;
            left = state.left;
            right = state.right;
            length = state.length;

            view.Apply(state);

            OnStateChanged?.Invoke(new BeamComponentStateDto
            {
                componentId = componentId,
                lower = state.lower,
                upper = state.upper,
                left = state.left,
                right = state.right,
                length = state.length,
                width = state.width,
                height = state.height
            });
        }
    }
}