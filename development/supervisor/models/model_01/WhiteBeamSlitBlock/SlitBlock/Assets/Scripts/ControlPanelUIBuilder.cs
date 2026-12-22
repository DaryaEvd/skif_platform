using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Builds the runtime control panel UI for the slit block prototype.
/// </summary>
public class ControlPanelUIBuilder : MonoBehaviour
{
    private static readonly Color PanelColor = new Color(0.93f, 0.95f, 0.96f, 0.97f);
    private static readonly Color BorderColor = new Color(0.12f, 0.18f, 0.24f, 1f);
    private static readonly Color HeaderColor = new Color(0.83f, 0.88f, 0.92f, 1f);
    private static readonly Color CellColor = new Color(0.98f, 0.99f, 1f, 1f);
    private static readonly Color BlueButton = new Color(0.12f, 0.42f, 0.85f, 1f);
    private static readonly Color GreenCell = new Color(0.15f, 0.72f, 0.28f, 1f);
    private static readonly Color StopRed = new Color(0.9f, 0.16f, 0.09f, 1f);
    private static readonly Color TextDark = new Color(0.07f, 0.1f, 0.14f, 1f);

    private RectTransform panel;
    private TMP_Text beamWidthText;
    private TMP_Text beamHeightText;
    private TMP_Text beamStateText;
    private Transform beamOut;

    private void Awake()
    {
        ConfigureCanvasScaler();

        if (transform.Find("PanelRoot") != null)
            return;

        beamOut = GameObject.Find("Beam_Out")?.transform;

        Button toggleButton = CreateButton(transform, "ControlPanel_Toggle", "Control Panel", new Vector2(24f, -24f), new Vector2(190f, 42f), BlueButton);
        RectTransform toggleRect = (RectTransform)toggleButton.transform;
        toggleRect.anchorMin = new Vector2(0f, 1f);
        toggleRect.anchorMax = new Vector2(0f, 1f);
        toggleRect.pivot = new Vector2(0f, 1f);

        panel = CreatePanel();
        ControlPanelToggle toggle = toggleButton.gameObject.AddComponent<ControlPanelToggle>();
        toggle.SetTarget(panel.gameObject);
        toggleButton.onClick.AddListener(toggle.Toggle);

        BuildPanelContents(panel);
    }

    private void Update()
    {
        RefreshBeamStatus();
    }

    private void ConfigureCanvasScaler()
    {
        CanvasScaler scaler = GetComponentInParent<CanvasScaler>();
        if (scaler == null)
            return;

        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
    }

    private RectTransform CreatePanel()
    {
        GameObject panelObject = CreateUiObject("PanelRoot", transform);
        RectTransform rect = panelObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 0.5f);
        rect.anchorMax = new Vector2(0f, 0.5f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = new Vector2(24f, 0f);
        rect.sizeDelta = new Vector2(520f, 780f);

        Image image = panelObject.AddComponent<Image>();
        image.color = PanelColor;

        Outline outline = panelObject.AddComponent<Outline>();
        outline.effectColor = BorderColor;
        outline.effectDistance = new Vector2(2f, -2f);

        return rect;
    }

