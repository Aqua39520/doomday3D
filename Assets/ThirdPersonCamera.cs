using UnityEngine;

public class ThirdPersonCamera : MonoBehaviour
{
    [Header("跟隨目標設定")]
    public Transform target;                      // 拖入場景中的角色 (N1)
    public Vector3 pivotOffset = new Vector3(0f, 1.5f, 0f); // 視角中心高度（對準胸口/肩膀）

    [Header("鏡頭距離與越肩瞄準設定")]
    public float normalDistance = 3.5f;           // 平常鏡頭距離
    public float aimDistance = 1.8f;              // 按右鍵瞄準時的拉近距離
    public float aimShoulderOffset = 0.55f;       // 瞄準時鏡頭往右偏，避免角色擋住準心
    public float zoomSpeed = 10f;                 // 鏡頭拉近拉遠的平滑速度

    [Header("滑鼠靈敏度與仰角限制")]
    public float mouseSensitivity = 3.0f;
    public float minPitch = -35f;                 // 最低俯角
    public float maxPitch = 65f;                  // 最高仰角

    private float yaw = 0f;
    private float pitch = 15f;
    private float currentDistance;
    private float currentShoulderX = 0f;

    void Start()
    {
        currentDistance = normalDistance;

        // 進入遊戲時鎖定並隱藏滑鼠游標
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    // 使用 LateUpdate 確保角色移動完成後才更新攝影機，避免畫面抖動
    void LateUpdate()
    {
        if (target == null) return;

        // 按 Esc 解除滑鼠鎖定；點擊畫面重新鎖定
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else if (Input.GetMouseButtonDown(0) && Cursor.lockState != CursorLockMode.Locked)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        // 1. 讀取滑鼠移動更新水平 (Yaw) 與垂直 (Pitch) 角度
        if (Cursor.lockState == CursorLockMode.Locked)
        {
            yaw += Input.GetAxis("Mouse X") * mouseSensitivity;
            pitch -= Input.GetAxis("Mouse Y") * mouseSensitivity;
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
        }

        // 2. 偵測是否按住右鍵瞄準，平滑調整鏡頭距離與右肩偏移
        bool isAiming = Input.GetMouseButton(1);
        float targetDistance = isAiming ? aimDistance : normalDistance;
        float targetShoulderX = isAiming ? aimShoulderOffset : 0f;

        currentDistance = Mathf.Lerp(currentDistance, targetDistance, zoomSpeed * Time.deltaTime);
        currentShoulderX = Mathf.Lerp(currentShoulderX, targetShoulderX, zoomSpeed * Time.deltaTime);

        // 3. 計算攝影機最終位置與旋轉
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 focusPoint = target.position + pivotOffset + (rotation * new Vector3(currentShoulderX, 0f, 0f));
        Vector3 desiredPosition = focusPoint - (rotation * Vector3.forward * currentDistance);

        transform.position = desiredPosition;
        transform.rotation = rotation;
    }
}