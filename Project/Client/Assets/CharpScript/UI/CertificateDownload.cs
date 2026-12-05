using System;
using System.Collections;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.UI;

public class CertificateDownload : MonoBehaviour
{
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] private static extern void DownloadPng(string base64, string fileName);
#endif

    [SerializeField] private RectTransform _target;
    [SerializeField] private Button _button;
    [SerializeField, Min(1)] private int _superSize = 2;

    private void Awake() => _button.onClick.AddListener(StartCapture);

    private void StartCapture() => StartCoroutine(Capture());

    private IEnumerator Capture()
    {
        yield return new WaitForEndOfFrame();

        var corners = new Vector3[4];
        _target.GetWorldCorners(corners);
        int x = Mathf.RoundToInt(corners[0].x) * _superSize;
        int y = Mathf.RoundToInt(corners[0].y) * _superSize;
        int width = Mathf.RoundToInt(corners[2].x - corners[0].x) * _superSize;
        int height = Mathf.RoundToInt(corners[2].y - corners[0].y) * _superSize;

        var screen = ScreenCapture.CaptureScreenshotAsTexture(_superSize);
        var shot = new Texture2D(width, height, TextureFormat.RGB24, false);
        shot.ReadPixels(new Rect(x, y, width, height), 0, 0);
        shot.Apply();
        byte[] png = shot.EncodeToPNG();

        Destroy(screen);
        Destroy(shot);

#if UNITY_WEBGL && !UNITY_EDITOR
        DownloadPng(Convert.ToBase64String(png), "雄狮哥操场扔车奖状.png");
#else
        string path = System.IO.Path.Combine(Application.persistentDataPath, "award.png");
        System.IO.File.WriteAllBytes(path, png);
        Debug.Log("奖状已保存到 " + path, this);
#endif
    }
}
