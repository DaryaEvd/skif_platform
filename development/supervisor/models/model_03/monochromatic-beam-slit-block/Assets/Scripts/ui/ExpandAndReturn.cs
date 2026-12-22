using UnityEngine;
using System.Collections;

namespace BeamSlitBlockMonochromaticBeam
{
    public static class ExpandAndReturnConstants
    {
        public static readonly Vector3 DefaultMoveDirection = Vector3.forward;
        public const float DefaultMoveDistance = 2f;
        public const float DefaultDuration = 0.5f;
    }

    public class ExpandAndReturn : MonoBehaviour
    {
        [Header("Move Settings")]
        public Vector3 moveDirection = ExpandAndReturnConstants.DefaultMoveDirection;
        public float moveDistance = ExpandAndReturnConstants.DefaultMoveDistance;

        [Header("Animation Settings")]
        public float duration = ExpandAndReturnConstants.DefaultDuration;

        private Vector3 originalLocalPosition;
        private bool expanded = false;
        private Coroutine currentCoroutine;

        public bool IsExpanded => expanded;

        void Start()
        {
            originalLocalPosition = transform.localPosition;
        }

        public void Expand()
        {
            if (expanded) return;

            Vector3 target = originalLocalPosition + moveDirection.normalized * moveDistance;
            StartSmoothTransition(target);

            expanded = true;
        }

        public void ReturnToOriginal()
        {
            if (!expanded) return;

            StartSmoothTransition(originalLocalPosition);

            expanded = false;
        }

        private void StartSmoothTransition(Vector3 targetPos)
        {
            if (currentCoroutine != null)
                StopCoroutine(currentCoroutine);

            currentCoroutine = StartCoroutine(SmoothMove(targetPos));
        }

        private IEnumerator SmoothMove(Vector3 targetPos)
        {
            Vector3 startPos = transform.localPosition;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;

                float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);

                transform.localPosition = Vector3.Lerp(startPos, targetPos, t);

                yield return null;
            }

            transform.localPosition = targetPos;
            currentCoroutine = null;
        }
    }
}