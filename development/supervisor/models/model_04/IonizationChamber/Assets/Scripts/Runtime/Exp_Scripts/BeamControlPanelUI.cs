using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BeamControlPanelUI : MonoBehaviour
{
    private static readonly Dictionary<string, string> LabelOverrides = new Dictionary<string, string>
    {
        { "ScenarioDropdown_Label", "Сценарий" },
        { "NoiseToggle_Label", "Добавить шум" },
        { "Energy_Label", "Энергия фотонов, кэВ" },
        { "Flux_Label", "Номинальный поток, фот/с" },
        { "SlitWidth_Label", "Ширина щели, мм" },
        { "SlitHeight_Label", "Высота щели, мм" },
        { "Sample1Thickness_Label", "Толщина образца 1, мм" },
        { "Sample2Thickness_Label", "Толщина образца 2, мм" },
        { "Chamber1Gas_Label", "Газ в камере 1" },
        { "Chamber2Gas_Label", "Газ в камере 2" },
        { "Chamber3Gas_Label", "Газ в камере 3" },
        { "Chamber1Pressure_Label", "Давление в камере 1, бар" },
        { "Chamber2Pressure_Label", "Давление в камере 2, бар" },
        { "Chamber3Pressure_Label", "Давление в камере 3, бар" },
        { "Chamber1Bias_Label", "Напряжение смещения 1, В" },
        { "Chamber2Bias_Label", "Напряжение смещения 2, В" },
        { "Chamber3Bias_Label", "Напряжение смещения 3, В" },
        { "BeamState_Label", "Состояние пучка" },
        { "SourceFlux_Label", "Поток на входе, фот/с" },
        { "Segment1Flux_Label", "Поток после образца 1, фот/с" },
        { "Segment2Flux_Label", "Поток после образца 2, фот/с" },
        { "Segment3Flux_Label", "Поток на выходе, фот/с" },
        { "Sample1Transmission_Label", "Пропускание образца 1, %" },
        { "Sample2Transmission_Label", "Пропускание образца 2, %" },
        { "Chamber1Current_Label", "I0 до образца, нА" },
        { "Chamber2Current_Label", "I1 после образца, нА" },
        { "Chamber3Current_Label", "I2 сравнение, нА" }
    };

    private static readonly List<string> ScenarioOptionsRu = new List<string>
    {
        "Полная схема",
        "Без образца 2",
        "Без образцов",
        "Без пучка"
    };

    [Serializable]
    public class FloatWidget
    {
        public Slider slider;
        public TMP_InputField input;
        public TextMeshProUGUI valueLabel;
        public string format = "F3";
    }

    [Header("Target")]
    [SerializeField] private BeamScenarioController controller;

    [Header("Scenario / preset")]
    [SerializeField] private TMP_Dropdown scenarioDropdown;
    [SerializeField] private TMP_Dropdown presetDropdown;
    [SerializeField] private Toggle noiseToggle;

    [Header("Source input")]
    [SerializeField] private FloatWidget energyKeV;
    [SerializeField] private FloatWidget nominalFlux;
    [SerializeField] private FloatWidget slitWidth;
    [SerializeField] private FloatWidget slitHeight;
    [SerializeField] private FloatWidget alignX;
    [SerializeField] private FloatWidget alignY;

    [Header("Sample 1 input")]
    [SerializeField] private FloatWidget sample1Thickness;
    [SerializeField] private FloatWidget sample1BaseMu;
    [SerializeField] private FloatWidget sample1Edge;

    [Header("Sample 2 input")]
    [SerializeField] private FloatWidget sample2Thickness;
    [SerializeField] private FloatWidget sample2BaseMu;
    [SerializeField] private FloatWidget sample2Edge;

    [Header("Chamber gases")]
    [SerializeField] private TMP_Dropdown chamber1GasDropdown;
    [SerializeField] private TMP_Dropdown chamber2GasDropdown;
    [SerializeField] private TMP_Dropdown chamber3GasDropdown;

    [Header("Chamber pressure")]
    [SerializeField] private FloatWidget chamber1Pressure;
    [SerializeField] private FloatWidget chamber2Pressure;
    [SerializeField] private FloatWidget chamber3Pressure;

    [Header("Chamber bias")]
    [SerializeField] private FloatWidget chamber1Bias;
    [SerializeField] private FloatWidget chamber2Bias;
    [SerializeField] private FloatWidget chamber3Bias;

    [Header("Output: beam")]
    [SerializeField] private TextMeshProUGUI beamStateText;
    [SerializeField] private TextMeshProUGUI sourceFluxText;
    [SerializeField] private TextMeshProUGUI segment1FluxText;
    [SerializeField] private TextMeshProUGUI segment2FluxText;
    [SerializeField] private TextMeshProUGUI segment3FluxText;

    [Header("Output: samples")]
    [SerializeField] private TextMeshProUGUI sample1TransmissionText;
    [SerializeField] private TextMeshProUGUI sample2TransmissionText;
    [SerializeField] private TextMeshProUGUI sample1MuText;
    [SerializeField] private TextMeshProUGUI sample2MuText;
    [SerializeField] private TextMeshProUGUI sample1AbsorptionText;
    [SerializeField] private TextMeshProUGUI sample2AbsorptionText;

    [Header("Output: chambers")]
    [SerializeField] private TextMeshProUGUI chamber1CurrentText;
    [SerializeField] private TextMeshProUGUI chamber2CurrentText;
    [SerializeField] private TextMeshProUGUI chamber3CurrentText;

    [SerializeField] private TextMeshProUGUI chamber1AbsorbedText;
    [SerializeField] private TextMeshProUGUI chamber2AbsorbedText;
    [SerializeField] private TextMeshProUGUI chamber3AbsorbedText;

    [SerializeField] private TextMeshProUGUI chamber1CollectionText;
    [SerializeField] private TextMeshProUGUI chamber2CollectionText;
    [SerializeField] private TextMeshProUGUI chamber3CollectionText;

    private bool suppressCallbacks;

    // Finds the model, builds UI options, and performs the first sync.
    private void Awake()
    {
        if (controller == null)
            controller = FindObjectOfType<BeamScenarioController>();

        if (controller == null)
        {
            Debug.LogError("BeamControlPanelUI: BeamScenarioController not found.");
            enabled = false;
            return;
        }

        ApplyStaticLabels();
        FillScenarioDropdown();
        FillEnumDropdown<BeamScenarioController.Preset>(presetDropdown);
        FillEnumDropdown<BeamScenarioController.GasType>(chamber1GasDropdown);
        FillEnumDropdown<BeamScenarioController.GasType>(chamber2GasDropdown);
        FillEnumDropdown<BeamScenarioController.GasType>(chamber3GasDropdown);

        BindInputs();
        PullAllFromModel();
        PushOutputs(controller.State);
    }

    // Subscribes to model updates while the panel is active.
    private void OnEnable()
    {
        if (controller != null)
            controller.ModelUpdated += PushOutputs;
    }

    // Unsubscribes from model updates when the panel is disabled.
    private void OnDisable()
    {
        if (controller != null)
            controller.ModelUpdated -= PushOutputs;
    }

    // Connects UI widgets to controller fields and actions.
    private void BindInputs()
    {
        BindDropdown(
            scenarioDropdown,
            () => (int)controller.CurrentScenario,
            v => controller.ApplyScenario((BeamScenarioController.Scenario)v)
        );

        BindDropdown(
            presetDropdown,
            () => (int)controller.CurrentPreset,
            v => controller.ApplyPreset((BeamScenarioController.Preset)v)
        );

        if (noiseToggle != null)
        {
            noiseToggle.onValueChanged.RemoveAllListeners();
            noiseToggle.onValueChanged.AddListener(v =>
            {
                if (suppressCallbacks) return;
                controller.UseNoise = v;
            });
        }

        BindFloat(energyKeV,
            () => controller.source.energyKeV,
            v => controller.source.energyKeV = v);

        BindFloat(nominalFlux,
            () => controller.source.nominalFluxPhPerSec,
            v => controller.source.nominalFluxPhPerSec = v);

        BindFloat(slitWidth,
            () => controller.source.slitWidthMm,
            v => controller.source.slitWidthMm = v);

        BindFloat(slitHeight,
            () => controller.source.slitHeightMm,
            v => controller.source.slitHeightMm = v);

        BindFloat(alignX,
            () => controller.source.alignXmm,
            v => controller.source.alignXmm = v);

        BindFloat(alignY,
            () => controller.source.alignYmm,
            v => controller.source.alignYmm = v);

        BindFloat(sample1Thickness,
            () => controller.sample1.thicknessMm,
            v => controller.sample1.thicknessMm = v);

        BindFloat(sample1BaseMu,
            () => controller.sample1.baseMuAtRefEnergy,
            v => controller.sample1.baseMuAtRefEnergy = v);

        BindFloat(sample1Edge,
            () => controller.sample1.edgeEnergyKeV,
            v => controller.sample1.edgeEnergyKeV = v);

        BindFloat(sample2Thickness,
            () => controller.sample2.thicknessMm,
            v => controller.sample2.thicknessMm = v);

        BindFloat(sample2BaseMu,
            () => controller.sample2.baseMuAtRefEnergy,
            v => controller.sample2.baseMuAtRefEnergy = v);

        BindFloat(sample2Edge,
            () => controller.sample2.edgeEnergyKeV,
            v => controller.sample2.edgeEnergyKeV = v);

        BindDropdown(
            chamber1GasDropdown,
            () => (int)controller.chamber1.gasType,
            v => { controller.chamber1.gasType = (BeamScenarioController.GasType)v; controller.RefreshModel(); }
        );

        BindDropdown(
            chamber2GasDropdown,
            () => (int)controller.chamber2.gasType,
            v => { controller.chamber2.gasType = (BeamScenarioController.GasType)v; controller.RefreshModel(); }
        );

        BindDropdown(
            chamber3GasDropdown,
            () => (int)controller.chamber3.gasType,
            v => { controller.chamber3.gasType = (BeamScenarioController.GasType)v; controller.RefreshModel(); }
        );

        BindFloat(chamber1Pressure,
            () => controller.chamber1.pressureBar,
            v => controller.chamber1.pressureBar = v);

        BindFloat(chamber2Pressure,
            () => controller.chamber2.pressureBar,
            v => controller.chamber2.pressureBar = v);

        BindFloat(chamber3Pressure,
            () => controller.chamber3.pressureBar,
            v => controller.chamber3.pressureBar = v);

        BindFloat(chamber1Bias,
            () => controller.chamber1.biasVoltageV,
            v => controller.chamber1.biasVoltageV = v);

        BindFloat(chamber2Bias,
            () => controller.chamber2.biasVoltageV,
            v => controller.chamber2.biasVoltageV = v);

        BindFloat(chamber3Bias,
            () => controller.chamber3.biasVoltageV,
            v => controller.chamber3.biasVoltageV = v);
    }

    // Copies the controller state into every editable widget.
    private void PullAllFromModel()
    {
        suppressCallbacks = true;

        SetDropdown(scenarioDropdown, (int)controller.CurrentScenario);
        SetDropdown(presetDropdown, (int)controller.CurrentPreset);

        if (noiseToggle != null)
            noiseToggle.SetIsOnWithoutNotify(controller.UseNoise);

        SetFloatWidget(energyKeV, controller.source.energyKeV);
        SetFloatWidget(nominalFlux, controller.source.nominalFluxPhPerSec);
        SetFloatWidget(slitWidth, controller.source.slitWidthMm);
        SetFloatWidget(slitHeight, controller.source.slitHeightMm);
        SetFloatWidget(alignX, controller.source.alignXmm);
        SetFloatWidget(alignY, controller.source.alignYmm);

        SetFloatWidget(sample1Thickness, controller.sample1.thicknessMm);
        SetFloatWidget(sample1BaseMu, controller.sample1.baseMuAtRefEnergy);
        SetFloatWidget(sample1Edge, controller.sample1.edgeEnergyKeV);

        SetFloatWidget(sample2Thickness, controller.sample2.thicknessMm);
        SetFloatWidget(sample2BaseMu, controller.sample2.baseMuAtRefEnergy);
        SetFloatWidget(sample2Edge, controller.sample2.edgeEnergyKeV);

        SetDropdown(chamber1GasDropdown, (int)controller.chamber1.gasType);
        SetDropdown(chamber2GasDropdown, (int)controller.chamber2.gasType);
        SetDropdown(chamber3GasDropdown, (int)controller.chamber3.gasType);

        SetFloatWidget(chamber1Pressure, controller.chamber1.pressureBar);
        SetFloatWidget(chamber2Pressure, controller.chamber2.pressureBar);
        SetFloatWidget(chamber3Pressure, controller.chamber3.pressureBar);

        SetFloatWidget(chamber1Bias, controller.chamber1.biasVoltageV);
        SetFloatWidget(chamber2Bias, controller.chamber2.biasVoltageV);
        SetFloatWidget(chamber3Bias, controller.chamber3.biasVoltageV);

        suppressCallbacks = false;
    }

    // Renders the latest calculated runtime values in the output fields.
    private void PushOutputs(BeamScenarioController.RuntimeState state)
    {
        PullAllFromModel();
        if (beamStateText != null)
            beamStateText.text = state.effectiveBeamOn ? "Включен" : "Выключен";

        SetText(sourceFluxText, FormatSci(state.sourceFlux));
        SetText(segment1FluxText, FormatSci(state.fluxSegment1));
        SetText(segment2FluxText, FormatSci(state.fluxSegment2));
        SetText(segment3FluxText, FormatSci(state.fluxSegment3));

        SetText(sample1TransmissionText, FormatPercent(state.sample1Transmission));
        SetText(sample2TransmissionText, FormatPercent(state.sample2Transmission));
        SetText(sample1MuText, state.sample1Mu.ToString("F4", CultureInfo.InvariantCulture));
        SetText(sample2MuText, state.sample2Mu.ToString("F4", CultureInfo.InvariantCulture));
        SetText(sample1AbsorptionText, state.absorptionSample1.ToString("F4", CultureInfo.InvariantCulture));
        SetText(sample2AbsorptionText, state.absorptionSample2.ToString("F4", CultureInfo.InvariantCulture));

        SetText(chamber1CurrentText, FormatNanoAmp(state.chamber1.currentA));
        SetText(chamber2CurrentText, FormatNanoAmp(state.chamber2.currentA));
        SetText(chamber3CurrentText, FormatNanoAmp(state.chamber3.currentA));

        SetText(chamber1AbsorbedText, (state.chamber1.absorbedFraction * 100f).ToString("F1", CultureInfo.InvariantCulture) + " %");
        SetText(chamber2AbsorbedText, (state.chamber2.absorbedFraction * 100f).ToString("F1", CultureInfo.InvariantCulture) + " %");
        SetText(chamber3AbsorbedText, (state.chamber3.absorbedFraction * 100f).ToString("F1", CultureInfo.InvariantCulture) + " %");

        SetText(chamber1CollectionText, (state.chamber1.collectionEfficiency * 100f).ToString("F1", CultureInfo.InvariantCulture) + " %");
        SetText(chamber2CollectionText, (state.chamber2.collectionEfficiency * 100f).ToString("F1", CultureInfo.InvariantCulture) + " %");
        SetText(chamber3CollectionText, (state.chamber3.collectionEfficiency * 100f).ToString("F1", CultureInfo.InvariantCulture) + " %");
    }

    // Wires one float widget to a model field.
    private void BindFloat(FloatWidget widget, Func<float> getter, Action<float> setter)
    {
        if (widget == null) return;

        if (widget.slider != null)
        {
            widget.slider.onValueChanged.RemoveAllListeners();
            widget.slider.onValueChanged.AddListener(v =>
            {
                if (suppressCallbacks) return;

                setter(v);
                SetFloatWidget(widget, v);
                controller.RefreshModel();
            });
        }

        if (widget.input != null)
        {
            widget.input.onEndEdit.RemoveAllListeners();
            widget.input.onEndEdit.AddListener(text =>
            {
                if (suppressCallbacks) return;

                if (!TryParseFloat(text, out float value))
                {
                    SetFloatWidget(widget, getter());
                    return;
                }

                setter(value);
                SetFloatWidget(widget, value);
                controller.RefreshModel();
            });
        }
    }

    // Wires one dropdown to a model enum or index value.
    private void BindDropdown(TMP_Dropdown dropdown, Func<int> getter, Action<int> setter)
    {
        if (dropdown == null) return;

        dropdown.onValueChanged.RemoveAllListeners();
        dropdown.onValueChanged.AddListener(v =>
        {
            if (suppressCallbacks) return;
            setter(v);
            SetDropdown(dropdown, getter());
        });
    }

    // Pushes one numeric value into the slider, input, and label.
    private void SetFloatWidget(FloatWidget widget, float value)
    {
        if (widget == null) return;

        string text = value.ToString(widget.format, CultureInfo.InvariantCulture);

        if (widget.slider != null)
            widget.slider.SetValueWithoutNotify(value);

        if (widget.input != null)
            widget.input.SetTextWithoutNotify(text);

        if (widget.valueLabel != null)
            widget.valueLabel.text = text;
    }

    // Updates a dropdown without triggering callbacks.
    private static void SetDropdown(TMP_Dropdown dropdown, int value)
    {
        if (dropdown != null)
            dropdown.SetValueWithoutNotify(value);
    }

    // Writes text only when the label exists.
    private static void SetText(TextMeshProUGUI label, string text)
    {
        if (label != null)
            label.text = text;
    }

    // Formats a float in compact scientific notation.
    private static string FormatSci(float value)
    {
        return value.ToString("0.###E+0", CultureInfo.InvariantCulture);
    }

    // Parses floats using invariant or current culture formats.
    private static bool TryParseFloat(string text, out float value)
    {
        return float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value) ||
               float.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out value);
    }

    // Fills a dropdown with the names of an enum type.
    private static void FillEnumDropdown<TEnum>(TMP_Dropdown dropdown) where TEnum : Enum
    {
        if (dropdown == null) return;

        dropdown.ClearOptions();
        string[] names = Enum.GetNames(typeof(TEnum));
        dropdown.AddOptions(new List<string>(names));
    }

    // Fills the scenario dropdown with localized captions.
    private void FillScenarioDropdown()
    {
        if (scenarioDropdown == null) return;

        scenarioDropdown.ClearOptions();
        scenarioDropdown.AddOptions(ScenarioOptionsRu);
    }

    // Replaces generated TMP labels with predefined captions.
    private void ApplyStaticLabels()
    {
        TextMeshProUGUI[] texts = transform.root.GetComponentsInChildren<TextMeshProUGUI>(true);
        foreach (TextMeshProUGUI text in texts)
        {
            if (LabelOverrides.TryGetValue(text.gameObject.name, out string value))
                text.text = value;
        }
    }

    // Formats a normalized value as a percentage.
    private static string FormatPercent(float value)
    {
        return (value * 100f).ToString("F1", CultureInfo.InvariantCulture);
    }

    // Formats current in nanoamps for the UI.
    private static string FormatNanoAmp(float currentA)
    {
        return (currentA * 1e9f).ToString("0.###", CultureInfo.InvariantCulture);
    }
}
