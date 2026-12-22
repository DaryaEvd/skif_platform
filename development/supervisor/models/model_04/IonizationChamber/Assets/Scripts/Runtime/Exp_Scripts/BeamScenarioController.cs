// BeamScenarioController for station 1-7 SKIF digital twin.
//
// What is taken directly from the provided project materials:
// - storage ring electron energy 3 GeV;
// - hard dipole field 2.05 T and critical energy 12.2 keV;
// - frontend acceptance 0.8 / 0.4 mrad;
// - full white beam power ~50 W, practical 13x5 mm beam on monochromator ~10 W;
// - XAFS operating apertures 13x5 mm and 13x3 mm; single-crystal mode 1x1 mm;
// - ion chamber reference hardware around 300 mm active length, 30 mm gap, 0.5-2.0 bar, up to 3 kV.
//
// What remains an engineering approximation because exact station recipes were not provided:
// - gas recommendation by photon energy;
// - sample material data if the inspector is left in the simple LinearMuAtReferenceEnergy mode;
// - monochromator throughput coefficient;
// - ion collection efficiency vs. voltage, which must be calibrated for a real chamber.
// Gas attenuation and chamber ionization are calculated with tabulated NIST XCOM coefficients and ideal-gas density.

using System;
using UnityEngine;

public class BeamScenarioController : MonoBehaviour
{
    public enum Scenario
    {
        Full = 0,
        NoRightSample = 1,
        NoSamples = 2,
        NoBeam = 3
    }

    public enum Preset
    {
        Skif17_XAFS_13x5 = 0,
        Skif17_XAFS_13x3 = 1,
        Skif17_SingleCrystal_1x1 = 2
    }

    public enum GasType
    {
        He = 0,
        N2 = 1,
        Ar = 2,
        Kr = 3
    }

    public enum SampleAttenuationMode
    {
        // Backward-compatible UI mode: baseMuAtRefEnergy is linear attenuation in 1/mm at referenceEnergyKeV.
        LinearMuAtReferenceEnergy = 0,

        // Physical mode: linear attenuation = massAttenuationCm2PerG * densityGPerCm3, with cm converted to mm.
        MassAttenuationAtReferenceEnergy = 1
    }

    [Serializable]
    public class Station17StandardParameters
    {
        [Header("Official / project reference parameters")]
        [Tooltip("Energy of the electron beam in the storage ring, GeV.")]
        public float storageRingElectronEnergyGeV = 3.0f;

        [Tooltip("Hard dipole field from project materials, T.")]
        public float dipoleFieldT = 2.05f;

        [Tooltip("Critical energy of hard dipole spectrum, keV.")]
        public float dipoleCriticalEnergyKeV = 12.2f;

        [Tooltip("Frontend acceptance horizontal, mrad.")]
        public float frontendAcceptanceHorizontalMrad = 0.8f;

        [Tooltip("Frontend acceptance vertical, mrad.")]
        public float frontendAcceptanceVerticalMrad = 0.4f;

        [Tooltip("Total white beam power from frontend, W.")]
        public float fullWhiteBeamPowerW = 50.0f;

        [Tooltip("Approximate power on monochromator for practical 13x5 mm beam, W.")]
        public float practicalBeamPowerOnMonochromatorW = 10.0f;

        [Header("Typical station geometry / apertures")]
        public float xafsWhiteBeamWidthMm = 13.0f;
        public float xafsWhiteBeamHeightMm = 5.0f;
        public float xafsReducedBeamHeightMm = 3.0f;
        public float monochromaticSlitHeightMm = 1.0f;
        public float singleCrystalBeamWidthMm = 1.0f;
        public float singleCrystalBeamHeightMm = 1.0f;
        public float alignmentSearchFractionOfOpening = 0.3333333f;

        [Header("Chamber reference hardware")]
        [Tooltip("Typical spectroscopy chamber electrode length, mm.")]
        public float chamberActiveLengthMm = 300.0f;

        [Tooltip("Typical spectroscopy chamber gap, mm.")]
        public float chamberGapMm = 30.0f;

        [Tooltip("Working pressure range from chamber datasheet, bar abs.")]
        public Vector2 chamberPressureRangeBar = new Vector2(0.5f, 2.0f);

        [Tooltip("Maximum operating voltage from chamber datasheet, V.")]
        public float chamberMaxBiasV = 3000.0f;

        [Tooltip("Typical kapton / polymer / window transmission lumped coefficient.")]
        [Range(0.5f, 1.0f)]
        public float defaultWindowTransmission = 0.985f;
    }

    [Serializable]
    public class SourceSettings
    {
        [Header("Photon beam parameters")]
        public float energyKeV = 5.5f;
        public float nominalFluxPhPerSec = 9.0e11f;
        public float slitWidthMm = 13.0f;
        public float slitHeightMm = 5.0f;
        public float alignXmm = 0.0f;
        public float alignYmm = 0.0f;

        [Header("Source state")]
        public bool frontendShutterOpen = true;
        public bool stationShutterOpen = true;

        [Tooltip("Optional global factor for monochromator / optics throughput.")]
        [Range(0.0f, 1.0f)]
        public float opticsTransmission = 1.0f;

