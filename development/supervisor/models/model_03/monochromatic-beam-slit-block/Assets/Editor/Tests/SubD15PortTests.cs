using NUnit.Framework;
using UnityEngine;

namespace BeamSlitBlockMonochromaticBeam
{
    public class SubD15PortTests
    {
        private SubD15Port port;

        [SetUp]
        public void Setup()
        {
            var go = new GameObject();
            port = go.AddComponent<SubD15Port>();
        }

        [Test]
        public void SetMotorPhase_ValidPhase_UpdatesPins()
        {
            port.SetMotorPhase(0, 0);

            Assert.IsTrue(port.GetPin(1));
            Assert.IsFalse(port.GetPin(2));
            Assert.IsTrue(port.GetPin(3));
            Assert.IsFalse(port.GetPin(4));
        }

        [Test]
        public void SetMotorPhase_InvalidPhase_DoesNothing()
        {
            port.SetMotorPhase(0, 99);

            Assert.IsFalse(port.GetPin(1));
            Assert.IsFalse(port.GetPin(2));
            Assert.IsFalse(port.GetPin(3));
            Assert.IsFalse(port.GetPin(4));
        }

        [Test]
        public void SetPin_And_GetPin_Works()
        {
            port.SetPin(10, true);

            Assert.IsTrue(port.GetPin(10));

            port.SetPin(10, false);

            Assert.IsFalse(port.GetPin(10));
        }

        [Test]
        public void SetPin_InvalidIndex_Ignored()
        {
            port.SetPin(100, true);

            Assert.IsFalse(port.GetPin(1));
        }

        [Test]
        public void Motor1_And_Motor2_DoNotOverlap()
        {
            port.SetMotorPhase(0, 0);
            port.SetMotorPhase(1, 0);

            Assert.IsTrue(port.GetPin(1));
            Assert.IsTrue(port.GetPin(5));
        }
    }
}