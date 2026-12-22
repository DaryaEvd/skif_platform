using System;
using UnityEngine;

namespace BeamSlitBlockMonochromaticBeam
{
    public static class DemoEquipmentDataSourceConstants
    {
        public const string DefaultCommandName = "SetTargetPosition";
        public const string DefaultSourceName = "DemoSource";
        public const string DefaultDetails = "Demo data source command.";
    }

    public class DemoEquipmentDataSource : EquipmentDataSourceBehaviour
    {
        [Header("Demo command emission")]
        [SerializeField] private int motorId = 1;
        [SerializeField] private float targetPositionMm = 10f;
        [SerializeField] private string sourceName = DemoEquipmentDataSourceConstants.DefaultSourceName;

        private ShutterStateSnapshotDto lastSnapshot;

        public override void PublishState(ShutterStateSnapshotDto snapshot)
        {
            lastSnapshot = snapshot;
        }

        [ContextMenu("Emit Demo Command")]
        public void EmitDemoCommand()
        {
            EquipmentCommandDto command = new EquipmentCommandDto
            {
                commandName = DemoEquipmentDataSourceConstants.DefaultCommandName,
                motorId = motorId,
                targetPositionMm = targetPositionMm,
                source = sourceName,
                timestampUtc = DateTime.UtcNow.ToString("O"),
                result = EquipmentCommandResult.Pending,
                details = DemoEquipmentDataSourceConstants.DefaultDetails
            };

            RaiseCommandRequested(command);
        }

        public ShutterStateSnapshotDto GetLastSnapshot()
        {
            return lastSnapshot;
        }
    }
}