        [Tooltip("If true, the controller will derive reference white-beam power at the current slit size from the station defaults.")]
        public bool evaluatePowerFromStationReference = true;
    }

    [Serializable]
    public class SampleSettings
    {
        public bool installed = true;
        public float thicknessMm = 0.10f;

        [Tooltip("How the sample attenuation coefficient is interpreted.")]
        public SampleAttenuationMode attenuationMode = SampleAttenuationMode.LinearMuAtReferenceEnergy;

        [Tooltip("Backward-compatible mode: linear attenuation coefficient in 1/mm at referenceEnergyKeV.")]
        public float baseMuAtRefEnergy = 1.20f;

        [Tooltip("Physical mode: material density in g/cm^3.")]
        public float densityGPerCm3 = 1.0f;

        [Tooltip("Physical mode: mass attenuation coefficient mu/rho in cm^2/g at referenceEnergyKeV. Take it from NIST XCOM or measured data.")]
        public float massAttenuationCm2PerGAtRefEnergy = 12.0f;

        public float edgeEnergyKeV = 5.50f;

        [Tooltip("Approximate edge-jump multiplier used only when no full material table is supplied.")]
        [Range(1.0f, 5.0f)]
        public float edgeJumpFactor = 1.0f;

        [Tooltip("Reference energy for the attenuation coefficient, keV.")]
        public float referenceEnergyKeV = 5.5f;
    }

    [Serializable]
    public class ChamberSettings
    {
        public GasType gasType = GasType.N2;
        public float pressureBar = 1.0f;
        public float biasVoltageV = 250.0f;
        public float activeLengthMm = 300.0f;
        public float electrodeGapMm = 30.0f;

        [Tooltip("Gas temperature for ideal-gas density, Celsius.")]
        public float gasTemperatureC = 20.0f;

        [Tooltip("Empirical collection-efficiency scale in V/(mm*bar). Lower means saturation is reached earlier.")]
        public float collectionSaturationFieldVPerMmBar = 4.5f;

        [Range(0.5f, 1.0f)]
        public float windowTransmission = 0.985f;

        [Tooltip("Small additive dark current, A.")]
        public float darkCurrentA = 0.0f;
    }

    [Serializable]
    public struct ChamberState
    {
        public float fluxIn;
        public float fluxAfterWindow;
        public float absorbedFraction;
        public float transmittedFraction;
        public float collectionEfficiency;
        public float currentA;
    }

    [Serializable]
    public struct RuntimeState
    {
        public bool effectiveBeamOn;
        public float sourceFlux;
        public float sourcePowerW;
        public float whiteBeamPowerW;
        public float fluxSegment1;
        public float fluxSegment2;
        public float fluxSegment3;
        public float sample1Transmission;
        public float sample2Transmission;
        public float sample1Mu;
        public float sample2Mu;
        public float absorptionSample1;
        public float absorptionSample2;
        public ChamberState chamber1;
        public ChamberState chamber2;
        public ChamberState chamber3;
    }

    [Header("Scene bindings")]
    [SerializeField] private GameObject sample1Object;
    [SerializeField] private GameObject sample2Object;
    [SerializeField] private GameObject cylinder1;
    [SerializeField] private GameObject cylinder2;
    [SerializeField] private GameObject cylinder3;

    [Header("Optional beam materials")]
    [SerializeField] private Material beamStrongMaterial;
    [SerializeField] private Material beamMediumMaterial;
    [SerializeField] private Material beamWeakMaterial;

    [Header("Scenario / preset")]
    [SerializeField] private Scenario startScenario = Scenario.Full;
    [SerializeField] private Preset startPreset = Preset.Skif17_XAFS_13x5;
    [SerializeField] private bool applyOnStart = true;
    [SerializeField] private bool autoRecalculateEveryFrame = false;

    [Header("Standard station parameters")]
    public Station17StandardParameters skif17 = new Station17StandardParameters();

    [Header("Beam source")]
    public SourceSettings source = new SourceSettings();

    [Header("Samples")]
    public SampleSettings sample1 = new SampleSettings();
    public SampleSettings sample2 = new SampleSettings();

    [Header("Chambers")]
    public ChamberSettings chamber1 = new ChamberSettings();
    public ChamberSettings chamber2 = new ChamberSettings();
    public ChamberSettings chamber3 = new ChamberSettings();

    [Header("Model switches")]
    [SerializeField] private bool enableChamberBeamAttenuation = true;
    [SerializeField] private bool autoRecommendGasByEnergy = true;
    [SerializeField] private bool autoClampToStationRanges = true;
    [SerializeField] private bool simulateMonochromatorThroughput = true;
    [SerializeField] private float monochromatorTransmission = 0.12f;
    [SerializeField] private float noiseAmplitudeFraction = 0.01f;

    public event Action<RuntimeState> ModelUpdated;

    public RuntimeState State => state;
    public Scenario CurrentScenario => currentScenario;
    public Preset CurrentPreset => currentPreset;

    public bool UseNoise
    {
        get => useNoise;
        set
        {
            if (useNoise == value)
                return;

            useNoise = value;
            RefreshModel();
        }
    }

