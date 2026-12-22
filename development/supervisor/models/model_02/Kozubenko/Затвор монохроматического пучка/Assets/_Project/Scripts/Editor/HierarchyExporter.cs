using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Editor-утилита для выгрузки текущей иерархии сцены в текстовый файл.
/// Используется как вспомогательный инструмент анализа модели, не входит в runtime цифрового двойника.
/// </summary>
public static class HierarchyExporter
{
    /// <summary>
    /// Экспортирует корневые объекты сцены, их дочерние Transform и список компонентов.
    /// </summary>
    [MenuItem("Tools/Export Scene Hierarchy")]
    public static void ExportHierarchy()
    {
        StringBuilder sb = new StringBuilder();

        sb.AppendLine("UNITY SCENE HIERARCHY");
        sb.AppendLine("=====================");
        sb.AppendLine($"Scene: {UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}");
        sb.AppendLine();

        GameObject[] roots = UnityEngine.SceneManagement.SceneManager
            .GetActiveScene()
            .GetRootGameObjects();

        foreach (GameObject root in roots)
        {
            WriteTransform(root.transform, sb, 0);
        }

        string path = Path.Combine(Application.dataPath, "../SceneHierarchy.txt");
        File.WriteAllText(path, sb.ToString(), Encoding.UTF8);

        Debug.Log($"Hierarchy exported to: {path}");
        EditorUtility.RevealInFinder(path);
    }

    private static void WriteTransform(Transform t, StringBuilder sb, int indent)
    {
        string prefix = new string(' ', indent * 2);

        sb.AppendLine($"{prefix}- {t.name}");

        Component[] components = t.GetComponents<Component>();
        foreach (Component component in components)
        {
            if (component == null) continue;

            sb.AppendLine($"{prefix}  [{component.GetType().Name}]");
        }

        foreach (Transform child in t)
        {
            WriteTransform(child, sb, indent + 1);
        }
    }
}
