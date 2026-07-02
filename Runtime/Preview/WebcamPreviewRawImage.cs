using UnityEngine;
using UnityEngine.UI;

namespace ReusableWebcamInput
{
    public class WebcamPreviewRawImage : MonoBehaviour, IWebcamPreviewMapper
    {
        [Header("Source")]
        [Tooltip("Assign a MonoBehaviour that implements IWebcamTextureSource, usually WebcamTextureSource.")]
        public MonoBehaviour textureSourceBehaviour;

        [Header("UI")]
        public RawImage rawImage;

        [Header("Fit")]
        public PreviewFitMode fitMode = PreviewFitMode.FitInside;

        [Tooltip("When true, this script resizes the RawImage RectTransform to preserve aspect ratio for FitInside/CropFill.")]
        public bool resizeRawImageToFit = true;

        [Header("Orientation")]
        public bool applyRotation = true;
        public bool applyVerticalMirroring = true;

        [Tooltip("Useful for selfie-style preview. If enabled, overlay mapping is also flipped horizontally.")]
        public bool mirrorHorizontallyForSelfieView = false;

        IWebcamTextureSource textureSource;

        float lastContainerWidth = -1f;
        float lastContainerHeight = -1f;
        int lastImageWidth = -1;
        int lastImageHeight = -1;
        PreviewFitMode lastFitMode;

        int lastRotationAngle = int.MinValue;
        bool lastIsMirrored;
        bool lastMirrorHorizontally;
        bool orientationInitialized;

        public RectTransform PreviewRect => rawImage != null ? rawImage.rectTransform : null;

        void Awake()
        {
            textureSource = textureSourceBehaviour as IWebcamTextureSource;

            if (textureSource == null)
                Debug.LogError("[WebcamPreviewRawImage] textureSourceBehaviour does not implement IWebcamTextureSource.");
        }

        void Update()
        {
            if (textureSource == null || rawImage == null || !textureSource.IsReady)
                return;

            if (rawImage.texture != textureSource.SourceTexture)
                rawImage.texture = textureSource.SourceTexture;

            UpdateRawImageSize();
            UpdateOrientation();
        }

        void UpdateRawImageSize()
        {
            if (!resizeRawImageToFit || rawImage == null || textureSource == null || !textureSource.IsReady)
                return;

            RectTransform rectTransform = rawImage.rectTransform;
            RectTransform parentRectTransform = rectTransform.parent as RectTransform;

            if (parentRectTransform == null)
                return;

            Rect parentRect = parentRectTransform.rect;

            float containerWidth = parentRect.width;
            float containerHeight = parentRect.height;

            if (containerWidth <= 0f || containerHeight <= 0f)
                return;

            int imageWidth = textureSource.Width;
            int imageHeight = textureSource.Height;

            // Skip recompute when nothing actually changed: this runs every frame in Update(),
            // and SetSizeWithCurrentAnchors dirties the layout/canvas even when given the same value.
            if (Mathf.Approximately(containerWidth, lastContainerWidth) &&
                Mathf.Approximately(containerHeight, lastContainerHeight) &&
                imageWidth == lastImageWidth &&
                imageHeight == lastImageHeight &&
                fitMode == lastFitMode)
                return;

            lastContainerWidth = containerWidth;
            lastContainerHeight = containerHeight;
            lastImageWidth = imageWidth;
            lastImageHeight = imageHeight;
            lastFitMode = fitMode;

            float imageAspect = imageWidth / (float)imageHeight;
            float containerAspect = containerWidth / containerHeight;

            float targetWidth = containerWidth;
            float targetHeight = containerHeight;

            switch (fitMode)
            {
                case PreviewFitMode.Stretch:
                    targetWidth = containerWidth;
                    targetHeight = containerHeight;
                    break;

                case PreviewFitMode.FitInside:
                    if (imageAspect > containerAspect)
                    {
                        targetWidth = containerWidth;
                        targetHeight = containerWidth / imageAspect;
                    }
                    else
                    {
                        targetHeight = containerHeight;
                        targetWidth = containerHeight * imageAspect;
                    }
                    break;

                case PreviewFitMode.CropFill:
                    if (imageAspect > containerAspect)
                    {
                        targetHeight = containerHeight;
                        targetWidth = containerHeight * imageAspect;
                    }
                    else
                    {
                        targetWidth = containerWidth;
                        targetHeight = containerWidth / imageAspect;
                    }
                    break;
            }

            rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, targetWidth);
            rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, targetHeight);
        }

        void UpdateOrientation()
        {
            if (rawImage == null || textureSource == null)
                return;

            int rotationAngle = textureSource.RotationAngle;
            bool isMirrored = textureSource.IsMirrored;

            // Skip redundant writes: assigning uvRect/localEulerAngles every frame dirties the
            // canvas/mesh even when the value is identical, and orientation rarely changes after startup.
            if (orientationInitialized &&
                rotationAngle == lastRotationAngle &&
                isMirrored == lastIsMirrored &&
                mirrorHorizontallyForSelfieView == lastMirrorHorizontally)
                return;

            orientationInitialized = true;
            lastRotationAngle = rotationAngle;
            lastIsMirrored = isMirrored;
            lastMirrorHorizontally = mirrorHorizontallyForSelfieView;

            if (applyRotation)
            {
                rawImage.rectTransform.localEulerAngles =
                    new Vector3(0f, 0f, -rotationAngle);
            }

            Rect uv = new Rect(0f, 0f, 1f, 1f);

            if (applyVerticalMirroring && isMirrored)
                uv = new Rect(0f, 1f, 1f, -1f);

            if (mirrorHorizontallyForSelfieView)
                uv = new Rect(1f, uv.y, -1f, uv.height);

            rawImage.uvRect = uv;
        }

        public Vector2 NormalizedToLocalPoint(Vector2 normalizedPoint)
        {
            if (rawImage == null)
                return Vector2.zero;

            if (mirrorHorizontallyForSelfieView)
                normalizedPoint.x = 1f - normalizedPoint.x;

            Rect rect = rawImage.rectTransform.rect;

            float x = Mathf.Lerp(rect.xMin, rect.xMax, normalizedPoint.x);
            float y = Mathf.Lerp(rect.yMin, rect.yMax, normalizedPoint.y);

            return new Vector2(x, y);
        }

        public Vector2 PixelToLocalPoint(Vector2 pixelPoint, int imageWidth, int imageHeight)
        {
            if (imageWidth <= 0 || imageHeight <= 0)
                return Vector2.zero;

            Vector2 normalized = new Vector2(
                pixelPoint.x / imageWidth,
                pixelPoint.y / imageHeight
            );

            return NormalizedToLocalPoint(normalized);
        }

        public Rect NormalizedBoxToLocalRect(Rect normalizedBox)
        {
            Vector2 min = NormalizedToLocalPoint(normalizedBox.min);
            Vector2 max = NormalizedToLocalPoint(normalizedBox.max);

            return Rect.MinMaxRect(
                Mathf.Min(min.x, max.x),
                Mathf.Min(min.y, max.y),
                Mathf.Max(min.x, max.x),
                Mathf.Max(min.y, max.y)
            );
        }

        public Rect PixelBoxToLocalRect(Rect pixelBox, int imageWidth, int imageHeight)
        {
            if (imageWidth <= 0 || imageHeight <= 0)
                return new Rect();

            Rect normalized = new Rect(
                pixelBox.x / imageWidth,
                pixelBox.y / imageHeight,
                pixelBox.width / imageWidth,
                pixelBox.height / imageHeight
            );

            return NormalizedBoxToLocalRect(normalized);
        }
    }
}
