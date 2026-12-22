using NUnit.Framework;
using UnityEngine;

namespace BeamSlitBlockMonochromaticBeam
{
    public class CarriageFollowerViewTests
    {
        [Test]
        public void ApplyWorldDelta_MovesTargetPosition()
        {
            // arrange
            var go = new GameObject();
            var transform = go.transform;

            var view = new CarriageFollowerView();

            Vector3 start = transform.position;
            Vector3 delta = new Vector3(1f, 2f, 3f);

            // act
            view.ApplyWorldDelta(transform, delta);

            // assert
            Assert.AreEqual(start + delta, transform.position);
        }

        [Test]
        public void ApplyWorldDelta_NullTarget_DoesNothing()
        {
            var view = new CarriageFollowerView();

            // act + assert (не должно падать)
            Assert.DoesNotThrow(() =>
            {
                view.ApplyWorldDelta(null, new Vector3(1, 1, 1));
            });
        }
    }
}