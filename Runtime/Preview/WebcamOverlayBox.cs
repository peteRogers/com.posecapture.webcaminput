using UnityEngine;

namespace ReusableWebcamInput
{
    public class WebcamOverlayBox : MonoBehaviour
    {
        public RectTransform boxRect;
        public MonoBehaviour previewMapperBehaviour;

        IWebcamPreviewMapper mapper;

        void Awake()
        {
            mapper = previewMapperBehaviour as IWebcamPreviewMapper;

            if (mapper == null)
                Debug.LogError("[WebcamOverlayBox] previewMapperBehaviour does not implement IWebcamPreviewMapper.");
        }

        public void SetNormalizedBox(Rect normalizedBox, bool visible = true)
        {
            if (boxRect == null || mapper == null)
                return;

            boxRect.gameObject.SetActive(visible);

            if (!visible)
                return;

            ApplyLocalRect(mapper.NormalizedBoxToLocalRect(normalizedBox));
        }

        public void SetPixelBox(Rect pixelBox, int imageWidth, int imageHeight, bool visible = true)
        {
            if (boxRect == null || mapper == null)
                return;

            boxRect.gameObject.SetActive(visible);

            if (!visible)
                return;

            ApplyLocalRect(mapper.PixelBoxToLocalRect(pixelBox, imageWidth, imageHeight));
        }

        public void Hide()
        {
            if (boxRect != null)
                boxRect.gameObject.SetActive(false);
        }

        void ApplyLocalRect(Rect localRect)
        {
            boxRect.anchoredPosition = localRect.center;

            boxRect.SetSizeWithCurrentAnchors(
                RectTransform.Axis.Horizontal,
                Mathf.Abs(localRect.width)
            );

            boxRect.SetSizeWithCurrentAnchors(
                RectTransform.Axis.Vertical,
                Mathf.Abs(localRect.height)
            );
        }
    }
}
