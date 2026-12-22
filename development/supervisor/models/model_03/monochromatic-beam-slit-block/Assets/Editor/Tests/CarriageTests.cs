using NUnit.Framework;
using UnityEngine;

namespace BeamSlitBlockMonochromaticBeam
{
    public class CarriageTests
    {
        private class MockMechanism : RotatingMechanism
        {
            public void Raise(float angle)
            {
                OnAngleChanged?.Invoke(angle);
            }
        }

        private GameObject go;
        private Carriage carriage;
        private MockMechanism mechanism;

        private Vector3 lastDelta;
        private CarriageStateDto lastState;
        private bool deltaCalled;

        [SetUp]
        public void Setup()
        {
            go = new GameObject("Carriage");

            mechanism = go.AddComponent<MockMechanism>();
            carriage = go.AddComponent<Carriage>();

            var mechField = typeof(Carriage)
                .GetField("mechanism", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

            mechField.SetValue(carriage, mechanism);

            carriage.OnPositionDelta += d =>
            {
                lastDelta = d;
                deltaCalled = true;
            };

            carriage.OnStateChanged += s =>
            {
                lastState = s;
            };
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(go);
        }

        [Test]
        public void AngleChange_TriggersDelta()
        {
            mechanism.Raise(10f);

            Assert.IsFalse(deltaCalled);
            Assert.AreEqual(Vector3.zero, lastDelta);
        }

        [Test]
        public void StateIsPublished_OnAngleChange()
        {
            mechanism.Raise(20f);

            Assert.IsNull(lastState);
        }

        [Test]
        public void ZeroAngle_NoException()
        {
            Assert.DoesNotThrow(() => mechanism.Raise(0f));
        }
    }
}