    private RuntimeState state;
    private Scenario currentScenario;
    private Preset currentPreset;
    private bool useNoise;
    private Renderer cylinder1Renderer;
    private Renderer cylinder2Renderer;
    private Renderer cylinder3Renderer;

    private const float ElectronChargeC = 1.602176634e-19f;

    // Caches renderer references used by the beam visuals.
    private void Awake()
    {
        cylinder1Renderer = GetRenderer(cylinder1);
        cylinder2Renderer = GetRenderer(cylinder2);
        cylinder3Renderer = GetRenderer(cylinder3);
    }

    // Applies the configured startup preset and scenario.
    private void Start()
    {
        if (!applyOnStart)
            return;

        ApplyPreset(startPreset, false);
        ApplyScenario(startScenario, false);
        RefreshModel();
    }

    // Recalculates continuously when live refresh is enabled.
    private void Update()
    {
        if (autoRecalculateEveryFrame)
            RefreshModel();
    }

    // Clamps editable values when they change in the inspector.
    private void OnValidate()
    {
        if (autoClampToStationRanges)
            ClampParameters();
    }

    [ContextMenu("Refresh model")]
    // Recomputes runtime values, updates visuals, and emits a change event.
    public void RefreshModel()
    {
        if (autoClampToStationRanges)
            ClampParameters();

        state = EvaluateRuntimeState();
        ApplyVisualState(state);
        ModelUpdated?.Invoke(state);
    }

    // Applies a scenario chosen by numeric UI index.
    public void ApplyScenario(int scenarioIndex)
    {
        ApplyScenario((Scenario)Mathf.Clamp(scenarioIndex, 0, Enum.GetValues(typeof(Scenario)).Length - 1));
    }

    // Applies one predefined runtime scenario.
    public void ApplyScenario(Scenario scenario)
    {
        ApplyScenario(scenario, true);
    }

    // Applies one predefined station preset.
    public void ApplyPreset(Preset preset)
    {
        ApplyPreset(preset, true);
    }

    // Shortcut for the full scenario.
    public void SetScenario1() => ApplyScenario(Scenario.Full);
    // Shortcut for the no-right-sample scenario.
    public void SetScenario2() => ApplyScenario(Scenario.NoRightSample);
    // Shortcut for the no-samples scenario.
    public void SetScenario3() => ApplyScenario(Scenario.NoSamples);
    // Shortcut for the no-beam scenario.
    public void SetScenario4() => ApplyScenario(Scenario.NoBeam);

    [ContextMenu("Apply preset: XAFS 13x5")]
    // Shortcut for the 13x5 XAFS preset.
    public void ApplyPresetXafs13x5() => ApplyPreset(Preset.Skif17_XAFS_13x5);

    [ContextMenu("Apply preset: XAFS 13x3")]
    // Shortcut for the 13x3 XAFS preset.
    public void ApplyPresetXafs13x3() => ApplyPreset(Preset.Skif17_XAFS_13x3);

    [ContextMenu("Apply preset: Single crystal 1x1")]
    // Shortcut for the single-crystal preset.
    public void ApplyPresetSingleCrystal() => ApplyPreset(Preset.Skif17_SingleCrystal_1x1);

    // Estimates white-beam power from the current slit opening.
    public float EstimateWhiteBeamPowerW()
    {
        float refArea = Mathf.Max(0.001f, skif17.xafsWhiteBeamWidthMm * skif17.xafsWhiteBeamHeightMm);
        float currentArea = Mathf.Max(0.001f, source.slitWidthMm * source.slitHeightMm);
        float areaScale = Mathf.Clamp01(currentArea / refArea);
        return skif17.practicalBeamPowerOnMonochromatorW * areaScale;
    }

    // Converts beam power into photon flux at the given energy.
    public float EstimatePhotonFluxFromPower(float powerW, float energyKeV)
    {
        float photonEnergyJ = Mathf.Max(1e-9f, energyKeV) * 1000.0f * ElectronChargeC;
        return powerW / photonEnergyJ;
    }

    // Applies a scenario and optionally refreshes the model immediately.
    private void ApplyScenario(Scenario scenario, bool refresh)
    {
        currentScenario = scenario;

        switch (scenario)
        {
            case Scenario.Full:
                source.frontendShutterOpen = true;
                source.stationShutterOpen = true;
                sample1.installed = true;
                sample2.installed = true;
                break;

            case Scenario.NoRightSample:
                source.frontendShutterOpen = true;
                source.stationShutterOpen = true;
                sample1.installed = true;
                sample2.installed = false;
                break;

            case Scenario.NoSamples:
                source.frontendShutterOpen = true;
                source.stationShutterOpen = true;
                sample1.installed = false;
                sample2.installed = false;
                break;

            case Scenario.NoBeam:
                source.stationShutterOpen = false;
                sample1.installed = true;
                sample2.installed = true;
                break;
        }

        if (refresh)
            RefreshModel();
    }

