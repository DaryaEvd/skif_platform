using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace BeamSlitBlockMonochromaticBeam
{
    public class ClearTextAndHide : MonoBehaviour
    {
        [SerializeField] private TMP_Text targetText;
        [SerializeField] private GameObject targetObject;
        [SerializeField] private Button applyButton;

        private void Start()
        {
            if (applyButton != null)
            {
                applyButton.onClick.AddListener(OnApplyButtonClick);
            }
        }

        private void OnApplyButtonClick()
        {
            if (targetText != null)
            {
                targetText.text = "";
            }

            if (targetObject != null)
            {
                targetObject.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            if (applyButton != null)
            {
                applyButton.onClick.RemoveListener(OnApplyButtonClick);
            }
        }
    }
}