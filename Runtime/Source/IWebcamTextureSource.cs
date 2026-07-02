using UnityEngine;

namespace ReusableWebcamInput
{
    public interface IWebcamTextureSource
    {
        Texture SourceTexture { get; }
        bool IsReady { get; }
        int Width { get; }
        int Height { get; }
        bool IsMirrored { get; }
        int RotationAngle { get; }

        /// <summary>
        /// True only during the frame in which the webcam delivered a new pixel buffer.
        /// Use this to skip inference when the source image hasn't changed since last frame.
        /// </summary>
        bool DidUpdateThisFrame { get; }
    }
}
