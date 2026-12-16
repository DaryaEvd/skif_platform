using System;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

namespace BeamSlitBlockMonochromaticBeam
{
    public static class EquipmentObjectIdAutoAssignerConstants
    {
        public const bool IncludeInactiveDefault = true;
        public const bool AssignOnEnableDefault = true;
        public const bool OnlyMissingDefault = true;
    }

    [ExecuteAlways]
    [DisallowMultipleComponent]
    public class EquipmentObjectIdAutoAssigner : MonoBehaviour
    {
        [SerializeField] private bool includeInactive = EquipmentObjectIdAutoAssignerConstants.IncludeInactiveDefault;
        [SerializeField] private bool assignOnEnable = EquipmentObjectIdAutoAssignerConstants.AssignOnEnableDefault;
        [SerializeField] private bool onlyMissing = EquipmentObjectIdAutoAssignerConstants.OnlyMissingDefault;

        private void OnEnable()
        {
            if (!assignOnEnable)
                return;

            AssignIdsToHierarchy();
        }

        [ContextMenu("Assign Equipment IDs To Hierarchy")]
        public void AssignIdsToHierarchy()
        {
            Transform[] allTransforms = GetComponentsInChildren<Transform>(includeInactive);

            foreach (Transform current in allTransforms)
            {
                GameObject target = current.gameObject;
                EquipmentObjectId idComponent = target.GetComponent<EquipmentObjectId>();

                if (idComponent == null)
                {
                    idComponent = target.AddComponent<EquipmentObjectId>();
                }

                if (!onlyMissing || string.IsNullOrWhiteSpace(idComponent.ObjectId))
                {
                    idComponent.EnsureId();
                }

#if UNITY_EDITOR
                EditorUtility.SetDirty(idComponent);
#endif
            }

#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                EditorSceneManager.MarkSceneDirty(gameObject.scene);
            }
#endif
        }
    }
}