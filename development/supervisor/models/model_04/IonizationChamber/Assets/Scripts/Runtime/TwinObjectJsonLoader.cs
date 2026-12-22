using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class TwinObjectJsonLoader
{
    private const string FileName = "all_objects_descriptions_by_id.json";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    // Hooks scene loading so metadata can be applied automatically.
    private static void RegisterSceneHook()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    // Applies external metadata to each newly loaded scene.
    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ApplyJsonToScene(scene);
    }

    // Loads the JSON file and copies matching fields onto scene objects.
    private static void ApplyJsonToScene(Scene scene)
    {
        if (!scene.IsValid() || !scene.isLoaded)
            return;

        string filePath = ResolveDataFilePath();
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
        {
            Debug.LogWarning($"Twin JSON data file not found: {FileName}");
            return;
        }

        List<TwinObjectJsonEntry> entries;
        try
        {
            string json = File.ReadAllText(filePath);
            entries = ParseEntries(json);
        }
        catch (Exception ex)
        {
            Debug.LogError($"Failed to read twin JSON data from {filePath}: {ex.Message}");
            return;
        }

        if (entries.Count == 0)
        {
            Debug.LogWarning($"Twin JSON data file is empty: {filePath}");
            return;
        }

        Dictionary<string, TwinObjectData> dataById = CollectSceneObjects(scene);
        int updatedObjects = 0;
        int missingObjects = 0;

        foreach (TwinObjectJsonEntry entry in entries)
        {
            if (entry == null || string.IsNullOrWhiteSpace(entry.id))
                continue;

            if (!dataById.TryGetValue(entry.id, out TwinObjectData data))
            {
                missingObjects++;
                continue;
            }

            ApplyEntryToData(data, entry);
            updatedObjects++;
        }

        Debug.Log($"Twin JSON loaded for scene '{scene.name}'. Updated: {updatedObjects}, missing objects: {missingObjects}. Source: {filePath}");
    }

    // Finds the metadata file either next to the project or in StreamingAssets.
    private static string ResolveDataFilePath()
    {
        string projectOrBuildRoot = Directory.GetParent(Application.dataPath)?.FullName;
        if (!string.IsNullOrWhiteSpace(projectOrBuildRoot))
        {
            string rootCandidate = Path.Combine(projectOrBuildRoot, FileName);
            if (File.Exists(rootCandidate))
                return rootCandidate;
        }

        string streamingAssetsCandidate = Path.Combine(Application.streamingAssetsPath, FileName);
        if (File.Exists(streamingAssetsCandidate))
            return streamingAssetsCandidate;

        return null;
    }

    // Collects all twin objects in the scene keyed by their object id.
    private static Dictionary<string, TwinObjectData> CollectSceneObjects(Scene scene)
    {
        Dictionary<string, TwinObjectData> dataById = new Dictionary<string, TwinObjectData>(StringComparer.OrdinalIgnoreCase);
        GameObject[] roots = scene.GetRootGameObjects();

        foreach (GameObject root in roots)
        {
            TwinObjectData[] dataComponents = root.GetComponentsInChildren<TwinObjectData>(true);
            foreach (TwinObjectData data in dataComponents)
            {
                if (data == null)
                    continue;

                string objectId = data.ObjectId;
                if (string.IsNullOrWhiteSpace(objectId) || dataById.ContainsKey(objectId))
                    continue;

                dataById.Add(objectId, data);
            }
        }

        return dataById;
    }

    // Copies supported JSON fields onto one scene object.
    private static void ApplyEntryToData(TwinObjectData data, TwinObjectJsonEntry entry)
    {
        data.objectId = entry.id;

        if (entry.displayName != null)
            data.displayName = entry.displayName;

        if (entry.description != null)
            data.description = entry.description;
    }

    // Parses the custom top-level JSON dictionary into entry objects.
    private static List<TwinObjectJsonEntry> ParseEntries(string json)
    {
        List<TwinObjectJsonEntry> entries = new List<TwinObjectJsonEntry>();
        if (string.IsNullOrWhiteSpace(json))
            return entries;

        int index = SkipWhitespace(json, 0);
        if (index >= json.Length || json[index] != '{')
            throw new FormatException("Top-level JSON object expected.");

        index++;
        while (index < json.Length)
        {
            index = SkipWhitespace(json, index);
            if (index >= json.Length)
                break;

            if (json[index] == '}')
                break;

            string key = ReadJsonString(json, ref index);
            index = SkipWhitespace(json, index);
            if (index >= json.Length || json[index] != ':')
                throw new FormatException($"Expected ':' after key '{key}'.");

            index++;
            index = SkipWhitespace(json, index);

            string objectJson = ReadJsonObject(json, ref index);
            TwinObjectJsonEntry entry = JsonUtility.FromJson<TwinObjectJsonEntry>(objectJson);
            if (entry != null && string.IsNullOrWhiteSpace(entry.id))
                entry.id = key;

            if (entry != null)
                entries.Add(entry);

            index = SkipWhitespace(json, index);
            if (index < json.Length && json[index] == ',')
                index++;
        }

        return entries;
    }

    // Advances past whitespace while walking the raw JSON string.
    private static int SkipWhitespace(string text, int index)
    {
        while (index < text.Length && char.IsWhiteSpace(text[index]))
            index++;

        return index;
    }

    // Reads one JSON string token from the current position.
    private static string ReadJsonString(string text, ref int index)
    {
        if (index >= text.Length || text[index] != '"')
            throw new FormatException("Expected JSON string.");

        int start = index;
        index++;
        bool escaped = false;

        while (index < text.Length)
        {
            char c = text[index++];
            if (escaped)
            {
                escaped = false;
                continue;
            }

            if (c == '\\')
            {
                escaped = true;
                continue;
            }

            if (c == '"')
            {
                int length = index - start;
                return JsonUtility.FromJson<JsonStringWrapper>("{\"value\":" + text.Substring(start, length) + "}").value;
            }
        }

        throw new FormatException("Unterminated JSON string.");
    }

    // Reads one balanced JSON object from the current position.
    private static string ReadJsonObject(string text, ref int index)
    {
        if (index >= text.Length || text[index] != '{')
            throw new FormatException("Expected JSON object.");

        int start = index;
        int depth = 0;
        bool inString = false;
        bool escaped = false;

        while (index < text.Length)
        {
            char c = text[index++];

            if (inString)
            {
                if (escaped)
                {
                    escaped = false;
                }
                else if (c == '\\')
                {
                    escaped = true;
                }
                else if (c == '"')
                {
                    inString = false;
                }

                continue;
            }

            if (c == '"')
            {
                inString = true;
                continue;
            }

            if (c == '{')
            {
                depth++;
                continue;
            }

            if (c == '}')
            {
                depth--;
                if (depth == 0)
                    return text.Substring(start, index - start);
            }
        }

        throw new FormatException("Unterminated JSON object.");
    }

    [Serializable]
    private class TwinObjectJsonEntry
    {
        public string id;
        public string displayName;
        public string description;
    }

    [Serializable]
    private class JsonStringWrapper
    {
        public string value;
    }
}
