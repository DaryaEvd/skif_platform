using System;
using System.Collections.Generic;
using UnityEngine;

namespace BeamSlitBlockMonochromaticBeam
{
    public static class ShutterStateModelConstants
    {
        public const float PositionToleranceRatio = 0.02f;
        public const float Epsilon = 1e-6f;

        public const string CommandName = "SetTargetPosition";
        public const string AcceptedDetails = "Command accepted by ShutterStateModel.";
    }

    [Serializable]
    public class ShutterStateModel
    {
        public EquipmentState equipmentState = EquipmentState.Unknown;
        public EquipmentPositionState positionState = EquipmentPositionState.Unknown;

        private readonly Dictionary<int, ShutterAxisState> axes = new();

        public void InitializeAxis(int motorId, float minPositionMm, float maxPositionMm)
        {
            if (!axes.TryGetValue(motorId, out ShutterAxisState axis))
            {
                axis = new ShutterAxisState { motorId = motorId };
                axes[motorId] = axis;
            }

            axis.minPositionMm = minPositionMm;
            axis.maxPositionMm = maxPositionMm;
            axis.targetPositionMm = 0f;
            axis.actualPositionMm = 0f;
            axis.isMoving = false;

            if (equipmentState == EquipmentState.Unknown)
                equipmentState = EquipmentState.Ready;

            RecalculatePositionState();
        }

        public bool TryCreateMoveCommand(
            int motorId,
            float targetPositionMm,
            string source,
            out EquipmentCommandDto command,
            out string rejectionReason)
        {
            command = null;
            rejectionReason = null;

            if (!axes.TryGetValue(motorId, out ShutterAxisState axis))
            {
                rejectionReason = $"Motor {motorId} is not configured.";
                return false;
            }

            if (equipmentState == EquipmentState.Blocked || equipmentState == EquipmentState.Fault)
            {
                rejectionReason = $"Command blocked because equipment state is {equipmentState}.";
                return false;
            }

            if (!axis.IsInsideRange(targetPositionMm))
            {
                rejectionReason =
                    $"Target position {targetPositionMm:F2} mm is outside [{axis.minPositionMm:F2}, {axis.maxPositionMm:F2}] mm.";
                return false;
            }

            axis.targetPositionMm = targetPositionMm;

            command = new EquipmentCommandDto
            {
                commandName = ShutterStateModelConstants.CommandName,
                motorId = motorId,
                targetPositionMm = targetPositionMm,
                source = source,
                timestampUtc = DateTime.UtcNow.ToString("O"),
                result = EquipmentCommandResult.Accepted,
                details = ShutterStateModelConstants.AcceptedDetails
            };

            return true;
        }

        public ShutterAxisState GetAxisState(int motorId)
        {
            axes.TryGetValue(motorId, out ShutterAxisState axis);
            return axis;
        }

        public float GetActualPositionMm(int motorId)
        {
            return axes.TryGetValue(motorId, out ShutterAxisState axis)
                ? axis.actualPositionMm
                : 0f;
        }

        public void MarkMovementStarted(int motorId)
        {
            if (!axes.TryGetValue(motorId, out ShutterAxisState axis))
                return;

            axis.isMoving = true;
            equipmentState = EquipmentState.Moving;
        }

        public void MarkMovementCompleted(int motorId)
        {
            if (!axes.TryGetValue(motorId, out ShutterAxisState axis))
                return;

            axis.isMoving = false;
            equipmentState = AnyAxisMoving()
                ? EquipmentState.Moving
                : EquipmentState.Ready;

            RecalculatePositionState();
        }

        public void ApplyPositionDelta(int motorId, float deltaMm)
        {
            if (!axes.TryGetValue(motorId, out ShutterAxisState axis))
                return;

            axis.actualPositionMm += deltaMm;
            RecalculatePositionState();
        }

        public void MarkBlocked(string reason)
        {
            equipmentState = EquipmentState.Blocked;
        }

        public void MarkFault(string reason)
        {
            equipmentState = EquipmentState.Fault;
        }

        public void ResetFaultOrBlock()
        {
            equipmentState = EquipmentState.Ready;
        }

        public void EmergencyStop()
        {
            foreach (ShutterAxisState axis in axes.Values)
            {
                axis.isMoving = false;
            }

            equipmentState = EquipmentState.Ready;
            RecalculatePositionState();
        }

        private bool AnyAxisMoving()
        {
            foreach (ShutterAxisState axis in axes.Values)
            {
                if (axis.isMoving)
                    return true;
            }

            return false;
        }

        private void RecalculatePositionState()
        {
            if (axes.Count == 0)
            {
                positionState = EquipmentPositionState.Unknown;
                return;
            }

            bool allClosed = true;
            bool allOpen = true;

            foreach (ShutterAxisState axis in axes.Values)
            {
                float range = Mathf.Max(0f, axis.maxPositionMm - axis.minPositionMm);

                if (range <= ShutterStateModelConstants.Epsilon)
                    continue;

                float tolerance = range * ShutterStateModelConstants.PositionToleranceRatio;

                bool isClosed = axis.actualPositionMm <= axis.minPositionMm + tolerance;
                bool isOpen = axis.actualPositionMm >= axis.maxPositionMm - tolerance;

                if (!isClosed)
                    allClosed = false;

                if (!isOpen)
                    allOpen = false;
            }

            if (allClosed)
                positionState = EquipmentPositionState.Closed;
            else if (allOpen)
                positionState = EquipmentPositionState.Open;
            else
                positionState = EquipmentPositionState.PartiallyOpen;
        }
    }
}