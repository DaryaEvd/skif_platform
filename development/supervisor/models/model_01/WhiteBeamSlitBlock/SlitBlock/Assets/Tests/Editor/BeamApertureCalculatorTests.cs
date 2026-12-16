using NUnit.Framework;
using UnityEngine;

public class BeamApertureCalculatorTests
{
    [Test]
    public void Calculate_ReturnsClosedState_WhenBeamIsFullyBlocked()
    {
        BeamApertureSnapshot snapshot = BeamApertureCalculator.Calculate(
            0.01f,
            0.01f,
            1f,
            Vector3.zero,
            0.0001f,
            1f,
            0f,
            0f,
            0f);

        Assert.IsFalse(snapshot.IsVisible);
        Assert.AreEqual(EquipmentDiscreteState.Closed, snapshot.DiscreteState);
        Assert.AreEqual(0f, snapshot.Width, 0.000001f);
    }

    [Test]
    public void Calculate_ShiftsCenter_WhenBlockingIsAsymmetric()
    {
        BeamApertureSnapshot snapshot = BeamApertureCalculator.Calculate(
            1f,
            1f,
            2f,
            new Vector3(1f, 2f, 3f),
            0.0001f,
            0.25f,
            0f,
            0f,
            0.5f);

        Assert.IsTrue(snapshot.IsVisible);
        Assert.AreEqual(0.75f, snapshot.Width, 0.000001f);
        Assert.AreEqual(0.5f, snapshot.Height, 0.000001f);
        Assert.AreEqual(new Vector3(1.125f, 2.25f, 3f), snapshot.LocalPosition);
    }

    [Test]
    public void NormalizeBlock_RespectsNegativeClosingDirection()
    {
        float block = BeamApertureCalculator.NormalizeBlock(
            -0.03f,
            BeamController.CloseDirection.TowardNeg,
            0.01f,
            0.05f);

        Assert.AreEqual(0.5f, block, 0.000001f);
    }
}
