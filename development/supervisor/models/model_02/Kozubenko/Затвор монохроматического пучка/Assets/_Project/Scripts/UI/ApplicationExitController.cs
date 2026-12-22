using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// UI-компонент выхода из приложения.
/// В собранном приложении закрывает программу, а в редакторе Unity останавливает Play Mode.
/// </summary>
public class ApplicationExitController : MonoBehaviour
{
    [Header("UI")]
    /// <summary>
    /// Необязательная ссылка на кнопку выхода.
    /// Если поле заполнено, компонент сам подпишется на нажатие кнопки.
    /// </summary>
    public Button exitButton;

    private void OnEnable()
    {
        if (exitButton != null)
            exitButton.onClick.AddListener(ExitApplication);
    }

    private void OnDisable()
    {
        if (exitButton != null)
            exitButton.onClick.RemoveListener(ExitApplication);
    }

    /// <summary>
    /// Закрывает приложение.
    /// Метод можно напрямую привязать к Button.onClick в Inspector.
    /// </summary>
    public void ExitApplication()
    {
    #if UNITY_EDITOR
        Debug.Log("Exit button pressed in Editor");
    #else
        Application.Quit();
    #endif
    }
}
