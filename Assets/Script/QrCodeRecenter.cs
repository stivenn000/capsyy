using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using Unity.XR.CoreUtils; // Required for XROrigin
using ZXing;
using Unity.Collections;

public class QRCodeRecenter : MonoBehaviour
{
    [SerializeField] private ARSession session;
    [SerializeField] private XROrigin xrOrigin; // Replaces ARSessionOrigin
    [SerializeField] private ARCameraManager cameraManager;
    [SerializeField] private List<Target> navigationTargetObjects = new List<Target>();

    private Texture2D cameraImageTexture;
    private IBarcodeReader reader = new BarcodeReader(); // ZXing barcode reader

    public static QRCodeRecenter Instance { get; private set; }
    public bool hasScannedSuccessfully { get; private set; } = false;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject); // Prevent duplicates
        }
    }

    private void OnEnable()
    {
        if (cameraManager != null)
            cameraManager.frameReceived += OnCameraFrameReceived;
        else
            Debug.LogWarning("ARCameraManager not assigned in QRCodeRecenter.");
    }

    private void OnDisable()
    {
        if (cameraManager != null)
            cameraManager.frameReceived -= OnCameraFrameReceived;
    }

    private void Update()
    {
        // For testing: recenter to "Gate" when pressing Space
        if (Input.GetKeyDown(KeyCode.Space))
        {
            SetQrCodeRecenterTarget("Gate");
        }
    }

    private void OnCameraFrameReceived(ARCameraFrameEventArgs eventArgs)
    {
        if (cameraManager == null)
            return;

        if (!cameraManager.TryAcquireLatestCpuImage(out XRCpuImage image))
            return;

        var conversionParams = new XRCpuImage.ConversionParams
        {
            inputRect = new RectInt(0, 0, image.width, image.height),
            outputDimensions = new Vector2Int(image.width / 2, image.height / 2),
            outputFormat = TextureFormat.RGBA32,
            transformation = XRCpuImage.Transformation.MirrorY
        };

        int size = image.GetConvertedDataSize(conversionParams);
        var buffer = new NativeArray<byte>(size, Allocator.Temp);

        image.Convert(conversionParams, buffer);
        image.Dispose();

        if (cameraImageTexture == null ||
            cameraImageTexture.width != conversionParams.outputDimensions.x ||
            cameraImageTexture.height != conversionParams.outputDimensions.y)
        {
            cameraImageTexture = new Texture2D(
                conversionParams.outputDimensions.x,
                conversionParams.outputDimensions.y,
                conversionParams.outputFormat,
                false
            );
        }

        cameraImageTexture.LoadRawTextureData(buffer);
        cameraImageTexture.Apply();
        buffer.Dispose();

        var result = reader.Decode(
            cameraImageTexture.GetPixels32(),
            cameraImageTexture.width,
            cameraImageTexture.height
        );

        if (result != null)
        {
            SetQrCodeRecenterTarget(result.Text);
        }
        else
        {
            hasScannedSuccessfully = false;
        }
    }

    private void SetQrCodeRecenterTarget(string targetText)
    {
        if (session == null || xrOrigin == null)
        {
            Debug.LogWarning("ARSession or XROrigin not assigned in QRCodeRecenter.");
            hasScannedSuccessfully = false;
            return;
        }

        Target currentTarget = navigationTargetObjects.Find(
            x => x.Name.ToLower().Equals(targetText.ToLower())
        );

        if (currentTarget != null && currentTarget.PositionObject != null)
        {
            // Reset tracking
            session.Reset();

            // Move player to target position
            xrOrigin.MoveCameraToWorldLocation(currentTarget.PositionObject.transform.position);

            // --- Orientation handling ---
            Vector3 forward = (currentTarget.DesiredFacing != null)
                ? currentTarget.DesiredFacing.forward
                : currentTarget.PositionObject.transform.forward;
            forward.y = 0f; // keep upright
            if (forward.sqrMagnitude > 0.001f)
            {
                xrOrigin.transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
            }

            hasScannedSuccessfully = true;
            Debug.Log("QR code scan complete. Navigation is now enabled.");
        }
        else
        {
            hasScannedSuccessfully = false;
            Debug.LogWarning("QR code scan failed or target not found.");
        }
    }
}
