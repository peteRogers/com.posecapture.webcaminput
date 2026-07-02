using UnityEngine;

namespace ReusableWebcamInput
{
    [System.Serializable]
    public struct NormalizedBox
    {
        public Rect rect;
        public float confidence;
        public string label;

        public NormalizedBox(Rect rect, float confidence = 1f, string label = "")
        {
            this.rect = rect;
            this.confidence = confidence;
            this.label = label;
        }
    }
}
