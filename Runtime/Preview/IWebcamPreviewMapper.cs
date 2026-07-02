using UnityEngine;

namespace ReusableWebcamInput
{
    public interface IWebcamPreviewMapper
    {
        RectTransform PreviewRect { get; }

        Vector2 NormalizedToLocalPoint(Vector2 normalizedPoint);
        Vector2 PixelToLocalPoint(Vector2 pixelPoint, int imageWidth, int imageHeight);

        Rect NormalizedBoxToLocalRect(Rect normalizedBox);
        Rect PixelBoxToLocalRect(Rect pixelBox, int imageWidth, int imageHeight);
    }
}