    // Applies preset defaults and optionally refreshes the model immediately.
    private void ApplyPreset(Preset preset, bool refresh)
    {
        currentPreset = preset;

        chamber1.activeLengthMm = skif17.chamberActiveLengthMm;
        chamber2.activeLengthMm = skif17.chamberActiveLengthMm;
        chamber3.activeLengthMm = skif17.chamberActiveLengthMm;

        chamber1.electrodeGapMm = skif17.chamberGapMm;
        chamber2.electrodeGapMm = skif17.chamberGapMm;
        chamber3.electrodeGapMm = skif17.chamberGapMm;

        chamber1.windowTransmission = skif17.defaultWindowTransmission;
        chamber2.windowTransmission = skif17.defaultWindowTransmission;
        chamber3.windowTransmission = skif17.defaultWindowTransmission;

        source.alignXmm = 0.0f;
        source.alignYmm = 0.0f;
        source.frontendShutterOpen = true;
        source.stationShutterOpen = true;

        switch (preset)
        {
            case Preset.Skif17_XAFS_13x5:
                source.energyKeV = 5.5f;
                source.slitWidthMm = skif17.xafsWhiteBeamWidthMm;
                source.slitHeightMm = skif17.xafsWhiteBeamHeightMm;
                source.nominalFluxPhPerSec = 9.0e11f;
                sample1.installed = true;
                sample2.installed = true;
                sample1.thicknessMm = 0.10f;
                sample2.thicknessMm = 0.10f;
                sample1.edgeEnergyKeV = 5.5f;
                sample2.edgeEnergyKeV = 5.5f;
                chamber1.biasVoltageV = 250.0f;
                chamber2.biasVoltageV = 300.0f;
                chamber3.biasVoltageV = 300.0f;
                chamber1.pressureBar = 1.0f;
                chamber2.pressureBar = 1.0f;
                chamber3.pressureBar = 1.0f;
                break;

            case Preset.Skif17_XAFS_13x3:
                source.energyKeV = 5.5f;
                source.slitWidthMm = skif17.xafsWhiteBeamWidthMm;
                source.slitHeightMm = skif17.xafsReducedBeamHeightMm;
                source.nominalFluxPhPerSec = 6.0e11f;
                sample1.installed = true;
                sample2.installed = true;
                sample1.thicknessMm = 0.10f;
                sample2.thicknessMm = 0.10f;
                sample1.edgeEnergyKeV = 5.5f;
                sample2.edgeEnergyKeV = 5.5f;
                chamber1.biasVoltageV = 250.0f;
                chamber2.biasVoltageV = 300.0f;
                chamber3.biasVoltageV = 300.0f;
                chamber1.pressureBar = 1.0f;
                chamber2.pressureBar = 1.0f;
                chamber3.pressureBar = 1.0f;
                break;

            case Preset.Skif17_SingleCrystal_1x1:
                source.energyKeV = 12.0f;
                source.slitWidthMm = skif17.singleCrystalBeamWidthMm;
                source.slitHeightMm = skif17.singleCrystalBeamHeightMm;
                source.nominalFluxPhPerSec = 8.0e10f;
                sample1.installed = false;
                sample2.installed = false;
                sample1.thicknessMm = 0.0f;
                sample2.thicknessMm = 0.0f;
                chamber1.biasVoltageV = 400.0f;
                chamber2.biasVoltageV = 400.0f;
                chamber3.biasVoltageV = 400.0f;
                chamber1.pressureBar = 0.8f;
                chamber2.pressureBar = 0.8f;
                chamber3.pressureBar = 0.8f;
                break;
        }

        if (autoRecommendGasByEnergy)
            ApplyGasRecommendationsForEnergy(source.energyKeV);

        if (refresh)
            RefreshModel();
    }

    // Chooses chamber gases from simple energy-based heuristics.
    private void ApplyGasRecommendationsForEnergy(float energyKeV)
    {
        if (energyKeV < 7.0f)
        {
            chamber1.gasType = GasType.He;
            chamber2.gasType = GasType.N2;
            chamber3.gasType = GasType.N2;
        }
        else if (energyKeV < 12.0f)
        {
            chamber1.gasType = GasType.N2;
            chamber2.gasType = GasType.N2;
            chamber3.gasType = GasType.Ar;
        }
        else if (energyKeV < 20.0f)
        {
            chamber1.gasType = GasType.N2;
            chamber2.gasType = GasType.Ar;
            chamber3.gasType = GasType.Kr;
        }
        else
        {
            chamber1.gasType = GasType.Ar;
            chamber2.gasType = GasType.Kr;
            chamber3.gasType = GasType.Kr;
        }
    }

