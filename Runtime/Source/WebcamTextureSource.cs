using System;
using UnityEngine;

namespace ReusableWebcamInput
{
    public class WebcamTextureSource : MonoBehaviour, IWebcamTextureSource
    {
        [Header("Device")]
        [Tooltip("Leave empty to use the first available webcam. Otherwise, use part of the device name.")]
        public string preferredDeviceNameContains = "";

        [Header("Requested Settings")]
        public int requestedWidth = 1920;
        public int requestedHeight = 1080;
        public int requestedFPS = 30;

        [Header("Startup")]
        public bool playOnStart = true;

        [Tooltip("Required on mobile/WebGL before WebCamTexture.devices returns anything. Harmless no-op on platforms that don't need it (e.g. desktop standalone).")]
        public bool requestPermissionBeforeStarting = true;

        [Header("Debug")]
        [Tooltip("Once a second, logs how many rendered Editor/game frames occurred vs how many of those frames the WebCamTexture actually delivered a new image on (didUpdateThisFrame). This measures the camera's real, effective capture rate directly from the OS/driver, independent of any downstream rendering/UI.")]
        public bool logCaptureFps = false;

        WebCamTexture webcamTexture;
        string activeDeviceName;

        float fpsWindowStartTime;
        int fpsWindowRenderedFrames;
        int fpsWindowCapturedFrames;

        public Texture SourceTexture => webcamTexture;

        public bool IsReady =>
            webcamTexture != null &&
            webcamTexture.width > 32 &&
            webcamTexture.height > 32;

        public int Width => IsReady ? webcamTexture.width : 0;
        public int Height => IsReady ? webcamTexture.height : 0;

        public bool IsMirrored =>
            webcamTexture != null &&
            webcamTexture.videoVerticallyMirrored;

        public bool DidUpdateThisFrame =>
            webcamTexture != null &&
            webcamTexture.didUpdateThisFrame;

        public int RotationAngle =>
            webcamTexture != null ? webcamTexture.videoRotationAngle : 0;

        public bool IsPlaying => webcamTexture != null && webcamTexture.isPlaying;

        public string ActiveDeviceName => activeDeviceName;

        public event Action<Texture> TextureBecameReady;
        public event Action<int, int> ResolutionChanged;
        public event Action<string> PermissionDenied;

        bool wasReady;
        int lastWidth;
        int lastHeight;
        bool startRequested;

        void Start()
        {
            if (playOnStart)
                StartCamera();
        }

        void Update()
        {
            if (logCaptureFps)
                TrackCaptureFps();

            if (!IsReady)
                return;

            if (!wasReady)
            {
                wasReady = true;
                TextureBecameReady?.Invoke(SourceTexture);
            }

            if (Width != lastWidth || Height != lastHeight)
            {
                lastWidth = Width;
                lastHeight = Height;
                ResolutionChanged?.Invoke(Width, Height);
            }
        }

        void TrackCaptureFps()
        {
            fpsWindowRenderedFrames++;

            if (webcamTexture != null && webcamTexture.didUpdateThisFrame)
                fpsWindowCapturedFrames++;

            if (Time.unscaledTime - fpsWindowStartTime < 1f)
                return;

            Debug.Log(
                $"[WebcamTextureSource] {fpsWindowCapturedFrames} captured frame(s) out of " +
                $"{fpsWindowRenderedFrames} rendered frame(s) in the last second. " +
                $"isPlaying={IsPlaying}, size={Width}x{Height}"
            );

            fpsWindowStartTime = Time.unscaledTime;
            fpsWindowRenderedFrames = 0;
            fpsWindowCapturedFrames = 0;
        }

        /// <summary>
        /// Starts the currently preferred device. Safe to call again while already playing
        /// the same device (no-op). Requests OS camera permission first on platforms that need it.
        /// </summary>
        public async void StartCamera()
        {
            if (startRequested)
                return;

            startRequested = true;

            try
            {
                if (webcamTexture != null && webcamTexture.isPlaying)
                    return;

                if (requestPermissionBeforeStarting && !await EnsurePermissionAsync())
                    return;

                PlayDevice(preferredDeviceNameContains);
            }
            finally
            {
                startRequested = false;
            }
        }

