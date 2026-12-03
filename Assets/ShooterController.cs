using System.Collections;
using UnityEngine;

public class ShooterController : MonoBehaviour
{
    [Header("FPS 移動速度設定")]
    public float walkSpeed = 3.5f;
    public float runSpeed = 6.5f;

    [Header("FPS 滑鼠視角設定")]
    public Transform playerCamera;        // 拖入 N1 底下的 Main Camera
    public float mouseSensitivity = 2.5f; // 滑鼠靈敏度
    public float normalFOV = 70f;         // 平常視野角度
    public float aimFOV = 45f;            // 按右鍵瞄準時拉近的視野角度
    public float zoomSpeed = 12f;

    [Header("射擊、特效與音效設定")]
    public Transform muzzlePoint;         // 拖入槍口的 MuzzlePoint
    public GameObject bulletPrefab;       // 拖入 Bullet Prefab
    public GameObject muzzleFlashPrefab;  // 拖入 MuzzleFlash Prefab
    public AudioSource audioSource;       // 拖入 N1 身上的 Audio Source
    public AudioClip shootSound;          // 拖入開槍音效檔
    public float soundStartTime = 1.0f;   // 開始播放的時間點（秒）
    public float soundEndTime = 1.5f;     // 結束播放的時間點（秒）

    private Animator animator;
    private Camera camComponent;
    private float xRotation = 0f;
    private Coroutine soundCoroutine;

    void Start()
    {
        animator = GetComponent<Animator>();

        // 將玩家 Tag 設為 Player，避免子彈剛射出就撞到自己
        gameObject.tag = "Player";

        if (playerCamera == null && Camera.main != null)
        {
            playerCamera = Camera.main.transform;
        }
        if (playerCamera != null)
        {
            camComponent = playerCamera.GetComponent<Camera>();
        }
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }

        // 進入遊戲鎖定滑鼠游標在準心中央
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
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

        // --- 1. FPS 滑鼠環顧四周 ---
        if (Cursor.lockState == CursorLockMode.Locked)
        {
            float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
            float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

            // 上下看只旋轉攝影機（限制 -80 ~ 80 度）
            xRotation -= mouseY;
            xRotation = Mathf.Clamp(xRotation, -80f, 80f);
            if (playerCamera != null)
            {
                playerCamera.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
            }

            // 左右看旋轉整個角色身體
            transform.Rotate(Vector3.up * mouseX);
        }

        // --- 2. WASD 前後左右移動（相對於角色面朝方向） ---
        float h = Input.GetAxis("Horizontal");
        float v = Input.GetAxis("Vertical");
        Vector3 moveDir = (transform.forward * v + transform.right * h).normalized;

        bool isAiming = Input.GetMouseButton(1);
        bool isMoving = moveDir.magnitude >= 0.1f;
        bool isRunning = isMoving && Input.GetKey(KeyCode.LeftShift) && !isAiming;

        float currentSpeed = isRunning ? runSpeed : (isMoving ? walkSpeed : 0f);
        float animSpeedValue = isRunning ? 1.0f : (isMoving ? 0.5f : 0f);

        if (isMoving)
        {
            transform.position += moveDir * currentSpeed * Time.deltaTime;
        }

        // --- 3. 右鍵瞄準鏡頭拉近 (ADS Zoom) ---
        if (camComponent != null)
        {
            float targetFOV = isAiming ? aimFOV : normalFOV;
            camComponent.fieldOfView = Mathf.Lerp(camComponent.fieldOfView, targetFOV, zoomSpeed * Time.deltaTime);
        }

        // --- 4. 更新動畫與左鍵開槍射擊 ---
        if (animator != null)
        {
            animator.SetFloat("Speed", animSpeedValue, 0.1f, Time.deltaTime);
            animator.SetBool("IsAiming", isAiming);

            if (Input.GetMouseButtonDown(0))
            {
                animator.SetTrigger("Shoot");
                FireWeapon();
            }
        }
    }

    void FireWeapon()
    {
        // A. 播放開槍音效（從第 1.0 秒播到第 1.5 秒）
        if (audioSource != null && shootSound != null)
        {
            if (soundCoroutine != null)
            {
                StopCoroutine(soundCoroutine);
            }
            soundCoroutine = StartCoroutine(PlaySoundSegmentRoutine());
        }

        if (muzzlePoint == null) return;

        // B. 在槍口產生火光特效並跟隨槍口
        if (muzzleFlashPrefab != null)
        {
            GameObject flash = Instantiate(muzzleFlashPrefab, muzzlePoint.position, muzzlePoint.rotation, muzzlePoint);
            Destroy(flash, 0.5f);
        }

        // C. 計算螢幕正中央準心指向的 3D 目標點，讓子彈精準飛向準心
        if (bulletPrefab != null)
        {
            Vector3 targetPoint;
            if (camComponent != null)
            {
                Ray ray = camComponent.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
                if (Physics.Raycast(ray, out RaycastHit hit, 100f))
                {
                    targetPoint = hit.point;
                }
                else
                {
                    targetPoint = ray.GetPoint(100f);
                }
            }
            else
            {
                targetPoint = muzzlePoint.position + muzzlePoint.forward * 100f;
            }

            Vector3 shootDirection = (targetPoint - muzzlePoint.position).normalized;
            Instantiate(bulletPrefab, muzzlePoint.position, Quaternion.LookRotation(shootDirection));
        }
    }

    IEnumerator PlaySoundSegmentRoutine()
    {
        // 避免起始時間超過音檔總長度造成報錯
        float maxTime = Mathf.Max(0f, shootSound.length - 0.01f);
        float safeStart = Mathf.Clamp(soundStartTime, 0f, maxTime);
        float playDuration = Mathf.Max(0f, soundEndTime - safeStart);

        audioSource.clip = shootSound;
        audioSource.time = safeStart;
        audioSource.Play();

        // 等待經過的秒數（1.5 - 1.0 = 0.5 秒）後停止播放
        yield return new WaitForSeconds(playDuration);

        audioSource.Stop();
    }
}