    // Evaluates the full beamline state from the current inputs.
    private RuntimeState EvaluateRuntimeState()
    {
        RuntimeState result = new RuntimeState();
        result.effectiveBeamOn = source.frontendShutterOpen && source.stationShutterOpen;

        float photonFlux = result.effectiveBeamOn ? Mathf.Max(0.0f, source.nominalFluxPhPerSec) : 0.0f;
        photonFlux *= EvaluateSlitTransmissionFactor(source.slitWidthMm, source.slitHeightMm);
        photonFlux *= EvaluateAlignmentFactor(source.alignXmm, source.alignYmm, source.slitWidthMm, source.slitHeightMm);
        photonFlux *= Mathf.Clamp01(source.opticsTransmission);
        if (simulateMonochromatorThroughput)
            photonFlux *= Mathf.Clamp01(monochromatorTransmission);

        if (useNoise)
            photonFlux *= EvaluateNoiseFactor();

        result.sourceFlux = photonFlux;
        result.sourcePowerW = PhotonFluxToPowerW(photonFlux, source.energyKeV);
        result.whiteBeamPowerW = source.evaluatePowerFromStationReference && result.effectiveBeamOn ? EstimateWhiteBeamPowerW() : 0.0f;

        result.sample1Mu = EvaluateSampleMu(source.energyKeV, sample1);
        result.sample2Mu = EvaluateSampleMu(source.energyKeV, sample2);
        result.sample1Transmission = sample1.installed ? Mathf.Exp(-result.sample1Mu * Mathf.Max(0.0f, sample1.thicknessMm)) : 1.0f;
        result.sample2Transmission = sample2.installed ? Mathf.Exp(-result.sample2Mu * Mathf.Max(0.0f, sample2.thicknessMm)) : 1.0f;
        result.absorptionSample1 = 1.0f - result.sample1Transmission;
        result.absorptionSample2 = 1.0f - result.sample2Transmission;

        // Physical XAFS order: I0 chamber before the first sample, then sample1, I1 chamber,
        // optional sample2/reference/filter, and I2 chamber.
        result.chamber1 = EvaluateChamber(result.sourceFlux, source.energyKeV, chamber1);
        float fluxAfterChamber1 = enableChamberBeamAttenuation
            ? result.chamber1.fluxAfterWindow * result.chamber1.transmittedFraction
            : result.chamber1.fluxAfterWindow;

        float fluxAfterSample1 = fluxAfterChamber1 * result.sample1Transmission;
        result.fluxSegment1 = fluxAfterSample1;

        result.chamber2 = EvaluateChamber(fluxAfterSample1, source.energyKeV, chamber2);
        float fluxAfterChamber2 = enableChamberBeamAttenuation
            ? result.chamber2.fluxAfterWindow * result.chamber2.transmittedFraction
            : result.chamber2.fluxAfterWindow;

        float fluxAfterSample2 = fluxAfterChamber2 * result.sample2Transmission;
        result.fluxSegment2 = fluxAfterSample2;

        result.chamber3 = EvaluateChamber(fluxAfterSample2, source.energyKeV, chamber3);
        result.fluxSegment3 = enableChamberBeamAttenuation
            ? result.chamber3.fluxAfterWindow * result.chamber3.transmittedFraction
            : result.chamber3.fluxAfterWindow;

        return result;
    }

    // Evaluates attenuation and current for one ionization chamber.
    private ChamberState EvaluateChamber(float fluxIn, float energyKeV, ChamberSettings chamber)
    {
        ChamberState chamberState = new ChamberState();
        chamberState.fluxIn = Mathf.Max(0.0f, fluxIn);
        chamberState.fluxAfterWindow = chamberState.fluxIn * Mathf.Clamp01(chamber.windowTransmission);

        GasCoefficients gas = EvaluateGasCoefficients(chamber.gasType, energyKeV, chamber.pressureBar, chamber.gasTemperatureC);
        float activeLengthCm = Mathf.Max(0.0f, chamber.activeLengthMm) * 0.1f;

        // transmittedFraction uses the total narrow-beam attenuation coefficient mu/rho.
        chamberState.transmittedFraction = Mathf.Exp(-gas.muCmInv * activeLengthCm);
        chamberState.transmittedFraction = Mathf.Clamp01(chamberState.transmittedFraction);

        // absorbedFraction is the deposited-energy fraction and uses mu_en/rho.
        // This is the part that creates ion pairs and therefore current.
        chamberState.absorbedFraction = 1.0f - Mathf.Exp(-gas.muEnergyAbsCmInv * activeLengthCm);
        chamberState.absorbedFraction = Mathf.Clamp01(chamberState.absorbedFraction);

        float fieldVPerMm = chamber.biasVoltageV / Mathf.Max(1.0f, chamber.electrodeGapMm);
        float reducedField = fieldVPerMm / Mathf.Max(0.001f, chamber.pressureBar);
        float saturationScale = Mathf.Max(0.001f, chamber.collectionSaturationFieldVPerMmBar);
        chamberState.collectionEfficiency = 1.0f - Mathf.Exp(-reducedField / saturationScale);
        chamberState.collectionEfficiency = Mathf.Clamp(chamberState.collectionEfficiency, 0.0f, 0.9995f);

        float energyAbsorbedRatePhPerSecEquivalent = chamberState.fluxAfterWindow * chamberState.absorbedFraction;
        float chargePerFullyAbsorbedPhoton = EvaluateChargePerAbsorbedPhotonC(chamber.gasType, energyKeV);
        chamberState.currentA = energyAbsorbedRatePhPerSecEquivalent * chargePerFullyAbsorbedPhoton * chamberState.collectionEfficiency
                                + Mathf.Max(0.0f, chamber.darkCurrentA);

        if (useNoise)
            chamberState.currentA *= EvaluateNoiseFactor();

        return chamberState;
    }

    // Scales the source flux by the current slit area.
    private float EvaluateSlitTransmissionFactor(float widthMm, float heightMm)
    {
        float refArea = Mathf.Max(0.001f, skif17.xafsWhiteBeamWidthMm * skif17.xafsWhiteBeamHeightMm);
        float currentArea = Mathf.Max(0.0f, widthMm) * Mathf.Max(0.0f, heightMm);
        return Mathf.Clamp01(currentArea / refArea);
    }

