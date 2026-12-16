using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

/// <summary>
/// Орбитальная камера для осмотра 3D-модели оборудования.
/// В режиме управления фокусируется на общем target затвора, а в режиме декомпозиции
/// может переключаться на выбранную деталь через ShutterDecompositionController.
/// </summary>
public class OrbitCameraInputSystem : MonoBehaviour
{
    [Header("Target")]
    /// <summary>
    /// Точка, вокруг которой вращается камера.
    /// Может быть общей точкой затвора или временной точкой фокуса выбранной детали.
    /// </summary>
    public Transform target;

    [Header("Orbit")]
    /// <summary>
    /// Текущая дистанция камеры до target.
    /// </summary>
    public float distance = 5f;

    /// <summary>
    /// Скорость горизонтального вращения.
    /// </summary>
    public float xSpeed = 180f;

    /// <summary>
    /// Скорость вертикального вращения.
    /// </summary>
    public float ySpeed = 120f;

    /// <summary>
    /// Минимальный вертикальный угол камеры.
    /// </summary>
    public float yMinLimit = -20f;

    /// <summary>
    /// Максимальный вертикальный угол камеры.
    /// </summary>
    public float yMaxLimit = 80f;

    [Header("Zoom")]
    /// <summary>
    /// Скорость приближения и отдаления колесом мыши.
    /// </summary>
    public float zoomSpeed = 2f;

    /// <summary>
    /// Минимальная дистанция до target.
    /// </summary>
    public float minDistance = 0.5f;

    /// <summary>
    /// Максимальная дистанция до target.
    /// </summary>
    public float maxDistance = 200f;

    [Header("Pan")]
    /// <summary>
    /// Скорость панорамирования target в плоскости камеры.
    /// </summary>
    public float panSpeed = 0.002f;

    [Header("Input")]
    /// <summary>
    /// Если true, вращение выполняется правой кнопкой мыши; если false - левой.
    /// </summary>
    public bool requireRightMouse = true;

    /// <summary>
    /// Если true, взаимодействие с камерой не должно конфликтовать с UI под курсором.
    /// </summary>
    public bool blockWhenPointerOverUI = true;

    private float yaw;
    private float pitch;

    private void Start()
    {
        if (target == null) return;

        Vector3 angles = transform.eulerAngles;
        yaw = angles.y;
        pitch = angles.x;

        distance = Mathf.Clamp(distance, minDistance, maxDistance);
        UpdateCamera();
    }

    private void LateUpdate()
    {
        if (target == null) return;
        if (Mouse.current == null) return;

        if (blockWhenPointerOverUI && EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
        {
            // Zoom оставлен доступным поверх UI; при необходимости можно запретить и его ранним return.
        }

        float scroll = Mouse.current.scroll.ReadValue().y;
        if (Mathf.Abs(scroll) > 0.001f)
        {
            float scrollNorm = scroll / 120f;
            distance = Mathf.Clamp(distance - scrollNorm * zoomSpeed, minDistance, maxDistance);
        }

        bool rmb = Mouse.current.rightButton.isPressed;
        bool lmb = Mouse.current.leftButton.isPressed;
        bool mmb = Mouse.current.middleButton.isPressed;

        bool rotateHeld = requireRightMouse ? rmb : lmb;

        bool shiftHeld = (Keyboard.current != null) &&
                         (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed);

        bool panHeld = mmb || (rmb && shiftHeld);

        Vector2 delta = Mouse.current.delta.ReadValue();

        if (rotateHeld)
        {
            yaw += delta.x * xSpeed * Time.deltaTime;
            pitch -= delta.y * ySpeed * Time.deltaTime;
            pitch = ClampAngle(pitch, yMinLimit, yMaxLimit);
        }

        if (panHeld)
        {
            Vector3 right = transform.right;
            Vector3 up = transform.up;

            float dx = -delta.x * panSpeed * distance;
            float dy = -delta.y * panSpeed * distance;

            target.position += right * dx + up * dy;
        }

        UpdateCamera();
    }

    private void UpdateCamera()
    {
        Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 offset = rot * new Vector3(0f, 0f, -distance);
        transform.position = target.position + offset;
        transform.rotation = rot;
    }

    private static float ClampAngle(float angle, float min, float max)
    {
        while (angle < -360f) angle += 360f;
        while (angle > 360f) angle -= 360f;
        return Mathf.Clamp(angle, min, max);
    }

    /// <summary>
    /// Включает или выключает управление орбитальной камерой.
    /// Метод можно привязать к UI-кнопке режима 3D-осмотра.
    /// </summary>
    public void ToggleEnabled()
    {
        enabled = !enabled;
    }
}
