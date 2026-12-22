using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Updates one axis status row in the control panel from a shutter mover state.
/// </summary>
public class AxisStatusView : MonoBehaviour
{
    [SerializeField] private ShutterMoverController mover;
    [SerializeField] private TMP_Text actualPositionText;
    [SerializeField] private TMP_Text limitText;
    [SerializeField] private Image limitBackground;

    private const float LimitEpsilon = 0.001f;

    public void Setup(ShutterMoverController axisMover, TMP_Text actualText, TMP_Text limitStatus, Image limitStatusBackground)
    {
        mover = axisMover;
        actualPositionText = actualText;
        limitText = limitStatus;
        limitBackground = limitStatusBackground;
        Refresh();
    }

    private void Update()
    {
        Refresh();
    }

    private void Refresh()
    {
        if (mover == null || actualPositionText == null || limitText == null)
            return;

        float value = mover.GetAxisValue();
        actualPositionText.text = value.ToString("0.000");

        bool atLimit = value <= mover.GetMinLimit() + LimitEpsilon || value >= mover.GetMaxLimit() - LimitEpsilon;
        limitText.text = atLimit ? "LIMIT" : "OK";

        if (limitBackground != null)
            limitBackground.color = atLimit ? new Color(0.9f, 0.25f, 0.2f, 1f) : new Color(0.15f, 0.72f, 0.28f, 1f);
    }
}