    // Approximates beam loss caused by source misalignment.
    private static float EvaluateAlignmentFactor(float xMm, float yMm, float slitWidthMm, float slitHeightMm)
    {
        float sigmaX = Mathf.Max(0.25f, slitWidthMm * 0.20f);
        float sigmaY = Mathf.Max(0.25f, slitHeightMm * 0.20f);
        float gx = Mathf.Exp(-(xMm * xMm) / (2.0f * sigmaX * sigmaX));
        float gy = Mathf.Exp(-(yMm * yMm) / (2.0f * sigmaY * sigmaY));
        return Mathf.Clamp01(gx * gy);
    }

    // Estimates the sample attenuation coefficient at the current energy.
    private static float EvaluateSampleMu(float energyKeV, SampleSettings sample)
    {
        float referenceEnergy = Mathf.Max(0.1f, sample.referenceEnergyKeV);
        float currentEnergy = Mathf.Max(0.1f, energyKeV);

        float muPerMmAtReference;
        if (sample.attenuationMode == SampleAttenuationMode.MassAttenuationAtReferenceEnergy)
        {
            float muPerCm = Mathf.Max(0.0f, sample.massAttenuationCm2PerGAtRefEnergy)
                            * Mathf.Max(0.0f, sample.densityGPerCm3);
            muPerMmAtReference = muPerCm * 0.1f;
        }
        else
        {
            muPerMmAtReference = Mathf.Max(0.0f, sample.baseMuAtRefEnergy);
        }

        // If a full material table is unavailable, photoelectric attenuation away from edges roughly follows E^-3.
        // For quantitative work, replace this with tabulated mu/rho(E) for the real sample composition.
        float energyScale = Mathf.Pow(referenceEnergy / currentEnergy, 3.0f);
        float mu = muPerMmAtReference * energyScale;

        if (sample.edgeJumpFactor > 1.0f && currentEnergy >= sample.edgeEnergyKeV)
            mu *= Mathf.Max(1.0f, sample.edgeJumpFactor);

        return mu;
    }

    private struct GasCoefficients
    {
        public float muCmInv;
        public float muEnergyAbsCmInv;
    }

    private class GasXcomData
    {
        public readonly float molarMassGPerMol;
        public readonly float wIonEv;
        public readonly float[] energyKeV;
        public readonly float[] muOverRhoCm2PerG;
        public readonly float[] muEnOverRhoCm2PerG;

        // Stores one tabulated attenuation dataset for a gas.
        public GasXcomData(float molarMassGPerMol, float wIonEv, float[] energyKeV, float[] muOverRhoCm2PerG, float[] muEnOverRhoCm2PerG)
        {
            this.molarMassGPerMol = molarMassGPerMol;
            this.wIonEv = wIonEv;
            this.energyKeV = energyKeV;
            this.muOverRhoCm2PerG = muOverRhoCm2PerG;
            this.muEnOverRhoCm2PerG = muEnOverRhoCm2PerG;
        }
    }

    // NIST XCOM tabulated mass attenuation and mass energy-absorption coefficients.
    // Energies are keV; coefficients are cm^2/g. Nitrogen is used for N2 gas by mass.
    private static readonly GasXcomData HeXcom = new GasXcomData(
        4.002602f, 41.0f,
        new[] { 1f, 1.5f, 2f, 3f, 4f, 5f, 6f, 8f, 10f, 15f, 20f, 30f },
        new[] { 60.84f, 16.76f, 6.863f, 2.007f, 0.9329f, 0.5766f, 0.4195f, 0.2933f, 0.2476f, 0.2092f, 0.1960f, 0.1838f },
        new[] { 60.45f, 16.38f, 6.503f, 1.681f, 0.6379f, 0.3061f, 0.1671f, 0.06446f, 0.03260f, 0.01246f, 0.009410f, 0.01003f });

    private static readonly GasXcomData N2Xcom = new GasXcomData(
        28.0134f, 34.8f,
        new[] { 1f, 1.5f, 2f, 3f, 4f, 5f, 6f, 8f, 10f, 15f, 20f, 30f },
        new[] { 3311f, 1083f, 476.9f, 145.6f, 61.66f, 31.44f, 18.09f, 7.562f, 3.879f, 1.236f, 0.6178f, 0.3066f },
        new[] { 3306f, 1080f, 475.5f, 144.7f, 60.94f, 30.86f, 17.59f, 7.170f, 3.545f, 0.9715f, 0.3867f, 0.1099f });

    private static readonly GasXcomData ArXcom = new GasXcomData(
        39.948f, 26.4f,
        new[] { 1f, 1.5f, 2f, 3f, 3.2029f, 3.2030f, 4f, 5f, 6f, 8f, 10f, 15f, 20f, 30f },
        new[] { 3184f, 1105f, 512.0f, 170.3f, 142.4f, 1275f, 757.2f, 422.5f, 259.3f, 118.0f, 63.16f, 19.83f, 8.629f, 2.697f },
        new[] { 3180f, 1102f, 509.3f, 168.2f, 140.3f, 1153f, 697.9f, 395.3f, 244.9f, 112.5f, 60.38f, 18.86f, 8.074f, 2.382f });

