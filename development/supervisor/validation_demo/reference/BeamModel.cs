using UnityEngine;

namespace BeamSlitBlockMonochromaticBeam
{
    public static class BeamModelConstants
    {
        public const float MinValue = 0f;
        public const float MmToMeters = 1000f;
        public const float Half = 0.5f;
    }

    public class BeamModel
    {
        private readonly BeamStateDto state;

        public BeamModel(float lower, float upper, float left, float right, float length)
        {
            state = new BeamStateDto
            {
                lower = Mathf.Max(BeamModelConstants.MinValue, lower),
                upper = Mathf.Max(BeamModelConstants.MinValue, upper),
                left = Mathf.Max(BeamModelConstants.MinValue, left),
                right = Mathf.Max(BeamModelConstants.MinValue, right),
                length = Mathf.Max(BeamModelConstants.MinValue, length)
            };

            RecalculateDerivedValues();
        }

        public BeamStateDto GetStateSnapshot()
        {
            return new BeamStateDto
            {
                hasBeam = state.hasBeam,
                intensity = state.intensity,
                lower = state.lower,
                upper = state.upper,
                left = state.left,
                right = state.right,
                length = state.length,
                width = state.width,
                height = state.height,
                centerOffsetX = state.centerOffsetX,
                centerOffsetZ = state.centerOffsetZ
            };
        }

        public void SetSides(float lowerMm, float upperMm, float leftMm, float rightMm)
        {
            state.lower = Mathf.Max(BeamModelConstants.MinValue, lowerMm) / BeamModelConstants.MmToMeters;
            state.upper = Mathf.Max(BeamModelConstants.MinValue, upperMm) / BeamModelConstants.MmToMeters;
            state.left = Mathf.Max(BeamModelConstants.MinValue, leftMm) / BeamModelConstants.MmToMeters;
            state.right = Mathf.Max(BeamModelConstants.MinValue, rightMm) / BeamModelConstants.MmToMeters;

            RecalculateDerivedValues();
        }

        public void SetLower(float value)
        {
            state.lower = Mathf.Max(BeamModelConstants.MinValue, value);
            RecalculateDerivedValues();
        }

        public void SetUpper(float value)
        {
            state.upper = Mathf.Max(BeamModelConstants.MinValue, value);
            RecalculateDerivedValues();
        }

        public void SetLeft(float value)
        {
            state.left = Mathf.Max(BeamModelConstants.MinValue, value);
            RecalculateDerivedValues();
        }

        public void SetRight(float value)
        {
            state.right = Mathf.Max(BeamModelConstants.MinValue, value);
            RecalculateDerivedValues();
        }

        public void SetLength(float value)
        {
            state.length = Mathf.Max(BeamModelConstants.MinValue, value);
            RecalculateDerivedValues();
        }

        public void SetFromMotorStatesMm(float m1Mm, float m2Mm, float m3Mm, float m4Mm, float baseApertureMeters)
        {
            float lower = baseApertureMeters + m1Mm;
            float upper = baseApertureMeters + m2Mm;
            float left = baseApertureMeters + m3Mm;
            float right = baseApertureMeters + m4Mm;

            SetSides(lower, upper, left, right);
        }

        public void ApplyFollowerDelta(BeamApertureSide side, float delta)
        {
            switch (side)
            {
                case BeamApertureSide.Right:
                    state.right = Mathf.Max(BeamModelConstants.MinValue, state.right + delta);
                    break;

                case BeamApertureSide.Left:
                    state.left = Mathf.Max(BeamModelConstants.MinValue, state.left - delta);
                    break;

                case BeamApertureSide.Up:
                    state.upper = Mathf.Max(BeamModelConstants.MinValue, state.upper + delta);
                    break;

                case BeamApertureSide.Down:
                    state.lower = Mathf.Max(BeamModelConstants.MinValue, state.lower - delta);
                    break;
            }

            RecalculateDerivedValues();
        }

        public void SetHasBeam(bool hasBeam)
        {
            state.hasBeam = hasBeam;
        }

        public void SetIntensity(float intensity)
        {
            state.intensity = Mathf.Max(BeamModelConstants.MinValue, intensity);
        }

        public void ApplyLimit(BeamStateDto limit)
        {
            if (limit == null)
                return;

            state.lower = Mathf.Min(state.lower, limit.lower);
            state.upper = Mathf.Min(state.upper, limit.upper);
            state.left = Mathf.Min(state.left, limit.left);
            state.right = Mathf.Min(state.right, limit.right);
            state.length = Mathf.Min(state.length, limit.length);

            RecalculateDerivedValues();
        }

        private void RecalculateDerivedValues()
        {
            state.width = Mathf.Max(BeamModelConstants.MinValue, state.left + state.right);
            state.height = Mathf.Max(BeamModelConstants.MinValue, state.lower + state.upper);

            state.centerOffsetX = (state.right - state.left) * BeamModelConstants.Half;
            state.centerOffsetZ = (state.upper - state.lower) * BeamModelConstants.Half;
        }
    }
}