    private void BuildPanelContents(RectTransform root)
    {
        CreateLabel(root, "Title", "SYSTEM A: SLIT CONTROL", new Vector2(20f, -20f), new Vector2(480f, 38f), 28f, FontStyles.Bold, TextAlignmentOptions.Center);
        CreateLabel(root, "AxisHeader", "AXIS                         ACTUAL POSITION      LIMIT          JOG", new Vector2(20f, -74f), new Vector2(480f, 28f), 16f, FontStyles.Bold, TextAlignmentOptions.Left);

        BuildAxisRow(root, 0, "M1 Lower", "Bottom_Down_Button", "Bottom_Up_Button", "Bottom_Shutter_Mover");
        BuildAxisRow(root, 1, "M2 Upper", "Top_Down_Button", "Top_Up_Button", "Top_Shutter_Mover");
        BuildAxisRow(root, 2, "M3 Left", "Left_Neg_Button", "Left_Pos_Button", "Right_Shutter_Mover");
        BuildAxisRow(root, 3, "M4 Right", "Right_Neg_Button", "Right_Pos_Button", "Left_Shutter_Mover");

        RectTransform beamBox = CreateBox(root, "BeamStatus", new Vector2(20f, -440f), new Vector2(480f, 150f), HeaderColor);
        CreateLabel(beamBox, "BeamTitle", "Beam Status", new Vector2(16f, -12f), new Vector2(448f, 26f), 20f, FontStyles.Bold, TextAlignmentOptions.Left);
        beamWidthText = CreateStatusLine(beamBox, "WidthLine", "Width", new Vector2(16f, -50f));
        beamHeightText = CreateStatusLine(beamBox, "HeightLine", "Height", new Vector2(16f, -84f));
        beamStateText = CreateStatusLine(beamBox, "StateLine", "State", new Vector2(16f, -118f));

        Button decompose = CreateButton(root, "Decompose_Button", "Decompose", new Vector2(20f, -612f), new Vector2(220f, 54f), BlueButton);
        TMP_Text decomposeLabel = decompose.GetComponentInChildren<TMP_Text>(true);
        DecompositionController decompositionController = FindFirstObjectByType<DecompositionController>();
        if (decompositionController != null)
        {
            decompose.onClick.AddListener(decompositionController.ToggleDecomposition);
            decompositionController.RegisterToggleButtonText(decomposeLabel);
        }
        else
        {
            Debug.LogWarning("ControlPanelUIBuilder: DecompositionController was not found in the scene.");
        }

        Button stop = CreateButton(root, "StopAllAxes_Button", "STOP ALL AXES", new Vector2(260f, -612f), new Vector2(240f, 54f), StopRed);
        stop.onClick.AddListener(() => Debug.Log("STOP ALL AXES pressed: no motion-stop routine is implemented in this prototype."));

        CreateLabel(root, "Footer", "Operator panel mock-up for slit block prototype", new Vector2(20f, -708f), new Vector2(480f, 28f), 14f, FontStyles.Normal, TextAlignmentOptions.Center);
    }

    private void BuildAxisRow(RectTransform root, int rowIndex, string axisName, string minusButtonName, string plusButtonName, string moverName)
    {
        float top = -116f - rowIndex * 74f;
        RectTransform row = CreateBox(root, axisName.Replace(" ", "_") + "_Row", new Vector2(20f, top), new Vector2(480f, 62f), rowIndex % 2 == 0 ? CellColor : HeaderColor);

        CreateLabel(row, "AxisName", axisName, new Vector2(12f, -10f), new Vector2(120f, 42f), 18f, FontStyles.Bold, TextAlignmentOptions.Left);
        TMP_Text actual = CreateLabel(row, "ActualPosition", "0.000", new Vector2(146f, -13f), new Vector2(112f, 36f), 18f, FontStyles.Normal, TextAlignmentOptions.Center);

        RectTransform limitCell = CreateBox(row, "LimitCell", new Vector2(274f, -13f), new Vector2(74f, 36f), GreenCell);
        TMP_Text limit = CreateLabel(limitCell, "LimitText", "OK", new Vector2(0f, 0f), new Vector2(74f, 36f), 17f, FontStyles.Bold, TextAlignmentOptions.Center);

        Button minus = PrepareJogButton(minusButtonName, row, "[-]", new Vector2(366f, -13f));
        Button plus = PrepareJogButton(plusButtonName, row, "[+]", new Vector2(424f, -13f));

        ShutterMoverController mover = GameObject.Find(moverName)?.GetComponent<ShutterMoverController>();
        AxisStatusView statusView = row.gameObject.AddComponent<AxisStatusView>();
        statusView.Setup(mover, actual, limit, limitCell.GetComponent<Image>());

        if (minus == null || plus == null)
            Debug.LogWarning("ControlPanelUIBuilder: missing jog buttons for " + axisName);
    }

