using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Camera))]
public class MapCameraController : MonoBehaviour
{
    [Header("Pan Settings")]
    [SerializeField] private float panSpeed = 10f;
    [SerializeField] private bool enableRightDragPan = true;

    [Header("Zoom Settings")]
    [SerializeField] private float zoomSpeed = 0.02f; // Input Systemのscroll値は大きめ(例: ±120)なため調整
    [SerializeField] private float minOrthoSize = 4f;
    [SerializeField] private float maxOrthoSize = 15f;

    private Camera _cam;
    private Vector2 _lastMouseScreenPos;

    private void Awake()
    {
        _cam = GetComponent<Camera>();
    }

    private void Update()
    {
        // オーバーレイ表示中はカメラ操作もロック
        if (GameManager.Instance != null && !GameManager.Instance.IsMainUiInteractable)
            return;

        HandleKeyboardPan();
        if (enableRightDragPan) HandleMouseDragPan();
        HandleZoom();
    }

    private void HandleKeyboardPan()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        float h = 0f;
        float v = 0f;

        if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) h -= 1f;
        if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) h += 1f;
        if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) v -= 1f;
        if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) v += 1f;

        if (h != 0f || v != 0f)
        {
            Vector3 move = new Vector3(h, v, 0f).normalized * (panSpeed * Time.deltaTime);
            transform.position += move;
        }
    }

    private void HandleMouseDragPan()
    {
        var mouse = Mouse.current;
        if (mouse == null) return;

        if (mouse.rightButton.wasPressedThisFrame)
        {
            _lastMouseScreenPos = mouse.position.ReadValue();
        }
        else if (mouse.rightButton.isPressed)
        {
            Vector2 currentScreenPos = mouse.position.ReadValue();
            Vector3 delta = _cam.ScreenToWorldPoint(_lastMouseScreenPos) - _cam.ScreenToWorldPoint(currentScreenPos);
            delta.z = 0f;
            transform.position += delta;
            _lastMouseScreenPos = currentScreenPos;
        }
    }

    private void HandleZoom()
    {
        var mouse = Mouse.current;
        if (mouse == null || !_cam.orthographic) return;

        float scrollY = mouse.scroll.ReadValue().y;
        if (Mathf.Abs(scrollY) > 0.01f)
        {
            _cam.orthographicSize = Mathf.Clamp(_cam.orthographicSize - scrollY * zoomSpeed, minOrthoSize, maxOrthoSize);
        }
    }
}