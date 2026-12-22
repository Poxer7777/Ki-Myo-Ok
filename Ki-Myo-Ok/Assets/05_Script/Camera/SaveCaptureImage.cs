using System;
using System.IO;
using UnityEngine;

public class SaveCaptureImage : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CameraSystem cameraSystem;

    [Tooltip("촬영 시 자동으로 파일 저장 여부")]
    [SerializeField] private bool autoSave = true;

    [Tooltip("true면 Application.persistentDataPath 하위 폴더에, false면 아래 입력한 절대 경로에 저장합니다.")]
    [SerializeField] private bool usePersistentDataPath = true;

    [Tooltip("저장할 폴더 경로 (예: Screenshots 또는 C:/MyScreenshots)")]
    [SerializeField] private string saveFolderPath = "Screenshots";

    [Tooltip("저장할 파일 이름 (.png 확장자는 생략 가능)")]
    [SerializeField] private string fileName = "Photo";

    [Tooltip("true면 파일명 뒤에 날짜/시간을 붙여 덮어쓰기를 방지합니다.")]
    [SerializeField] private bool appendTimestamp = true;

    public event Action<string> OnImageSaved;

    private void OnEnable()
    {
        if (cameraSystem != null)
            cameraSystem.OnPhotoCaptured += HandlePhotoCaptured;
    }

    private void OnDisable()
    {
        if (cameraSystem != null)
            cameraSystem.OnPhotoCaptured -= HandlePhotoCaptured;
    }

    private void HandlePhotoCaptured(Texture2D texture, Sprite sprite)
    {
        if (!autoSave) return;

        string dir = GetTargetDirectory();
        string name = GetFormattedFileName(fileName);
        string savedPath = SaveTextureToPNG(texture, dir, name);

        if (!string.IsNullOrEmpty(savedPath))
            OnImageSaved?.Invoke(savedPath);
    }

    // texture : 저장할 Texture2D
    // directoryPath : 저장할 폴더 경로 (예: Screenshots 또는 C:/MyScreenshots)
    // customFileName : 저장할 파일 이름 (확장자 제외)
    public string SaveTextureToPNG(Texture2D texture,
        string directoryPath,
        string customFileName)
    {
        if (texture == null)
        {
            Debug.LogError("[SaveCaptureImage] 저장할 Texture2D가 비어 있습니다.");
            return null;
        }

        if (string.IsNullOrWhiteSpace(directoryPath))
        {
            directoryPath = Application.persistentDataPath;
        }

        if (string.IsNullOrWhiteSpace(customFileName))
        {
            customFileName = "Capture";
        }

        // 확장자가 없으면 .png 자동 추가
        if (!customFileName.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
        {
            customFileName += ".png";
        }

        try
        {
            // 지정한 폴더가 없으면 자동 생성
            if (!Directory.Exists(directoryPath))
            {
                Directory.CreateDirectory(directoryPath);
            }

            string fullPath = Path.Combine(directoryPath, customFileName);
            byte[] pngBytes = texture.EncodeToPNG();

            File.WriteAllBytes(fullPath, pngBytes);
            Debug.Log($"[SaveCaptureImage] 스크린샷 저장 완료: {fullPath}");

            return fullPath;
        }
        catch (Exception e)
        {
            Debug.LogError($"[SaveCaptureImage] 파일 저장 실패: {e.Message}");
            return null;
        }
    }

    private string GetTargetDirectory()
    {
        if (usePersistentDataPath)
        {
            return string.IsNullOrWhiteSpace(saveFolderPath)
                ? Application.persistentDataPath
                : Path.Combine(Application.persistentDataPath, saveFolderPath);
        }
        return saveFolderPath;
    }

    // baseName : 저장할 파일 이름 (확장자 제외)
    private string GetFormattedFileName(string baseName)
    {
        string cleanName = Path.GetFileNameWithoutExtension(baseName);
        if (string.IsNullOrWhiteSpace(cleanName)) cleanName = "Photo";

        return appendTimestamp
            ? $"{cleanName}_{DateTime.Now:yyyyMMdd_HHmmss}.png"
            : $"{cleanName}.png";
    }
}