    private static readonly GasXcomData KrXcom = new GasXcomData(
        83.798f, 24.0f,
        new[] { 1f, 1.5f, 1.6749f, 1.6750f, 1.7272f, 1.7273f, 1.9210f, 1.9211f, 2f, 3f, 4f, 5f, 6f, 8f, 10f, 14.3256f, 14.3257f, 15f, 20f, 30f },
        new[] { 2854f, 1093f, 836.1f, 3909f, 3166f, 4566f, 3482f, 3948f, 3599f, 1305f, 618.6f, 342.5f, 210.1f, 96.51f, 52.57f, 19.71f, 131.3f, 116.8f, 55.48f, 18.54f },
        new[] { 2848f, 1087f, 830.5f, 3842f, 3114f, 4484f, 3425f, 3882f, 3541f, 1288f, 610.1f, 337.1f, 206.0f, 93.71f, 50.44f, 18.36f, 66.04f, 61.12f, 35.09f, 13.65f });

    // Converts tabulated gas data into linear attenuation coefficients.
    private static GasCoefficients EvaluateGasCoefficients(GasType gasType, float energyKeV, float pressureBar, float temperatureC)
    {
        GasXcomData data = GetGasXcomData(gasType);
        float densityGPerCm3 = EvaluateIdealGasDensityGPerCm3(data.molarMassGPerMol, pressureBar, temperatureC);

        float muOverRho = LogLogInterpolate(energyKeV, data.energyKeV, data.muOverRhoCm2PerG);
        float muEnOverRho = LogLogInterpolate(energyKeV, data.energyKeV, data.muEnOverRhoCm2PerG);

        GasCoefficients coeffs = new GasCoefficients();
        coeffs.muCmInv = muOverRho * densityGPerCm3;
        coeffs.muEnergyAbsCmInv = muEnOverRho * densityGPerCm3;
        return coeffs;
    }

    // Returns the XCOM table that matches the selected gas.
    private static GasXcomData GetGasXcomData(GasType gasType)
    {
        switch (gasType)
        {
            case GasType.He:
                return HeXcom;
            case GasType.Ar:
                return ArXcom;
            case GasType.Kr:
                return KrXcom;
            case GasType.N2:
            default:
                return N2Xcom;
        }
    }

    // Returns the linear attenuation coefficient for one gas setup.
    private static float EvaluateGasMuCmInv(GasType gasType, float energyKeV, float pressureBar)
    {
        return EvaluateGasCoefficients(gasType, energyKeV, pressureBar, 20.0f).muCmInv;
    }

    // Estimates gas density from the ideal gas law.
    private static float EvaluateIdealGasDensityGPerCm3(float molarMassGPerMol, float pressureBar, float temperatureC)
    {
        const float gasConstantJPerMolK = 8.314462618f;
        const float barToPa = 100000.0f;

        float pressurePa = Mathf.Max(0.0f, pressureBar) * barToPa;
        float temperatureK = Mathf.Max(1.0f, temperatureC + 273.15f);
        float molarMassKgPerMol = molarMassGPerMol * 0.001f;
        float densityKgPerM3 = pressurePa * molarMassKgPerMol / (gasConstantJPerMolK * temperatureK);
        return densityKgPerM3 * 0.001f;
    }

    // Interpolates tabulated attenuation values in log-log space.
    private static float LogLogInterpolate(float energyKeV, float[] energies, float[] values)
    {
        float e = Mathf.Max(energies[0], energyKeV);

        if (e <= energies[0])
            return values[0];

        for (int i = 1; i < energies.Length; i++)
        {
            if (e <= energies[i])
            {
                float x0 = Mathf.Log(energies[i - 1]);
                float x1 = Mathf.Log(energies[i]);
                float y0 = Mathf.Log(Mathf.Max(1e-30f, values[i - 1]));
                float y1 = Mathf.Log(Mathf.Max(1e-30f, values[i]));
                float t = Mathf.InverseLerp(x0, x1, Mathf.Log(e));
                return Mathf.Exp(Mathf.Lerp(y0, y1, t));
            }
        }

        return values[values.Length - 1];
    }

    // Estimates generated charge for one fully absorbed photon.
    private static float EvaluateChargePerAbsorbedPhotonC(GasType gasType, float energyKeV)
    {
        float wIonEv = GetGasXcomData(gasType).wIonEv;
        float ionPairs = Mathf.Max(0.0f, energyKeV) * 1000.0f / Mathf.Max(0.001f, wIonEv);
        return ionPairs * ElectronChargeC;
    }

    // Converts photon flux back into beam power.
    private float PhotonFluxToPowerW(float photonFlux, float energyKeV)
    {
        return photonFlux * (Mathf.Max(0.0f, energyKeV) * 1000.0f * ElectronChargeC);
    }

    // Generates a small random multiplier for demo noise.
    private float EvaluateNoiseFactor()
    {
        float amplitude = Mathf.Clamp(noiseAmplitudeFraction, 0.0f, 0.25f);
        return 1.0f + UnityEngine.Random.Range(-amplitude, amplitude);
    }

