using System;
using UnityEngine;

namespace BeamSlitBlockMonochromaticBeam
{
    public static class EquipmentObjectIdConstants
    {
        public const string GuidFormat = "D";
        public const string EmptyIdError = "EquipmentObjectId cannot be null or empty.";
    }

    [DisallowMultipleComponent]
    public class EquipmentObjectId : MonoBehaviour
    {
        [SerializeField] private string objectId;

        public string ObjectId => objectId;

        public void EnsureId()
        {
            if (!string.IsNullOrWhiteSpace(objectId))
                return;

            objectId = Guid.NewGuid().ToString(EquipmentObjectIdConstants.GuidFormat);
        }

        public void SetId(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException(EquipmentObjectIdConstants.EmptyIdError, nameof(value));

            objectId = value;
        }

        public static bool TryGetObjectId(GameObject target, out string id)
        {
            id = null;

            if (target == null)
                return false;

            if (!target.TryGetComponent(out EquipmentObjectId equipmentObjectId))
                return false;

            id = equipmentObjectId.ObjectId;

            return !string.IsNullOrWhiteSpace(id);
        }
    }
}