    private Button PrepareJogButton(string buttonName, Transform parent, string label, Vector2 anchoredPosition)
    {
        GameObject buttonObject = GameObject.Find(buttonName);
        if (buttonObject == null)
            return null;

        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = new Vector2(44f, 36f);
        rect.localScale = Vector3.one;

        Image image = buttonObject.GetComponent<Image>();
        if (image != null)
            image.color = BlueButton;

        Button button = buttonObject.GetComponent<Button>();
        if (button != null)
        {
            ColorBlock colors = button.colors;
            colors.normalColor = BlueButton;
            colors.highlightedColor = new Color(0.18f, 0.5f, 0.95f, 1f);
            colors.pressedColor = new Color(0.05f, 0.22f, 0.55f, 1f);
            colors.selectedColor = colors.highlightedColor;
            colors.disabledColor = new Color(0.5f, 0.55f, 0.6f, 0.55f);
            button.colors = colors;
        }

        TMP_Text text = buttonObject.GetComponentInChildren<TMP_Text>(true);
        if (text != null)
        {
            text.text = label;
            text.fontSize = 19f;
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Color.white;
        }

        return button;
    }

    private TMP_Text CreateStatusLine(RectTransform parent, string name, string label, Vector2 position)
    {
        CreateLabel(parent, name + "_Label", label, position, new Vector2(120f, 26f), 16f, FontStyles.Bold, TextAlignmentOptions.Left);
        RectTransform valueBox = CreateBox(parent, name + "_ValueBox", position + new Vector2(160f, 2f), new Vector2(170f, 26f), CellColor);
        return CreateLabel(valueBox, name + "_Value", "--", Vector2.zero, new Vector2(170f, 26f), 16f, FontStyles.Normal, TextAlignmentOptions.Center);
    }

    private void RefreshBeamStatus()
    {
        if (beamOut == null || beamWidthText == null || beamHeightText == null || beamStateText == null)
            return;

        Vector3 scale = beamOut.localScale;
        beamWidthText.text = scale.x.ToString("0.000");
        beamHeightText.text = scale.y.ToString("0.000");

        if (!beamOut.gameObject.activeSelf || scale.x <= 0.0001f || scale.y <= 0.0001f)
            beamStateText.text = "Closed";
        else if (scale.x >= 0.999f && scale.y >= 0.999f)
            beamStateText.text = "Open";
        else
            beamStateText.text = "Partial";
    }

    private RectTransform CreateBox(Transform parent, string name, Vector2 anchoredPosition, Vector2 size, Color color)
    {
        GameObject box = CreateUiObject(name, parent);
        RectTransform rect = box.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;

        Image image = box.AddComponent<Image>();
        image.color = color;

        Outline outline = box.AddComponent<Outline>();
        outline.effectColor = new Color(0.5f, 0.56f, 0.62f, 1f);
        outline.effectDistance = new Vector2(1f, -1f);

        return rect;
    }

    private Button CreateButton(Transform parent, string name, string text, Vector2 anchoredPosition, Vector2 size, Color color)
    {
        RectTransform rect = CreateBox(parent, name, anchoredPosition, size, color);
        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = rect.GetComponent<Image>();

        ColorBlock colors = button.colors;
        colors.normalColor = color;
        colors.highlightedColor = Color.Lerp(color, Color.white, 0.18f);
        colors.pressedColor = Color.Lerp(color, Color.black, 0.22f);
        colors.selectedColor = colors.highlightedColor;
        button.colors = colors;

        TMP_Text label = CreateLabel(rect, "Label", text, Vector2.zero, size, 18f, FontStyles.Bold, TextAlignmentOptions.Center);
        label.color = Color.white;
        return button;
    }

    private TMP_Text CreateLabel(Transform parent, string name, string text, Vector2 anchoredPosition, Vector2 size, float fontSize, FontStyles style, TextAlignmentOptions alignment)
    {
        GameObject labelObject = CreateUiObject(name, parent);
        RectTransform rect = labelObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;

        TMP_Text label = labelObject.AddComponent<TextMeshProUGUI>();
        label.text = text;
        label.fontSize = fontSize;
        label.fontStyle = style;
        label.alignment = alignment;
        label.color = TextDark;
        label.raycastTarget = false;
        return label;
    }

    private GameObject CreateUiObject(string name, Transform parent)
    {
        GameObject uiObject = new GameObject(name, typeof(RectTransform));
        uiObject.transform.SetParent(parent, false);
        return uiObject;
    }
}
