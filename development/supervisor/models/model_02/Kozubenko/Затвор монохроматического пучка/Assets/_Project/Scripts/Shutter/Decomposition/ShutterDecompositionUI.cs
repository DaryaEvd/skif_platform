using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// UI-представление режима декомпозиции.
/// Отображает текст кнопки, имя выбранной детали и ее описание.
/// </summary>
/// <remarks>
/// Компонент не управляет FSM затвора. При наличии ShutterModeController переключение режима
/// выполняется через него, чтобы Control Mode и Decomposition Mode оставались взаимоисключающими.
/// </remarks>
public class ShutterDecompositionUI : MonoBehaviour
{
    [Header("Links")]
    /// <summary>
    /// Контроллер режимов приложения. Предпочтительный путь переключения декомпозиции.
    /// </summary>
    public ShutterModeController modeController;

    /// <summary>
    /// Контроллер декомпозиции, от которого UI получает выбранную деталь.
    /// </summary>
    public ShutterDecompositionController decompositionController;

    /// <summary>
    /// Кнопка переключения между Control Mode и Decomposition Mode.
    /// </summary>
    public Button decompositionButton;

    [Header("Texts")]
    /// <summary>
    /// Текст на кнопке декомпозиции.
    /// </summary>
    public TMP_Text decompositionButtonText;

    /// <summary>
    /// Текстовое поле имени выбранной детали.
    /// </summary>
    public TMP_Text selectedPartNameText;

    /// <summary>
    /// Текстовое поле описания выбранной детали.
    /// </summary>
    public TMP_Text selectedPartDescriptionText;

    [Header("Labels")]
    /// <summary>
    /// Надпись кнопки в Control Mode.
    /// </summary>
    public string assembledButtonLabel = "Декомпозиция";

    /// <summary>
    /// Надпись кнопки в Decomposition Mode.
    /// </summary>
    public string decomposedButtonLabel = "Собрать";

    /// <summary>
    /// Текст имени, когда деталь не выбрана.
    /// </summary>
    public string noSelectionName = "Деталь не выбрана";

    /// <summary>
    /// Текст описания, когда деталь не выбрана.
    /// </summary>
    public string noSelectionDescription = "Выберите элемент затвора в режиме декомпозиции.";

    private void Awake()
    {
        if (modeController == null)
            modeController = FindFirstObjectByType<ShutterModeController>();

        if (decompositionController == null)
            decompositionController = FindFirstObjectByType<ShutterDecompositionController>();
    }

    private void OnEnable()
    {
        if (decompositionButton != null)
            decompositionButton.onClick.AddListener(OnDecompositionButtonClicked);

        if (modeController != null)
            modeController.ModeChanged += OnModeChanged;

        if (decompositionController != null)
            decompositionController.SelectionChanged += OnSelectionChanged;

        Refresh();
    }

    private void OnDisable()
    {
        if (decompositionButton != null)
            decompositionButton.onClick.RemoveListener(OnDecompositionButtonClicked);

        if (modeController != null)
            modeController.ModeChanged -= OnModeChanged;

        if (decompositionController != null)
            decompositionController.SelectionChanged -= OnSelectionChanged;
    }

    /// <summary>
    /// Принудительно обновляет текст кнопки и информацию о выбранной детали.
    /// Используется при включении UI и может вызываться после ручной настройки ссылок в Inspector.
    /// </summary>
    public void Refresh()
    {
        ShutterViewMode mode = modeController != null
            ? modeController.CurrentMode
            : ShutterViewMode.Control;

        OnModeChanged(mode);
        OnSelectionChanged(decompositionController != null ? decompositionController.SelectedPart : null);
    }

    /// <summary>
    /// Обработчик кнопки декомпозиции.
    /// В штатной конфигурации переключает централизованный режим приложения через ShutterModeController.
    /// </summary>
    private void OnDecompositionButtonClicked()
    {
        if (modeController != null)
        {
            modeController.ToggleDecompositionMode();
        }
        else if (decompositionController != null)
        {
            // Обратная совместимость для сцен, где контроллер режимов еще не подключен.
            decompositionController.ToggleDecomposition();
        }
    }

    /// <summary>
    /// Обновляет текст кнопки при смене режима просмотра.
    /// </summary>
    private void OnModeChanged(ShutterViewMode mode)
    {
        bool isDecompositionMode = mode == ShutterViewMode.Decomposition;
        SetButtonText(isDecompositionMode ? decomposedButtonLabel : assembledButtonLabel);

        if (!isDecompositionMode)
            ShowNoSelection();
    }

    /// <summary>
    /// Обновляет панель информации о выбранной детали.
    /// </summary>
    private void OnSelectionChanged(ExplodablePart part)
    {
        if (part == null)
        {
            ShowNoSelection();
            return;
        }

        if (selectedPartNameText != null)
            selectedPartNameText.text = string.IsNullOrWhiteSpace(part.displayName) ? part.name : part.displayName;

        if (selectedPartDescriptionText != null)
            selectedPartDescriptionText.text = part.description;
    }

    private void SetButtonText(string text)
    {
        if (decompositionButtonText != null)
            decompositionButtonText.text = text;
    }

    private void ShowNoSelection()
    {
        if (selectedPartNameText != null)
            selectedPartNameText.text = noSelectionName;

        if (selectedPartDescriptionText != null)
            selectedPartDescriptionText.text = noSelectionDescription;
    }
}
