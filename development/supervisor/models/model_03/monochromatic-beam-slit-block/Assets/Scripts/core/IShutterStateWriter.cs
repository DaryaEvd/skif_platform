namespace BeamSlitBlockMonochromaticBeam
{
    public interface IShutterStateWriter
    {
        void ApplyDelta(int motorId, float deltaMm);
    }
}
