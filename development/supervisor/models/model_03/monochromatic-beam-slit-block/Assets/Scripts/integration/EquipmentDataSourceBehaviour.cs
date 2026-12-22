using System;
using UnityEngine;

namespace BeamSlitBlockMonochromaticBeam
{
    public abstract class EquipmentDataSourceBehaviour : MonoBehaviour, IEquipmentDataSource
    {
        public event Action<EquipmentCommandDto> CommandRequested;

        public abstract void PublishState(ShutterStateSnapshotDto snapshot);

        protected void RaiseCommandRequested(EquipmentCommandDto command)
        {
            CommandRequested?.Invoke(command);
        }
    }
    }