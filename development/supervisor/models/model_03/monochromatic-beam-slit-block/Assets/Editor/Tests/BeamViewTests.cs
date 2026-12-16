using NUnit.Framework;
using UnityEngine;

namespace BeamSlitBlockMonochromaticBeam
{
    public class BeamViewTests
    {
        [Test]
        public void Apply_SetsScalePositionAndActive()
        {
            // arrange
            var go = new GameObject();
            var view = go.AddComponent<BeamView>();

            view.InitializeBasePosition();

            BeamStateDto state = new BeamStateDto
            {
                width = 2f,
                length = 3f,
                height = 4f,
                centerOffsetX = 1f,
                centerOffsetZ = -2f,
                hasBeam = true,
                intensity = 1f
            };

            Vector3 basePos = go.transform.localPosition;

            // act
            view.Apply(state);

            // assert scale
            Assert.AreEqual(new Vector3(2f, 3f, 4f), go.transform.localScale);

            // assert position
            Assert.AreEqual(basePos + new Vector3(1f, 0f, -2f), go.transform.localPosition);

            // assert active
            Assert.IsTrue(go.activeSelf);
        }

        [Test]
        public void Apply_DisablesObject_WhenNoBeam()
        {
            var go = new GameObject();
            var view = go.AddComponent<BeamView>();

            view.InitializeBasePosition();

            BeamStateDto state = new BeamStateDto
            {
                width = 1f,
                length = 1f,
                height = 1f,
                centerOffsetX = 0f,
                centerOffsetZ = 0f,
                hasBeam = false,
                intensity = 0f
            };

            view.Apply(state);

            Assert.IsFalse(go.activeSelf);
        }
    }
}