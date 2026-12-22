using NUnit.Framework;
using UnityEngine;

namespace BeamSlitBlockMonochromaticBeam
{
    public class CarriageViewTests
    {
        [Test]
        public void ApplyLocalPosition_SetsPosition()
        {
            // arrange
            var go = new GameObject();
            var view = go.AddComponent<CarriageView>();

            var target = new GameObject().transform;

            Vector3 pos = new Vector3(1f, 2f, 3f);

            // act
            view.ApplyLocalPosition(target, pos);

            // assert
            Assert.AreEqual(pos, target.localPosition);
        }

        [Test]
        public void ApplyLocalPosition_NullTarget_DoesNothing()
        {
            var go = new GameObject();
            var view = go.AddComponent<CarriageView>();

            Assert.DoesNotThrow(() =>
            {
                view.ApplyLocalPosition(null, new Vector3(1, 1, 1));
            });
        }
    }
}