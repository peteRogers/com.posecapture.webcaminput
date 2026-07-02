using UnityEngine;

namespace ReusableWebcamInput
{
    public class WebcamOverlayMarker : MonoBehaviour
    {
        public RectTransform marker;
        public MonoBehaviour previewMapperBehaviour;

        IWebcamPreviewMapper mapper;

        void Awake()
        {
            mapper = previewMapperBehaviour as IWebcamPreviewMapper;

            if (mapper == null)
                Debug.LogError("[WebcamOverlayMarker] previewMapperBehaviour does not implement IWebcamPreviewMapper.");
        }

        public void SetNormalizedPosition(Vector2 normalizedPoint, bool visible = true)
        {
            if (marker == null || mapper == null)
                return;

            marker.gameObject.SetActive(visible);

            if (!visible)
                return;

            marker.anchoredPosition = mapper.NormalizedToLocalPoint(normalizedPoint);
        }

        public void SetPixelPosition(Vector2 pixelPoint, int imageWidth, int imageHeight, bool visible = true)
        {
            if (marker == null || mapper == null)
                return;

            marker.gameObject.SetActive(visible);

            if (!visible)
                return;

            marker.anchoredPosition = mapper.PixelToLocalPoint(pixelPoint, imageWidth, imageHeight);
        }

        public void Hide()
        {
            if (marker != null)
                marker.gameObject.SetActive(false);
        }
    }
}
