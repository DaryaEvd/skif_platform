using System.Collections.Generic;
using System.Text;
using UnityEngine;

/// <summary>
/// Демонстрационный строковый журнал событий затвора.
/// Используется для диагностики сценариев управления и отображения последовательности команд в UI.
/// </summary>
/// <remarks>
/// В общем цифровом двойнике этот компонент может быть заменен структурированным журналом
/// событий с полями objectId, eventType, oldValue, newValue и timestamp.
/// </remarks>
public class ShutterEventLog : MonoBehaviour
{
    [Header("Настройки журнала")]
    /// <summary>
    /// Максимальное количество строк, хранимых в демонстрационном журнале.
    /// </summary>
    public int maxEntries = 8;

    private readonly Queue<string> entries = new Queue<string>();

    /// <summary>
    /// Добавляет новую строку журнала с локальной временной меткой.
    /// </summary>
    /// <param name="message">Краткое текстовое описание события управления или диагностики.</param>
    public void Add(string message)
    {
        string timestamp = System.DateTime.Now.ToString("HH:mm:ss");
        string line = $"[{timestamp}] {message}";

        entries.Enqueue(line);

        while (entries.Count > maxEntries)
            entries.Dequeue();

        Debug.Log(line);
    }

    /// <summary>
    /// Возвращает все строки журнала в формате, готовом для отображения в текстовом UI.
    /// </summary>
    public string GetText()
    {
        StringBuilder sb = new StringBuilder();

        foreach (string entry in entries)
            sb.AppendLine(entry);

        return sb.ToString();
    }

    /// <summary>
    /// Очищает демонстрационный журнал событий.
    /// </summary>
    public void ClearLog()
    {
        entries.Clear();
    }
}
