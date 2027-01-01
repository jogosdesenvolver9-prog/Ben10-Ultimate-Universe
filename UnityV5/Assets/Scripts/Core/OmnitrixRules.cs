using System;
using UnityEngine;

namespace OmnitrixV5.Core
{
    public enum HandGesture { Unknown, OpenPalm, Fist, Pinch }

    public static class OmnitrixRules
    {
        public static string NormalizeCode(string value)
        {
            return (value ?? string.Empty).Trim().Replace(" ", string.Empty).ToUpperInvariant();
        }

        public static HandGesture ClassifyGesture(Vector3[] landmarks)
        {
            if (landmarks == null || landmarks.Length < 21) return HandGesture.Unknown;

            Vector3 wrist = landmarks[0];
            int[][] fingers = { new[] { 8, 6 }, new[] { 12, 10 }, new[] { 16, 14 }, new[] { 20, 18 } };
            int extended = 0;

            foreach (int[] finger in fingers)
            {
                float tipDistance = Vector3.Distance(wrist, landmarks[finger[0]]);
                float pipDistance = Vector3.Distance(wrist, landmarks[finger[1]]);
                if (tipDistance > pipDistance * 1.12f) extended++;
            }

            float palmWidth = Vector3.Distance(landmarks[5], landmarks[17]);
            float pinchDistance = Vector3.Distance(landmarks[4], landmarks[8]);
            if (palmWidth > 0.0001f && pinchDistance < palmWidth * 0.28f)
                return HandGesture.Pinch;
            if (extended >= 4) return HandGesture.OpenPalm;
            if (extended <= 1) return HandGesture.Fist;
            return HandGesture.Unknown;
        }

        public static float EstimateDepth(float focalPixels, float palmWidthPixels, float knownPalmWidthMeters = 0.085f)
        {
            if (palmWidthPixels < 1f || focalPixels <= 0f) return 0.38f;
            return Mathf.Clamp(focalPixels * knownPalmWidthMeters / palmWidthPixels, 0.20f, 0.85f);
        }

        public static Vector3 SmoothPosition(Vector3 current, Vector3 target, float deltaTime, float sharpness)
        {
            float alpha = 1f - Mathf.Exp(-Mathf.Max(0f, sharpness) * Mathf.Max(0f, deltaTime));
            return Vector3.Lerp(current, target, alpha);
        }
    }
}
