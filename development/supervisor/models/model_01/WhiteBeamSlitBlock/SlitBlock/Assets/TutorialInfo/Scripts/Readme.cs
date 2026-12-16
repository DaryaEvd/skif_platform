using System;
using UnityEngine;

/// <summary>
/// Stores data for the imported Unity tutorial readme asset.
/// </summary>
public class Readme : ScriptableObject
{
    public Texture2D icon;
    public string title;
    public Section[] sections;
    public bool loadedLayout;

    /// <summary>
    /// Represents one section inside the readme asset.
    /// </summary>
    [Serializable]
    public class Section
    {
        public string heading, text, linkText, url;
    }
}
