using System;
using UnityEngine;

// TODO: implement in future...
namespace BeamSlitBlockMonochromaticBeam
{
    public class ProductionEquipmentDataSource : EquipmentDataSourceBehaviour
    {
        private ShutterStateSnapshotDto lastSnapshot;

        public override void PublishState(ShutterStateSnapshotDto snapshot)
        {
            lastSnapshot = snapshot;
            // Production transport publishing goes here (MQTT/OPC UA/REST/etc).
        }

        public void OnExternalCommandReceived(string source, int motorId, float targetPositionMm)
        {
            EquipmentCommandDto command = new EquipmentCommandDto
            {
                commandName = "SetTargetPosition",
                motorId = motorId,
                targetPositionMm = targetPositionMm,
                source = string.IsNullOrEmpty(source) ? "ProductionSource" : source,
                timestampUtc = DateTime.UtcNow.ToString("O"),
                result = EquipmentCommandResult.Pending,
                details = "Command received by production adapter."
            };

            RaiseCommandRequested(command);
        }

        public ShutterStateSnapshotDto GetLastSnapshot()
        {
            return lastSnapshot;
        }
    }
}
