using NUnit.Framework;

public class ShutterMovementCalculatorTests
{
    [Test]
    public void ClampAxisValue_HandlesReversedLimits()
    {
        float value = ShutterMovementCalculator.ClampAxisValue(0.25f, 1f, 0f);
        Assert.AreEqual(0.25f, value, ShutterMovementCalculator.ComparisonEpsilon);
    }

    [Test]
    public void CreateSnapshot_AssignsBoundaryStates()
    {
        ShutterMovementSnapshot minSnapshot = ShutterMovementCalculator.CreateSnapshot(
            0f,
            0f,
            1f,
            EquipmentOperationalState.Ready);

        ShutterMovementSnapshot midSnapshot = ShutterMovementCalculator.CreateSnapshot(
            0.5f,
            0f,
            1f,
            EquipmentOperationalState.Ready);

        ShutterMovementSnapshot maxSnapshot = ShutterMovementCalculator.CreateSnapshot(
            1f,
            0f,
            1f,
            EquipmentOperationalState.Ready);

        Assert.AreEqual(EquipmentDiscreteState.Retracted, minSnapshot.DiscreteState);
        Assert.AreEqual(EquipmentDiscreteState.PartiallyOpen, midSnapshot.DiscreteState);
        Assert.AreEqual(EquipmentDiscreteState.Inserted, maxSnapshot.DiscreteState);
    }

    [Test]
    public void CalculateNext_ClampsMotionToConfiguredRange()
    {
        ShutterMovementSnapshot snapshot = ShutterMovementCalculator.CalculateNext(
            0.9f,
            0.3f,
            0f,
            1f,
            EquipmentOperationalState.Ready);

        Assert.AreEqual(1f, snapshot.CurrentAxisValue, ShutterMovementCalculator.ComparisonEpsilon);
        Assert.IsTrue(snapshot.IsAtLimit);
        Assert.AreEqual(EquipmentDiscreteState.Inserted, snapshot.DiscreteState);
    }
}
