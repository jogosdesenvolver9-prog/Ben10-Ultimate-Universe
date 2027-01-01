using NUnit.Framework;
using UnityEngine;
using OmnitrixV5.Core;

namespace OmnitrixV5.Tests
{
    public sealed class OmnitrixRulesTests
    {
        [Test]
        public void NormalizeCode_RemovesWhitespaceAndUppercases()
        {
            Assert.AreEqual("MASTER-10", OmnitrixRules.NormalizeCode(" master - 10 "));
        }

        [Test]
        public void ClassifyGesture_ReturnsUnknownForInvalidLandmarks()
        {
            Assert.AreEqual(HandGesture.Unknown, OmnitrixRules.ClassifyGesture(null));
            Assert.AreEqual(HandGesture.Unknown, OmnitrixRules.ClassifyGesture(new Vector3[5]));
        }

        [Test]
        public void ClassifyGesture_DetectsFistOpenPalmAndPinch()
        {
            Vector3[] fist = new Vector3[21];
            fist[0] = Vector3.zero;
            fist[5] = new Vector3(0.3f, 0.3f, 0f);
            fist[17] = new Vector3(-0.3f, 0.3f, 0f);
            foreach (int[] finger in new[] { new[] { 8, 6 }, new[] { 12, 10 }, new[] { 16, 14 }, new[] { 20, 18 } })
            {
                fist[finger[1]] = new Vector3(0.2f, 0.2f, 0f);
                fist[finger[0]] = new Vector3(0.1f, 0.1f, 0f);
            }
            fist[4] = new Vector3(-0.8f, 0.8f, 0f);
            Assert.AreEqual(HandGesture.Fist, OmnitrixRules.ClassifyGesture(fist));

            Vector3[] open = new Vector3[21];
            open[0] = Vector3.zero;
            open[5] = new Vector3(0.3f, 0.3f, 0f);
            open[17] = new Vector3(-0.3f, 0.3f, 0f);
            foreach (int[] finger in new[] { new[] { 8, 6 }, new[] { 12, 10 }, new[] { 16, 14 }, new[] { 20, 18 } })
            {
                open[finger[1]] = new Vector3(0.2f, 0.25f, 0f);
                open[finger[0]] = new Vector3(0.1f, 0.8f, 0f);
            }
            open[4] = new Vector3(-0.7f, 0.8f, 0f);
            Assert.AreEqual(HandGesture.OpenPalm, OmnitrixRules.ClassifyGesture(open));

            Vector3[] pinch = (Vector3[])open.Clone();
            pinch[4] = new Vector3(0.11f, 0.81f, 0f);
            Assert.AreEqual(HandGesture.Pinch, OmnitrixRules.ClassifyGesture(pinch));
        }

        [Test]
        public void EstimateDepth_ClampsAndHandlesInvalidPalmWidth()
        {
            Assert.AreEqual(0.38f, OmnitrixRules.EstimateDepth(0f, 0f), 0.0001f);
            Assert.That(OmnitrixRules.EstimateDepth(500f, 80f), Is.InRange(0.20f, 0.85f));
        }

        [Test]
        public void SmoothPosition_UsesExponentialInterpolation()
        {
            Vector3 result = OmnitrixRules.SmoothPosition(Vector3.zero, Vector3.one, 1f, 10f);
            Assert.That(result.x, Is.GreaterThan(0.99f));
            Assert.That(result.y, Is.GreaterThan(0.99f));
            Assert.That(result.z, Is.GreaterThan(0.99f));
        }
    }
}
