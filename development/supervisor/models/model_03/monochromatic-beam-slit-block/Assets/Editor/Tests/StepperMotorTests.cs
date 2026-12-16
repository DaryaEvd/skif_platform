using NUnit.Framework;
using UnityEngine;

namespace BeamSlitBlockMonochromaticBeam
{
    public class StepperMotorTests
    {
        private GameObject motorGO;
        private StepperMotor motor;
        private SubD15Port port;

        [SetUp]
        public void Setup()
        {
            motorGO = new GameObject();

            motor = motorGO.AddComponent<StepperMotor>();
            port = motorGO.AddComponent<SubD15Port>();

            var portField = typeof(StepperMotor)
                .GetField("connectedPort", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

            portField.SetValue(motor, port);

            var indexField = typeof(StepperMotor)
                .GetField("motorIndexOnPort", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

            indexField.SetValue(motor, 0);

            motor.SendMessage("Start");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(motorGO);
        }

        [Test]
        public void PhaseChange_TriggersMovement()
        {
            port.SetMotorPhase(0, 0);

            Assert.IsTrue(motor.GetStateSnapshot().isMoving);
        }

        [Test]
        public void StopMotion_SetsRPMToZero()
        {
            port.SetMotorPhase(0, 0);

            motor.StopMotion();

            Assert.AreEqual(0f, motor.GetStateSnapshot().currentRpm);
            Assert.IsFalse(motor.GetStateSnapshot().isMoving);
        }

        [Test]
        public void WrongMotorIndex_Ignored()
        {
            port.SetMotorPhase(1, 0);

            Assert.AreEqual(0f, motor.GetStateSnapshot().currentAngleDeg);
        }
    }
}