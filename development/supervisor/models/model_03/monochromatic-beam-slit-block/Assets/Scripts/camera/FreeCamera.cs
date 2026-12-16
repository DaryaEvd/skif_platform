using UnityEngine;
using UnityEngine.InputSystem;

namespace BeamSlitBlockMonochromaticBeam
{
    public class FreeFlyCamera : MonoBehaviour
    {
        public float speed = 10f;
        public float mouseSensitivity = 0.2f;

        float yaw;
        float pitch;

        void Start()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            Vector3 angles = transform.eulerAngles;
            yaw = angles.y;
            pitch = angles.x;
        }

        void Update()
        {
            HandleRotation();
            HandleMovement();
        }

        private void HandleRotation()
        {
            if (Mouse.current.rightButton.isPressed)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;

                Vector2 mouseDelta = Mouse.current.delta.ReadValue();

                yaw += mouseDelta.x * mouseSensitivity;
                pitch -= mouseDelta.y * mouseSensitivity;

                pitch = Mathf.Clamp(
                    pitch,
                    FreeFlyCameraConstants.PitchMin,
                    FreeFlyCameraConstants.PitchMax
                );

                transform.rotation = Quaternion.Euler(
                    pitch,
                    yaw,
                    FreeFlyCameraConstants.DefaultRoll
                );
            }
            else
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        private void HandleMovement()
        {
            Vector3 move = Vector3.zero;

            if (Keyboard.current.wKey.isPressed) move += transform.forward;
            if (Keyboard.current.sKey.isPressed) move -= transform.forward;
            if (Keyboard.current.aKey.isPressed) move -= transform.right;
            if (Keyboard.current.dKey.isPressed) move += transform.right;
            if (Keyboard.current.eKey.isPressed) move += transform.up;
            if (Keyboard.current.qKey.isPressed) move -= transform.up;

            float currentSpeed = speed;

            if (Keyboard.current.leftShiftKey.isPressed)
                currentSpeed *= FreeFlyCameraConstants.DefaultSpeedMultiplier;

            transform.position += move * currentSpeed * Time.deltaTime;
        }
    }

        public static class FreeFlyCameraConstants
    {
        public const float DefaultSpeedMultiplier = 2f;
        public const float PitchMin = -90f;
        public const float PitchMax = 90f;
        public const float DefaultRoll = 0f;
    }
}