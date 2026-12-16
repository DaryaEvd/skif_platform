using NUnit.Framework;
using UnityEngine;

namespace BeamSlitBlockMonochromaticBeam
{
    public class BeamScriptTests
    {
        private GameObject go;
        private BeamScript beam;

        private BeamComponentStateDto lastState;
        private bool stateCalled;

        [SetUp]
        public void Setup()
        {
            go = new GameObject("Beam");
            beam = go.AddComponent<BeamScript>();

            beam.OnStateChanged += s =>
            {
                lastState = s;
                stateCalled = true;
            };
        }
        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(go);
        }

        [Test]
        public void Awake_InitializesState()
        {
            Assert.IsTrue(stateCalled);
            Assert.AreEqual("Beam", lastState.componentId);
        }

        [Test]
        public void SetFromMotorStates_UpdatesBeam()
        {
            beam.SetFromMotorStatesMm(1f, 2f, 3f, 4f);

            Assert.IsTrue(stateCalled);
            Assert.GreaterOrEqual(lastState.width, 0f);
        }

        [Test]
        public void ApplyFollowerDelta_DoesNotThrow()
        {
            Assert.DoesNotThrow(() =>
            {
                beam.ApplyFollowerDelta(BeamApertureSide.Left, new Vector3(1f, 0f, 0f));
            });
        }

        [Test]
        public void Snapshot_ReturnsValidData()
        {
            BeamStateDto state = beam.GetStateSnapshot();

            Assert.IsNotNull(state);
        }
    }
    }