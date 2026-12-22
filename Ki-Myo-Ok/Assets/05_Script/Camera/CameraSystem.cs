using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class CameraSystem : MonoBehaviour
{
    [Header("UI References")]
    [Tooltip("카메라 모드 진입 시 표시될 전체 UI (뷰파인더 등)")]
    [SerializeField] private GameObject cameraUI;

    [Tooltip("실제 스크린샷으로 잘라낼 영역의 RectTransform")]
    [SerializeField] private RectTransform captureArea;

    [Tooltip("촬영된 이미지를 바로 확인해볼 테스트용 UI Image")]
    [SerializeField] private Image previewImage;

    [Header("Capture Settings")]
    [Tooltip("촬영 순간 UI를 숨겨 화면만 깔끔하게 캡처합니다.")]
    [SerializeField] private bool hideUIDuringCapture = true;

    private bool isCameraMode = false;
    private bool isCapturing = false;

    public event Action<Texture2D, Sprite> OnPhotoCaptured;

    // 카메라 모드 전환
    public void ToggleCameraMode()
    {
        isCameraMode = !isCameraMode;
        cameraUI.SetActive(isCameraMode);
        if (isCameraMode)
        {
            Debug.Log("카메라 모드 활성화");
        }
        else
        {
            Debug.Log("카메라 모드 비활성화");
        }
    }

    // 프리뷰 이미지 on off
    public void TogglePreviewImage()
    {
        previewImage.gameObject.SetActive(!previewImage.gameObject.activeSelf);
    }

    // UI RectTransform의 Screen 좌표를 가져오는 함수
    private Rect GetScreenRect(RectTransform targetRect)
    {
        Vector3[] corners = new Vector3[4];
        targetRect.GetWorldCorners(corners);
        // corners[0]: 좌하단, corners[2]: 우상단

        Camera uiCamera = null;
        Canvas canvas = targetRect.GetComponentInParent<Canvas>();
        if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
        {
            uiCamera = canvas.worldCamera;
        }

        Vector2 bottomLeft = RectTransformUtility.WorldToScreenPoint(uiCamera, corners[0]);
        Vector2 topRight = RectTransformUtility.WorldToScreenPoint(uiCamera, corners[2]);

        // 화면 해상도 범위를 벗어나 ReadPixels 에러가 나지 않도록 보정
        int x = Mathf.Clamp(Mathf.FloorToInt(bottomLeft.x), 0, Screen.width - 1);
        int y = Mathf.Clamp(Mathf.FloorToInt(bottomLeft.y), 0, Screen.height - 1);
        int width = Mathf.Clamp(Mathf.CeilToInt(topRight.x) - x, 1, Screen.width - x);
        int height = Mathf.Clamp(Mathf.CeilToInt(topRight.y) - y, 1, Screen.height - y);

        return new Rect(x, y, width, height);
    }

    // 촬영
    public IEnumerator CaptureAreaRoutine(System.Action<Texture2D> onComplete)
    {
        if (captureArea == null)
        {
            Debug.LogError("[InGameCameraSystem] Capture Area가 설정되지 않았습니다.");
            yield break;
        }

        isCapturing = true;

        // UI 숨기기
        if (hideUIDuringCapture && cameraUI != null)
        {
            cameraUI.SetActive(false);
        }

        yield return new WaitForEndOfFrame();

        Rect captureRect = GetScreenRect(captureArea);
        Texture2D fullScreenTex = ScreenCapture.CaptureScreenshotAsTexture();

        // CaptureArea 영역의 픽셀만 추출하여 새 텍스처 생성
        Color[] pixels = fullScreenTex.GetPixels((int)captureRect.x, (int)captureRect.y, (int)captureRect.width, (int)captureRect.height);
        Texture2D photo = new Texture2D((int)captureRect.width, (int)captureRect.height, TextureFormat.RGB24, false);
        photo.SetPixels(pixels);
        photo.Apply();

        // 임시 전체 화면 텍스처 메모리 즉시 해제
        Destroy(fullScreenTex);

        // 숨겼던 UI 복구
        if (hideUIDuringCapture && cameraUI != null && isCameraMode)
        {
            cameraUI.SetActive(true);
        }

        // Texture2D -> Sprite 변환
        Sprite capturedSprite = Sprite.Create(
            photo,
            new Rect(0, 0, photo.width, photo.height),
            new Vector2(0.5f, 0.5f)
        );

        // 이미지 미리보기
        if (previewImage != null)
        {
            previewImage.sprite = capturedSprite;
        }

        OnPhotoCaptured?.Invoke(photo, capturedSprite);

        isCapturing = false;
    }

    // Update is called once per frame
    void Update()
    {
        if (Keyboard.current.tabKey.wasPressedThisFrame)
        {
            ToggleCameraMode();
        }

        if (isCameraMode && Mouse.current.leftButton.wasPressedThisFrame)
        {
            StartCoroutine(CaptureAreaRoutine((Texture2D photo) =>
            {
                Debug.Log("사진 촬영 완료");
                // 사진을 저장하거나 처리하는 로직 추가 가능
            }));
        }

        if (isCameraMode && Keyboard.current.pKey.wasPressedThisFrame)
        {
            TogglePreviewImage();
        }
    }
}
