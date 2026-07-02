using UnityEngine;

namespace ReusableWebcamInput
{
    [System.Serializable]
    public struct NormalizedPoint
    {
        public Vector2 position;
        public float confidence;
        public string label;

        public NormalizedPoint(Vector2 position, float confidence = 1f, string label = "")
        {
            this.position = position;
            this.confidence = confidence;
            this.label = label;
        }
    }
}
