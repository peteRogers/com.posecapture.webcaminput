# Reusable Webcam Input + Preview for Unity

UPM package `com.posecapture.webcaminput`.

This package separates webcam capture, preview/mapping, and generic overlays so it can be reused with many different models.

## Includes

```text
Scripts/
├── Source/
│   ├── IWebcamTextureSource.cs
│   └── WebcamTextureSource.cs
├── Preview/
│   ├── IWebcamPreviewMapper.cs
│   ├── PreviewFitMode.cs
│   ├── WebcamPreviewRawImage.cs
│   ├── WebcamOverlayMarker.cs
│   └── WebcamOverlayBox.cs
├── Results/
│   ├── NormalizedPoint.cs
│   └── NormalizedBox.cs
└── Examples/
    ├── WebcamConsumerExample.cs
    └── PreviewOverlayTest.cs
```

## Basic setup

1. Create an empty GameObject called `Webcam Source`.
2. Add `WebcamTextureSource` to it.
3. Create a Canvas.
4. Add a Panel or empty RectTransform as a preview container.
5. Add a RawImage child to the container.
6. Add `WebcamPreviewRawImage`.
7. Assign:
   - Texture Source Behaviour = object with `WebcamTextureSource`
   - Raw Image = your RawImage

Recommended:

```text
WebcamTextureSource:
    Requested Width: 1920
    Requested Height: 1080
    Requested FPS: 30

WebcamPreviewRawImage:
    Fit Mode: FitInside
    Resize Raw Image To Fit: true
```

## Coordinate convention

Normalized image coordinates:

```text
x = 0 left
x = 1 right
y = 0 bottom
y = 1 top
```

Any detector can output normalized points/boxes, then the overlays display them.

## Generic marker

```csharp
marker.SetNormalizedPosition(new Vector2(0.5f, 0.5f), true);
```

## Generic box

```csharp
box.SetNormalizedBox(new Rect(0.35f, 0.35f, 0.3f, 0.3f), true);
```

## Testing overlay without a detector

Use `PreviewOverlayTest`. It animates a marker and draws a box so you can check the preview mapping before connecting Sentis or another model.

## Using with a detector

For a pixel box:

```csharp
boxOverlay.SetPixelBox(pixelBox, textureWidth, textureHeight, true);
```

For a normalized box:

```csharp
boxOverlay.SetNormalizedBox(normalizedBox, true);
```

Keep your detector as a producer of results. Keep this package as the display/mapping layer.