        /// <summary>
        /// Stops and disposes the current device, then starts the device matching
        /// deviceNameContains. Use this for runtime camera-picker UI.
        /// </summary>
        public async void SwitchToDevice(string deviceNameContains)
        {
            if (startRequested)
                return;

            startRequested = true;
            preferredDeviceNameContains = deviceNameContains;

            try
            {
                DisposeTexture();

                if (requestPermissionBeforeStarting && !await EnsurePermissionAsync())
                    return;

                PlayDevice(deviceNameContains);
            }
            finally
            {
                startRequested = false;
            }
        }

        public static string[] GetAvailableDeviceNames()
        {
            WebCamDevice[] devices = WebCamTexture.devices;
            string[] names = new string[devices.Length];

            for (int i = 0; i < devices.Length; i++)
                names[i] = devices[i].name;

            return names;
        }

        async Awaitable<bool> EnsurePermissionAsync()
        {
#if UNITY_ANDROID || UNITY_IOS || UNITY_WEBGL
            if (Application.HasUserAuthorization(UserAuthorization.WebCam))
                return true;

            AsyncOperation request = Application.RequestUserAuthorization(UserAuthorization.WebCam);

            while (!request.isDone)
                await Awaitable.NextFrameAsync();

            if (Application.HasUserAuthorization(UserAuthorization.WebCam))
                return true;

            Debug.LogError("[WebcamTextureSource] Camera permission was denied.");
            PermissionDenied?.Invoke("Camera permission was denied.");
            return false;
#else
            return true;
#endif
        }

        void PlayDevice(string deviceNameContains)
        {
            WebCamDevice[] devices = WebCamTexture.devices;

            if (devices.Length == 0)
            {
                Debug.LogError("[WebcamTextureSource] No webcam devices found.");
                return;
            }

            string chosenDevice = devices[0].name;
            bool specificDeviceRequested = !string.IsNullOrWhiteSpace(deviceNameContains);

            if (specificDeviceRequested)
            {
                foreach (WebCamDevice device in devices)
                {
                    if (device.name.ToLower().Contains(deviceNameContains.ToLower()))
                    {
                        chosenDevice = device.name;
                        break;
                    }
                }
            }

            DisposeTexture();

            // Passing a device name into the WebCamTexture constructor is a known trigger for a
            // long-standing Unity bug where the captured frame rate drops to 1-5fps regardless of
            // requestedFPS (reported on both Mac and Windows, multiple camera models - see
            // https://discussions.unity.com/t/webcamtexture-low-frame-rate-bug/736668). The
            // device-less overload (which just grabs the system default camera) doesn't hit this
            // path, so only pass a device name when the caller actually asked for a specific,
            // non-default camera.
            webcamTexture = specificDeviceRequested
                ? new WebCamTexture(chosenDevice, requestedWidth, requestedHeight, requestedFPS)
                : new WebCamTexture(requestedWidth, requestedHeight, requestedFPS);

            webcamTexture.Play();
            activeDeviceName = chosenDevice;

            wasReady = false;
            lastWidth = 0;
            lastHeight = 0;

            Debug.Log($"[WebcamTextureSource] Started webcam: {chosenDevice}");
        }

        public void StopCamera()
        {
            if (webcamTexture != null && webcamTexture.isPlaying)
                webcamTexture.Stop();
        }

        void DisposeTexture()
        {
            if (webcamTexture == null)
                return;

            if (webcamTexture.isPlaying)
                webcamTexture.Stop();

            Destroy(webcamTexture);
            webcamTexture = null;
            activeDeviceName = null;
        }

        void OnDestroy()
        {
            DisposeTexture();
        }
    }
}
