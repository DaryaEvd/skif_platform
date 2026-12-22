namespace BeamSlitBlockMonochromaticBeam
{
    public class ExternalTelemetryDataSourceAdapter : EquipmentDataSourceBehaviour
    {
        private ShutterStateSnapshotDto lastSnapshot;

        public override void PublishState(ShutterStateSnapshotDto snapshot)
        {
            lastSnapshot = snapshot;
        }

        public void InjectCommand(EquipmentCommandDto command)
        {
            if (command == null)
            {
                return;
            }

            RaiseCommandRequested(command);
        }

        public ShutterStateSnapshotDto GetLastSnapshot()
        {
            return lastSnapshot;
        }
    }
}
