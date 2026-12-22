using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>
/// Компонент выбора деталей декомпозиции Raycast-ом из камеры.
/// Работает только когда включен режим декомпозиции.
/// </summary>
/// <remarks>
/// Для корректного выбора на деталях должны быть Collider и ExplodablePart на объекте или родителях.
/// Компонент не управляет FSM и не является источником команд открытия/закрытия.
/// </remarks>
public class ShutterPartSelector : MonoBehaviour
{
    [Header("Links")]
    /// <summary>
    /// Контроллер декомпозиции, которому передается выбранная деталь.
    /// </summary>
    public ShutterDecompositionController decompositionController;

    /// <summary>
    /// Камера, из которой строится Raycast по позиции мыши.
    /// </summary>
    public Camera raycastCamera;

    [Header("Raycast")]
    /// <summary>
    /// Маска слоев, доступных для выбора деталей.
    /// </summary>
    public LayerMask raycastMask = ~0;

    /// <summary>
    /// Максимальная дистанция Raycast для выбора детали.
    /// </summary>
    public float maxRaycastDistance = 1000f;

    /// <summary>
    /// Если включено, клик в пустое место снимает текущий выбор.
    /// </summary>
    public bool clearSelectionWhenClickingEmptySpace = true;

    /// <summary>
    /// Если включено, клики по UI не выбирают детали модели.
    /// </summary>
    public bool ignoreClicksOverUI = true;

    private void Awake()
    {
        if (decompositionController == null)
            decompositionController = FindFirstObjectByType<ShutterDecompositionController>();

        if (raycastCamera == null)
            raycastCamera = Camera.main;
    }

    /// <summary>
    /// Обрабатывает пользовательский клик и запускает выбор детали только в Decomposition Mode.
    /// </summary>
    private void Update()
    {
        if (decompositionController == null || !decompositionController.IsDecomposed)
            return;

        if (raycastCamera == null)
            return;

        if (!WasLeftMouseClicked())
            return;

        if (ignoreClicksOverUI && EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        TrySelectPart(GetMouseScreenPosition());
    }

    /// <summary>
    /// Выполняет Raycast из камеры по экранной позиции и передает найденную ExplodablePart контроллеру.
    /// Метод публичный, чтобы его можно было проверить в PlayMode-тестах без эмуляции Input System.
    /// </summary>
    public void TrySelectPart(Vector2 screenPosition)
    {
        Ray ray = raycastCamera.ScreenPointToRay(screenPosition);

        if (Physics.Raycast(ray, out RaycastHit hit, maxRaycastDistance, raycastMask))
        {
            ExplodablePart part = hit.collider.GetComponentInParent<ExplodablePart>();

            if (part != null)
            {
                decompositionController.SelectPart(part);
                return;
            }
        }

        if (clearSelectionWhenClickingEmptySpace)
            decompositionController.ClearSelection();
    }

    private bool WasLeftMouseClicked()
    {
        return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
    }

    private Vector2 GetMouseScreenPosition()
    {
        return Mouse.current != null
            ? Mouse.current.position.ReadValue()
            : Vector2.zero;
    }
}
