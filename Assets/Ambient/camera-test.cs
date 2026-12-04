
using UnityEngine;
using UnityEngine.InputSystem;

public class CameraFreeMove : MonoBehaviour
{
    [Header("이동 설정")]
    public float moveSpeed = 5f;
    public float fastSpeed = 12f;

    [Header("마우스 설정")]
    public float mouseSensitivity = 0.15f;

    private float rotationX;
    private float rotationY;

    void Start()
    {
        Vector3 angles = transform.eulerAngles;

        rotationX = angles.y;
        rotationY = angles.x;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        if (Keyboard.current == null ||
            Mouse.current == null)
            return;

        // 마우스 카메라 회전
        Vector2 mouseDelta =
            Mouse.current.delta.ReadValue();

        rotationX += mouseDelta.x * mouseSensitivity;
        rotationY -= mouseDelta.y * mouseSensitivity;

        rotationY = Mathf.Clamp(rotationY, -85f, 85f);

        transform.rotation = Quaternion.Euler(
            rotationY, rotationX, 0f
        );

        // 이동 속도
        float speed =
            Keyboard.current.leftShiftKey.isPressed
            ? fastSpeed : moveSpeed;

        Vector3 move = Vector3.zero;

        // WASD 이동
        if (Keyboard.current.wKey.isPressed)
            move += transform.forward;

        if (Keyboard.current.sKey.isPressed)
            move -= transform.forward;

        if (Keyboard.current.dKey.isPressed)
            move += transform.right;

        if (Keyboard.current.aKey.isPressed)
            move -= transform.right;

        // Q / E 높이 이동
        if (Keyboard.current.eKey.isPressed)
            move += Vector3.up;

        if (Keyboard.current.qKey.isPressed)
            move -= Vector3.up;

        // 이동
        transform.position +=
            move.normalized * speed * Time.deltaTime;

        // ESC 마우스 해제
        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        // 마우스 클릭으로 다시 잠금
        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }
}
