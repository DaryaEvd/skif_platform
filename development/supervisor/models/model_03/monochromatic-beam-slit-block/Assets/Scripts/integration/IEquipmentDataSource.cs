using System;

namespace BeamSlitBlockMonochromaticBeam
{
    public interface IEquipmentDataSource
    {
        event Action<EquipmentCommandDto> CommandRequested;
        void PublishState(ShutterStateSnapshotDto snapshot);
    }
}