using NUnit.Framework;
using UnityEngine;

namespace BeamSlitBlockMonochromaticBeam
{
    public class ExpandAndReturnTests
    {
        [Test]
        public void Expand_SetsIsExpandedTrue()
        {
            GameObject go = new GameObject();
            var script = go.AddComponent<ExpandAndReturn>();

            script.Expand();

            Assert.IsTrue(script.IsExpanded);
        }

        [Test]
        public void Return_SetsIsExpandedFalse()
        {
            GameObject go = new GameObject();
            var script = go.AddComponent<ExpandAndReturn>();

            script.Expand();
            script.ReturnToOriginal();

            Assert.IsFalse(script.IsExpanded);
        }
    }
}