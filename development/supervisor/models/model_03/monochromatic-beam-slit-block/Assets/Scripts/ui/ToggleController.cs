using UnityEngine;
using UnityEngine.UI;
namespace BeamSlitBlockMonochromaticBeam
{
    public class ToggleController : MonoBehaviour
    {
        [Header("Target Objects")]
        public ExpandAndReturn[] targets;

        [Header("UI Toggle")]
        public Toggle uiToggle;

        void Start()
        {
            if (uiToggle != null)
            {
                uiToggle.onValueChanged.AddListener(OnToggleChanged);

                OnToggleChanged(uiToggle.isOn);
            }
        }
        private void OnToggleChanged(bool isOn)
        {
            foreach (var obj in targets)
            {
                if (obj == null) continue;

                if (isOn)
                    obj.Expand();
                else
                    obj.ReturnToOriginal();
            }
        }

        private void OnDestroy()
        {
            if (uiToggle != null)
                uiToggle.onValueChanged.RemoveListener(OnToggleChanged);
        }
    }
    }