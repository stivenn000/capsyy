using UnityEngine;

public class QRScanManager : MonoBehaviour
{
    public GameObject warningPanel;

    void Update()
    {
        // Wait for QRCodeRecenter to exist
        if (QRCodeRecenter.Instance == null) return;

        // Show warning if not scanned yet
        bool scanned = QRCodeRecenter.Instance.hasScannedSuccessfully;
        warningPanel.SetActive(!scanned);
    }
}
