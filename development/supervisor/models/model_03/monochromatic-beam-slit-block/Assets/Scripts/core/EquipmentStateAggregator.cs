using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace BeamSlitBlockMonochromaticBeam
{
    public static class EquipmentStateAggregatorConstants
    {
        public const string UnknownKey = "__unknown__";
        public const int DefaultStringBuilderCapacity = 1024;
    }

    public class EquipmentStateAggregator
    {
        private ShutterStateSnapshotDto shutterSnapshot;

        private readonly Dictionary<string, StepperMotorStateDto> stepperStates = new();
        private readonly Dictionary<string, RotatingMechanismStateDto> rotatingStates = new();
        private readonly Dictionary<string, CarriageStateDto> carriageStates = new();
        private readonly Dictionary<string, BeamComponentStateDto> beamStates = new();

        public event Action<ShutterStateSnapshotDto> AggregatedStateChanged;
        public event Action<EquipmentSystemSnapshotDto> SystemSnapshotChanged;

        public void UpdateShutterState(ShutterStateSnapshotDto snapshot)
        {
            if (snapshot == null) return;

            shutterSnapshot = snapshot;
            AggregatedStateChanged?.Invoke(shutterSnapshot);
            PublishSystemSnapshot();
        }

        public void UpdateStepperState(StepperMotorStateDto snapshot)
        {
            if (snapshot == null) return;

            stepperStates[GetKey(snapshot.componentId)] = snapshot;
            PublishSystemSnapshot();
        }

        public void UpdateRotatingMechanismState(RotatingMechanismStateDto snapshot)
        {
            if (snapshot == null) return;

            rotatingStates[GetKey(snapshot.componentId)] = snapshot;
            PublishSystemSnapshot();
        }

        public void UpdateCarriageState(CarriageStateDto snapshot)
        {
            if (snapshot == null) return;

            carriageStates[GetKey(snapshot.componentId)] = snapshot;
            PublishSystemSnapshot();
        }

        public void UpdateBeamState(BeamComponentStateDto snapshot)
        {
            if (snapshot == null) return;

            beamStates[GetKey(snapshot.componentId)] = snapshot;
            PublishSystemSnapshot();
        }

        private void PublishSystemSnapshot()
        {
            var snapshot = new EquipmentSystemSnapshotDto
            {
                shutter = shutterSnapshot
            };

            snapshot.stepperMotors.AddRange(stepperStates.Values);
            snapshot.rotatingMechanisms.AddRange(rotatingStates.Values);
            snapshot.carriages.AddRange(carriageStates.Values);
            snapshot.beams.AddRange(beamStates.Values);

            SystemSnapshotChanged?.Invoke(snapshot);
        }

        private static string GetKey(string componentId)
        {
            return string.IsNullOrEmpty(componentId)
                ? EquipmentStateAggregatorConstants.UnknownKey
                : componentId;
        }
    }
}