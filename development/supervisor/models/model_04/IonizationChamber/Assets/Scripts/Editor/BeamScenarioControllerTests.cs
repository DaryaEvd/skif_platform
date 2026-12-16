using NUnit.Framework;
using UnityEngine;

public class BeamScenarioControllerTests
{
    [Test]
    // Verifies that white-beam power scales with the slit area ratio.
    public void EstimateWhiteBeamPowerW_ScalesWithSlitArea()
    {
        GameObject go = new GameObject("Test_BeamScenarioController");

        try
        {
            BeamScenarioController controller = go.AddComponent<BeamScenarioController>();
            controller.skif17.practicalBeamPowerOnMonochromatorW = 10f;
            controller.skif17.xafsWhiteBeamWidthMm = 13f;
            controller.skif17.xafsWhiteBeamHeightMm = 5f;
            controller.source.slitWidthMm = 6.5f;
            controller.source.slitHeightMm = 5f;

            float power = controller.EstimateWhiteBeamPowerW();

            Assert.That(power, Is.EqualTo(5f).Within(0.0001f));
        }
        finally
        {
            Object.DestroyImmediate(go);
        }
    }

    [Test]
    // Verifies that a closed station shutter removes the effective beam.
    public void RefreshModel_WhenStationShutterClosed_ReportsZeroBeam()
    {
        GameObject go = new GameObject("Test_BeamScenarioController");

        try
        {
            BeamScenarioController controller = go.AddComponent<BeamScenarioController>();
            controller.source.nominalFluxPhPerSec = 9e11f;
            controller.source.energyKeV = 5.5f;
            controller.source.frontendShutterOpen = true;
            controller.source.stationShutterOpen = false;
            controller.source.evaluatePowerFromStationReference = true;
            controller.UseNoise = false;

            controller.RefreshModel();

            Assert.That(controller.State.effectiveBeamOn, Is.False);
            Assert.That(controller.State.sourceFlux, Is.EqualTo(0f));
            Assert.That(controller.State.sourcePowerW, Is.EqualTo(0f));
            Assert.That(controller.State.whiteBeamPowerW, Is.EqualTo(0f));
            Assert.That(controller.State.fluxSegment1, Is.EqualTo(0f));
            Assert.That(controller.State.fluxSegment2, Is.EqualTo(0f));
            Assert.That(controller.State.fluxSegment3, Is.EqualTo(0f));
        }
        finally
        {
            Object.DestroyImmediate(go);
        }
    }

    [Test]
    // Verifies the single-crystal preset populates the expected values.
    public void ApplyPresetSingleCrystal_ConfiguresExpectedBeamAndSamples()
    {
        GameObject go = new GameObject("Test_BeamScenarioController");

        try
        {
            BeamScenarioController controller = go.AddComponent<BeamScenarioController>();

            controller.ApplyPreset(BeamScenarioController.Preset.Skif17_SingleCrystal_1x1);

            Assert.That(controller.CurrentPreset, Is.EqualTo(BeamScenarioController.Preset.Skif17_SingleCrystal_1x1));
            Assert.That(controller.source.energyKeV, Is.EqualTo(12f).Within(0.0001f));
            Assert.That(controller.source.slitWidthMm, Is.EqualTo(controller.skif17.singleCrystalBeamWidthMm).Within(0.0001f));
            Assert.That(controller.source.slitHeightMm, Is.EqualTo(controller.skif17.singleCrystalBeamHeightMm).Within(0.0001f));
            Assert.That(controller.sample1.installed, Is.False);
            Assert.That(controller.sample2.installed, Is.False);
            Assert.That(controller.chamber1.biasVoltageV, Is.EqualTo(400f).Within(0.0001f));
            Assert.That(controller.chamber1.pressureBar, Is.EqualTo(0.8f).Within(0.0001f));
        }
        finally
        {
            Object.DestroyImmediate(go);
        }
    }

    [Test]
    // Verifies the no-samples scenario clears both samples cleanly.
    public void ApplyScenarioNoSamples_DisablesSamplesAndKeepsFullTransmission()
    {
        GameObject go = new GameObject("Test_BeamScenarioController");

        try
        {
            BeamScenarioController controller = go.AddComponent<BeamScenarioController>();
            controller.UseNoise = false;

            controller.ApplyScenario(BeamScenarioController.Scenario.NoSamples);

            Assert.That(controller.CurrentScenario, Is.EqualTo(BeamScenarioController.Scenario.NoSamples));
            Assert.That(controller.source.frontendShutterOpen, Is.True);
            Assert.That(controller.source.stationShutterOpen, Is.True);
            Assert.That(controller.sample1.installed, Is.False);
            Assert.That(controller.sample2.installed, Is.False);
            Assert.That(controller.State.sample1Transmission, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(controller.State.sample2Transmission, Is.EqualTo(1f).Within(0.0001f));
        }
        finally
        {
            Object.DestroyImmediate(go);
        }
    }
}
