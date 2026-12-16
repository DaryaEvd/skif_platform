using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace BeamSlitBlockMonochromaticBeam
{
    public static class UnityUiEquipmentDataSourceConstants
    {
        public const string DefaultSourceName = "UnityUI";
        public const string DefaultCommandName = "SetTargetPosition";
        public const string DefaultDetails = "Command emitted by Unity UI data source.";
    }

    public class UnityUiEquipmentDataSource : IEquipmentDataSource
    {
        private readonly ShutterView shutterView;
        private readonly string sourceName;
        private readonly ExpandController[] expandControllers;

        public event Action<EquipmentCommandDto> CommandRequested;

        public UnityUiEquipmentDataSource(
            UIDocument uiDocument,
            ShutterView shutterView,
            string sourceName = UnityUiEquipmentDataSourceConstants.DefaultSourceName,
            ExpandController[] expandControllers = null)
        {
            this.shutterView = shutterView;
            this.sourceName = sourceName;
            this.expandControllers = expandControllers;

            this.shutterView?.Initialize(uiDocument, OnWriteRequested);
        }

        public void PublishState(ShutterStateSnapshotDto snapshot)
        {
            if (snapshot == null || shutterView == null || !shutterView.IsInitialized)
                return;

            shutterView.SetMotorMoving(1, snapshot.m1IsMoving);
            shutterView.SetMotorMoving(2, snapshot.m2IsMoving);
            shutterView.SetMotorMoving(3, snapshot.m3IsMoving);
            shutterView.SetMotorMoving(4, snapshot.m4IsMoving);
        }

        private void OnWriteRequested(int motorId)
        {
            if (expandControllers != null)
            {
                for (int i = 0; i < expandControllers.Length; i++)
                {
                    ExpandController ec = expandControllers[i];
                    if (ec != null && ec.IsExpanded)
                        return;
                }
            }

            if (shutterView == null ||
                !shutterView.TryGetTargetPositionMm(motorId, out float targetMm))
            {
                return;
            }

            EquipmentCommandDto command = new EquipmentCommandDto
            {
                commandName = UnityUiEquipmentDataSourceConstants.DefaultCommandName,
                motorId = motorId,
                targetPositionMm = targetMm,
                source = sourceName,
                timestampUtc = DateTime.UtcNow.ToString("O"),
                result = EquipmentCommandResult.Pending,
                details = UnityUiEquipmentDataSourceConstants.DefaultDetails
            };

            CommandRequested?.Invoke(command);
        }
    }
}