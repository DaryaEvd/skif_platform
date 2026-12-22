using NUnit.Framework;
using UnityEngine;

namespace BeamSlitBlockMonochromaticBeam
{
    public class RotatingMechanismViewTests
    {
        [Test]
        public void Apply_DoesNotThrow_AndChangesTransform()
        {
            // arrange
            var go = new GameObject();
            go.AddComponent<MeshRenderer>(); // чтобы Bounds не были пустыми

            var view = go.AddComponent<RotatingMechanismView>();

            Transform t = go.transform;

            Vector3 startPos = t.position;
            Quaternion startRot = t.rotation;

            // act
            view.Apply(t, Vector3.up, 45f);

            // assert (главное — что изменилось)
            Assert.AreNotEqual(startRot, t.rotation);
        }

        [Test]
        public void Apply_NullTarget_DoesNotThrow()
        {
            var go = new GameObject();
            var view = go.AddComponent<RotatingMechanismView>();

            Assert.DoesNotThrow(() =>
            {
                view.Apply(null, Vector3.up, 30f);
            });
        }
    }
}