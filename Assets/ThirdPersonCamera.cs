
using UnityEngine;

public class ThirdPersonCamera : MonoBehaviour
{
    [Header("跟隨目標設定")]
    public Transform target;
    public Vector3 pivotOffset = new Vector3(0f, 1.5f, 0f);

    [Header("鏡頭距離與越肩瞄準設定")]
    public float normalDistance = 3.5f;
    public float aimDistance = 1.8f;
    public float aimShoulderOffset = 0.55f;
    public float zoomSpeed = 10f;

    [Header("滑鼠靈敏度與仰角限制")]
    public float mouseSensitivity = 3.0f;
    public float minPitch = -35f;
    public float maxPitch = 65f;

    // 新增：攝影機碰撞設定
    [Header("攝影機防穿牆設定")]
    public LayerMask collisionLayers;
    public float collisionRadius = 0.3f;
    public float collisionBuffer = 0.1f;
    public float recoverySpeed = 8f;

    private float yaw = 0f;
    private float pitch = 15f;
    private float currentDistance;
    private float currentShoulderX = 0f;

    private float collisionDistance = -1f;

    void Start()
    {
        currentDistance = normalDistance;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void LateUpdate()
    {
        if (target == null) return;

        // 滑鼠鎖定與解除
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else if (Input.GetMouseButtonDown(0) &&
                 Cursor.lockState != CursorLockMode.Locked)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        // 1. 滑鼠控制鏡頭旋轉
        if (Cursor.lockState == CursorLockMode.Locked)
        {
            yaw += Input.GetAxis("Mouse X") * mouseSensitivity;
            pitch -= Input.GetAxis("Mouse Y") * mouseSensitivity;
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
        }

        // 2. 瞄準與鏡頭縮放
        bool isAiming = Input.GetMouseButton(1);

        float targetDistance = isAiming
            ? aimDistance : normalDistance;

        float targetShoulderX = isAiming
            ? aimShoulderOffset : 0f;

        currentDistance = Mathf.Lerp(
            currentDistance,
            targetDistance,
            zoomSpeed * Time.deltaTime
        );

        currentShoulderX = Mathf.Lerp(
            currentShoulderX,
            targetShoulderX,
            zoomSpeed * Time.deltaTime
        );

        // 3. 計算原本的攝影機位置
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);

        Vector3 pivotPoint = target.position + pivotOffset;

        Vector3 focusPoint = pivotPoint +
            rotation * new Vector3(currentShoulderX, 0f, 0f);

        Vector3 desiredPosition = focusPoint -
            rotation * Vector3.forward * currentDistance;

        // 4. 新增：攝影機防穿牆偵測
        Vector3 cameraDirection = desiredPosition - pivotPoint;
        float desiredDistance = cameraDirection.magnitude;

        cameraDirection.Normalize();

        float safeDistance = desiredDistance;

        if (Physics.SphereCast(
            pivotPoint,
            collisionRadius,
            cameraDirection,
            out RaycastHit hit,
            desiredDistance,
            collisionLayers,
            QueryTriggerInteraction.Ignore))
        {
            safeDistance = Mathf.Max(
                0f,
                hit.distance - collisionBuffer
            );
        }

        // 遇到障礙物立即拉近
        if (collisionDistance < 0f ||
            safeDistance < collisionDistance)
        {
            collisionDistance = safeDistance;
        }
        else
        {
            // 離開障礙物後平滑恢復
            collisionDistance = Mathf.Lerp(
                collisionDistance,
                safeDistance,
                recoverySpeed * Time.deltaTime
            );
        }

        // 5. 更新攝影機最終位置
        transform.position = pivotPoint +
            cameraDirection * collisionDistance;

        transform.rotation = rotation;
    }
}
