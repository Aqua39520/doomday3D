using UnityEngine;

public class ShooterController : MonoBehaviour
{
    [Header("移動速度設定")]
    public float walkSpeed = 2.5f;
    public float runSpeed = 6.0f;
    public float rotateSpeed = 12f;

    private Animator animator;
    private Transform camTransform;

    void Start()
    {
        animator = GetComponent<Animator>();

        // 自動抓取主攝影機
        if (Camera.main != null)
        {
            camTransform = Camera.main.transform;
        }
    }

    void Update()
    {
        float h = Input.GetAxis("Horizontal");
        float v = Input.GetAxis("Vertical");

        // 1. 取得攝影機水平方向的「前方」與「右方」
        Vector3 camForward = camTransform != null ? camTransform.forward : Vector3.forward;
        Vector3 camRight = camTransform != null ? camTransform.right : Vector3.right;
        camForward.y = 0f;
        camRight.y = 0f;
        camForward.Normalize();
        camRight.Normalize();

        // 組合相對於鏡頭的移動方向
        Vector3 moveDir = (camForward * v + camRight * h).normalized;

        // 2. 判斷瞄準與移動狀態
        bool isAiming = Input.GetMouseButton(1);
        bool isMoving = moveDir.magnitude >= 0.1f;
        bool isRunning = isMoving && Input.GetKey(KeyCode.LeftShift) && !isAiming;

        float currentSpeed = 0f;
        float animSpeedValue = 0f;

        if (isRunning)
        {
            currentSpeed = runSpeed;
            animSpeedValue = 1.0f;
        }
        else if (isMoving)
        {
            currentSpeed = walkSpeed;
            animSpeedValue = 0.5f;
        }

        // 3. 位移與轉向控制
        if (isMoving)
        {
            transform.position += moveDir * currentSpeed * Time.deltaTime;
        }

        if (isAiming)
        {
            // 瞄準狀態：角色身體永遠對齊鏡頭正前方（方便橫移瞄準射擊）
            if (camForward.sqrMagnitude > 0.001f)
            {
                Quaternion aimRotation = Quaternion.LookRotation(camForward);
                transform.rotation = Quaternion.Slerp(transform.rotation, aimRotation, rotateSpeed * 1.5f * Time.deltaTime);
            }
        }
        else if (isMoving)
        {
            // 一般狀態：角色轉向移動方向
            Quaternion moveRotation = Quaternion.LookRotation(moveDir);
            transform.rotation = Quaternion.Slerp(transform.rotation, moveRotation, rotateSpeed * Time.deltaTime);
        }

        // 4. 更新 Animator 參數
        if (animator != null)
        {
            animator.SetFloat("Speed", animSpeedValue, 0.1f, Time.deltaTime);
            animator.SetBool("IsAiming", isAiming);

            if (Input.GetMouseButtonDown(0))
            {
                animator.SetTrigger("Shoot");
            }
        }
    }
}