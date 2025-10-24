using UnityEngine;
using UnityEngine.InputSystem; // 새 Input System 네임스페이스

public class ScreenshotCaptureNewInput : MonoBehaviour
{
    private string folderPath = "Screenshots";

    void Update()
    {
        // F12 키가 눌렸는지 체크
        if (Keyboard.current != null && Keyboard.current.f12Key.wasPressedThisFrame)
        {
            Capture();
        }
    }

    void Capture()
    {
        if (!System.IO.Directory.Exists(folderPath))
            System.IO.Directory.CreateDirectory(folderPath);

        string filename = $"Screenshot_{System.DateTime.Now:yyyyMMdd_HHmmss}.png";
        string path = System.IO.Path.Combine(folderPath, filename);

        // 1920x1080 강제 캡처
        ScreenCapture.CaptureScreenshot(path, 1);

        Debug.Log($"Screenshot saved: {path}");
    }
}