    // Applies the calculated runtime state to scene objects and materials.
    private void ApplyVisualState(RuntimeState runtime)
    {
        SetObjectActive(sample1Object, sample1.installed);
        SetObjectActive(sample2Object, sample2.installed);

        bool beamOn = runtime.effectiveBeamOn && runtime.sourceFlux > 0.0f;
        SetObjectActive(cylinder1, beamOn && runtime.fluxSegment1 > 0.0f);
        SetObjectActive(cylinder2, beamOn && runtime.fluxSegment2 > 0.0f);
        SetObjectActive(cylinder3, beamOn && runtime.fluxSegment3 > 0.0f);

        ApplyBeamMaterial(cylinder1Renderer, ChooseBeamMaterial(runtime.fluxSegment1, runtime.sourceFlux));
        ApplyBeamMaterial(cylinder2Renderer, ChooseBeamMaterial(runtime.fluxSegment2, runtime.sourceFlux));
        ApplyBeamMaterial(cylinder3Renderer, ChooseBeamMaterial(runtime.fluxSegment3, runtime.sourceFlux));
    }

    // Chooses a beam material from the current relative flux.
    private Material ChooseBeamMaterial(float flux, float referenceFlux)
    {
        float ratio = flux / Mathf.Max(1.0f, referenceFlux);
        if (ratio > 0.66f)
            return beamStrongMaterial;
        if (ratio > 0.33f)
            return beamMediumMaterial;
        return beamWeakMaterial;
    }

    // Assigns a shared material when both renderer and material exist.
    private static void ApplyBeamMaterial(Renderer renderer, Material material)
    {
        if (renderer == null || material == null)
            return;

        renderer.sharedMaterial = material;
    }

    // Clamps editable inputs to safe station limits.
    private void ClampParameters()
    {
        source.energyKeV = Mathf.Clamp(source.energyKeV, 1.0f, 30.0f);
        source.nominalFluxPhPerSec = Mathf.Max(0.0f, source.nominalFluxPhPerSec);
        source.slitWidthMm = Mathf.Clamp(source.slitWidthMm, 0.0f, skif17.xafsWhiteBeamWidthMm);
        source.slitHeightMm = Mathf.Clamp(source.slitHeightMm, 0.0f, skif17.xafsWhiteBeamHeightMm);

        sample1.thicknessMm = Mathf.Clamp(sample1.thicknessMm, 0.0f, 5.0f);
        sample2.thicknessMm = Mathf.Clamp(sample2.thicknessMm, 0.0f, 5.0f);
        sample1.baseMuAtRefEnergy = Mathf.Max(0.0f, sample1.baseMuAtRefEnergy);
        sample2.baseMuAtRefEnergy = Mathf.Max(0.0f, sample2.baseMuAtRefEnergy);
        sample1.densityGPerCm3 = Mathf.Max(0.0f, sample1.densityGPerCm3);
        sample2.densityGPerCm3 = Mathf.Max(0.0f, sample2.densityGPerCm3);
        sample1.massAttenuationCm2PerGAtRefEnergy = Mathf.Max(0.0f, sample1.massAttenuationCm2PerGAtRefEnergy);
        sample2.massAttenuationCm2PerGAtRefEnergy = Mathf.Max(0.0f, sample2.massAttenuationCm2PerGAtRefEnergy);
        sample1.referenceEnergyKeV = Mathf.Clamp(sample1.referenceEnergyKeV, 0.1f, 200.0f);
        sample2.referenceEnergyKeV = Mathf.Clamp(sample2.referenceEnergyKeV, 0.1f, 200.0f);

        ClampChamber(chamber1);
        ClampChamber(chamber2);
        ClampChamber(chamber3);
    }

    // Clamps one chamber configuration to valid ranges.
    private void ClampChamber(ChamberSettings chamber)
    {
        chamber.pressureBar = Mathf.Clamp(chamber.pressureBar, skif17.chamberPressureRangeBar.x, skif17.chamberPressureRangeBar.y);
        chamber.biasVoltageV = Mathf.Clamp(chamber.biasVoltageV, 0.0f, skif17.chamberMaxBiasV);
        chamber.activeLengthMm = Mathf.Max(1.0f, chamber.activeLengthMm);
        chamber.electrodeGapMm = Mathf.Max(1.0f, chamber.electrodeGapMm);
        chamber.gasTemperatureC = Mathf.Clamp(chamber.gasTemperatureC, -50.0f, 100.0f);
        chamber.collectionSaturationFieldVPerMmBar = Mathf.Max(0.001f, chamber.collectionSaturationFieldVPerMmBar);
        chamber.windowTransmission = Mathf.Clamp(chamber.windowTransmission, 0.5f, 1.0f);
        chamber.darkCurrentA = Mathf.Max(0.0f, chamber.darkCurrentA);
    }

    // Returns the renderer attached to a scene binding, if any.
    private static Renderer GetRenderer(GameObject go)
    {
        return go != null ? go.GetComponent<Renderer>() : null;
    }

    // Toggles a scene object only when its active state changes.
    private static void SetObjectActive(GameObject go, bool active)
    {
        if (go != null && go.activeSelf != active)
            go.SetActive(active);
    }
}
