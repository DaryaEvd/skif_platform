using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Displays descriptive information about the currently selected model part.
/// </summary>
public class PartInfoPanel : MonoBehaviour
{
    private static readonly Color PanelColor = new Color(0.94f, 0.96f, 0.97f, 0.97f);
    private static readonly Color HeaderColor = new Color(0.78f, 0.85f, 0.9f, 1f);
    private static readonly Color BorderColor = new Color(0.12f, 0.18f, 0.24f, 1f);
    private static readonly Color TextColor = new Color(0.07f, 0.1f, 0.14f, 1f);

    [SerializeField] private RectTransform panelRoot;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private TMP_Text roleText;
    [SerializeField] private string defaultTitle = "Выберите деталь модели";
    [SerializeField] private string defaultDescription = "Кликните по подписанной детали блока щелей.";
    [SerializeField] private string defaultRole = "Здесь появится роль выбранного элемента в прототипе.";

    private void Start()
    {
        EnsurePanel();
        ShowDefault();
    }

    public void ShowPart(PartInfo info)
    {
        EnsurePanel();
        if (info == null)
        {
            ShowDefault();
            return;
        }

        titleText.text = info.PartName;
        descriptionText.text = info.ShortDescription;
        roleText.text = info.RoleInPrototype;

        if (panelRoot != null)
            panelRoot.gameObject.SetActive(true);
    }

    public void ShowDefault()
    {
        EnsurePanel();
        titleText.text = defaultTitle;
        descriptionText.text = defaultDescription;
        roleText.text = defaultRole;
    }

    private void EnsurePanel()
    {
        if (panelRoot != null && titleText != null && descriptionText != null && roleText != null)
            return;

        Transform existing = transform.Find("InfoPanel");
        if (existing != null)
        {
            panelRoot = existing as RectTransform;
            titleText = existing.Find("Title")?.GetComponent<TMP_Text>();
            descriptionText = existing.Find("Description_Value")?.GetComponent<TMP_Text>();
            roleText = existing.Find("Role_Value")?.GetComponent<TMP_Text>();
            if (panelRoot != null && titleText != null && descriptionText != null && roleText != null)
                return;
        }

        panelRoot = CreateBox(transform, "InfoPanel", new Vector2(560f, -24f), new Vector2(420f, 245f), PanelColor);
        panelRoot.anchorMin = new Vector2(0f, 1f);
        panelRoot.anchorMax = new Vector2(0f, 1f);
        panelRoot.pivot = new Vector2(0f, 1f);

        RectTransform header = CreateBox(panelRoot, "Header", new Vector2(14f, -14f), new Vector2(392f, 34f), HeaderColor);
        titleText = CreateLabel(header, "Title", defaultTitle, Vector2.zero, new Vector2(392f, 34f), 18f, FontStyles.Bold, TextAlignmentOptions.Center);

        CreateLabel(panelRoot, "Description_Label", "Назначение", new Vector2(18f, -62f), new Vector2(384f, 22f), 15f, FontStyles.Bold, TextAlignmentOptions.Left);
        descriptionText = CreateLabel(panelRoot, "Description_Value", defaultDescription, new Vector2(18f, -88f), new Vector2(384f, 58f), 14f, FontStyles.Normal, TextAlignmentOptions.TopLeft);

        CreateLabel(panelRoot, "Role_Label", "Роль в прототипе", new Vector2(18f, -154f), new Vector2(384f, 22f), 15f, FontStyles.Bold, TextAlignmentOptions.Left);
        roleText = CreateLabel(panelRoot, "Role_Value", defaultRole, new Vector2(18f, -180f), new Vector2(384f, 48f), 14f, FontStyles.Normal, TextAlignmentOptions.TopLeft);
    }

    private RectTransform CreateBox(Transform parent, string objectName, Vector2 anchoredPosition, Vector2 size, Color color)
    {
        GameObject box = new GameObject(objectName, typeof(RectTransform));
        box.transform.SetParent(parent, false);

        RectTransform rect = box.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;

        Image image = box.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;

        Outline outline = box.AddComponent<Outline>();
        outline.effectColor = BorderColor;
        outline.effectDistance = new Vector2(1f, -1f);
        return rect;
    }

    private TMP_Text CreateLabel(Transform parent, string objectName, string text, Vector2 anchoredPosition, Vector2 size, float fontSize, FontStyles style, TextAlignmentOptions alignment)
    {
        GameObject labelObject = new GameObject(objectName, typeof(RectTransform));
        labelObject.transform.SetParent(parent, false);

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
        label.color = TextColor;
        label.raycastTarget = false;
        return label;
    }
}
