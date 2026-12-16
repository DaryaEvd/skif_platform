using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuController : MonoBehaviour
{
    private const string DecompositionSceneName = "Decomposition";
    private const string ExperimentSceneName = "Experiment";
    private const string ToolbarName = "Toolbar";
    private const string SceneSwitcherName = "Generated Scene Switcher";

    private static readonly Vector2 SwitcherSize = new Vector2(432f, 40f);
    private static readonly Vector2 SwitcherOffset = new Vector2(12f, -12f);
    private static readonly Vector2 ButtonSize = new Vector2(132f, 28f);

    private static readonly Color PanelColor = new Color(0.08f, 0.11f, 0.14f, 0.2f);
    private static readonly Color ButtonColor = new Color(0.94f, 0.97f, 1f, 0.96f);
    private static readonly Color ActiveButtonColor = new Color(0.76f, 0.86f, 0.96f, 1f);
    private static readonly Color TextColor = new Color(0.12f, 0.16f, 0.2f, 1f);

    // Builds the scene switcher only in the supported scenes.
    private void Start()
    {
        string sceneName = SceneManager.GetActiveScene().name;

        if (sceneName != DecompositionSceneName && sceneName != ExperimentSceneName)
        {
            return;
        }

        BuildSceneSwitcher(sceneName);
    }

    // Opens the decomposition scene.
    public void OpenDecomposition()
    {
        LoadSceneIfNeeded(DecompositionSceneName);
    }

    // Opens the experiment scene.
    public void OpenExperiment()
    {
        LoadSceneIfNeeded(ExperimentSceneName);
    }

    // Exits play mode in the editor or quits the player build.
    public void QuitApplication()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // Loads a scene only when it is not already active.
    private void LoadSceneIfNeeded(string sceneName)
    {
        if (SceneManager.GetActiveScene().name == sceneName)
        {
            return;
        }

        SceneManager.LoadScene(sceneName);
    }

    // Creates the floating toolbar used to switch scenes.
    private void BuildSceneSwitcher(string activeSceneName)
    {
        RectTransform uiRoot = FindUiRoot();
        if (uiRoot == null)
        {
            return;
        }

        Transform existing = uiRoot.Find(SceneSwitcherName);
        if (existing != null)
        {
            return;
        }

        EnsureEventSystem();

        GameObject panelObject = new GameObject(
            SceneSwitcherName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(HorizontalLayoutGroup));

        panelObject.layer = uiRoot.gameObject.layer;
        panelObject.transform.SetParent(uiRoot, false);

        RectTransform panelRect = panelObject.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0f, 1f);
        panelRect.anchorMax = new Vector2(0f, 1f);
        panelRect.pivot = new Vector2(0f, 1f);
        panelRect.anchoredPosition = SwitcherOffset;
        panelRect.sizeDelta = SwitcherSize;

        Image panelImage = panelObject.GetComponent<Image>();
        panelImage.color = PanelColor;
        panelImage.raycastTarget = false;

        HorizontalLayoutGroup layout = panelObject.GetComponent<HorizontalLayoutGroup>();
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        layout.spacing = 8f;
        layout.padding = new RectOffset(8, 8, 6, 6);

        CreateToolbarButton(
            panelRect,
            "Decomposition Scene Button",
            "Decomposition",
            OpenDecomposition,
            activeSceneName == DecompositionSceneName);

        CreateToolbarButton(
            panelRect,
            "Experiment Scene Button",
            "Experiment",
            OpenExperiment,
            activeSceneName == ExperimentSceneName);

        CreateToolbarButton(
            panelRect,
            "Exit Application Button",
            "Exit",
            QuitApplication,
            false);
    }

    // Finds the best UI root available in the current scene.
    private static RectTransform FindUiRoot()
    {
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas != null)
        {
            return canvas.GetComponent<RectTransform>();
        }

        return FindToolbarRoot();
    }

    // Falls back to the existing toolbar when no canvas is found.
    private static RectTransform FindToolbarRoot()
    {
        GameObject toolbarObject = GameObject.Find(ToolbarName);
        if (toolbarObject != null && toolbarObject.TryGetComponent(out RectTransform toolbarRect))
        {
            return toolbarRect;
        }

        return null;
    }

    // Creates one styled toolbar button and wires its click action.
    private static Button CreateToolbarButton(
        RectTransform parent,
        string name,
        string caption,
        UnityAction action,
        bool isActiveScene)
    {
        GameObject buttonObject = new GameObject(
            name,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(Button),
            typeof(LayoutElement));

        buttonObject.layer = parent.gameObject.layer;
        buttonObject.transform.SetParent(parent, false);

        RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
        buttonRect.sizeDelta = ButtonSize;

        LayoutElement layoutElement = buttonObject.GetComponent<LayoutElement>();
        layoutElement.minWidth = ButtonSize.x;
        layoutElement.preferredWidth = ButtonSize.x;
        layoutElement.minHeight = ButtonSize.y;
        layoutElement.preferredHeight = ButtonSize.y;

        Image image = buttonObject.GetComponent<Image>();
        image.color = isActiveScene ? ActiveButtonColor : ButtonColor;

        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.ColorTint;
        button.interactable = !isActiveScene;

        ColorBlock colors = button.colors;
        colors.normalColor = image.color;
        colors.highlightedColor = isActiveScene ? ActiveButtonColor : new Color(0.98f, 0.99f, 1f, 1f);
        colors.pressedColor = isActiveScene ? ActiveButtonColor : new Color(0.84f, 0.9f, 0.96f, 1f);
        colors.selectedColor = colors.highlightedColor;
        colors.disabledColor = ActiveButtonColor;
        colors.colorMultiplier = 1f;
        button.colors = colors;

        if (!isActiveScene)
        {
            button.onClick.AddListener(action);
        }

        Text label = CreateText(
            "Label",
            buttonRect,
            caption,
            15,
            FontStyle.Bold,
            TextAnchor.MiddleCenter,
            TextColor);

        StretchToParent(label.rectTransform);

        return button;
    }

    // Creates a stretched text label inside a UI parent.
    private static Text CreateText(
        string name,
        RectTransform parent,
        string text,
        int fontSize,
        FontStyle fontStyle,
        TextAnchor alignment,
        Color color)
    {
        GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        textObject.layer = parent.gameObject.layer;
        textObject.transform.SetParent(parent, false);

        Text label = textObject.GetComponent<Text>();
        label.text = text;
        label.font = GetDefaultFont();
        label.fontSize = fontSize;
        label.fontStyle = fontStyle;
        label.alignment = alignment;
        label.color = color;
        label.raycastTarget = false;
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 10;
        label.resizeTextMaxSize = fontSize;

        return label;
    }

    // Makes a rect transform fill its parent container.
    private static void StretchToParent(RectTransform rectTransform)
    {
        rectTransform.anchorMin = Vector2.zero;
        rectTransform.anchorMax = Vector2.one;
        rectTransform.anchoredPosition = Vector2.zero;
        rectTransform.sizeDelta = Vector2.zero;
    }

    // Returns a built-in font that exists in both editor and player.
    private static Font GetDefaultFont()
    {
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        return font != null ? font : Resources.GetBuiltinResource<Font>("Arial.ttf");
    }

    // Ensures the scene has an event system for UI input.
    private static void EnsureEventSystem()
    {
        EventSystem eventSystem = FindFirstObjectByType<EventSystem>();

        if (eventSystem == null)
        {
            GameObject eventSystemObject = new GameObject(
                "EventSystem",
                typeof(EventSystem),
                typeof(StandaloneInputModule));

            eventSystem = eventSystemObject.GetComponent<EventSystem>();
        }
        else if (eventSystem.GetComponent<BaseInputModule>() == null)
        {
            eventSystem.gameObject.AddComponent<StandaloneInputModule>();
        }

        eventSystem.sendNavigationEvents = true;
    }

}
