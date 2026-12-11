
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class ShooterController : MonoBehaviour
{
    [Header("第一人稱移動設定")]
    public float walkSpeed = 22.5f;
    public float runSpeed = 54f;
    public Transform playerCamera;

    [Header("滑鼠視角設定")]
    public float mouseSensitivity = 2f;
    public float aimSensitivity = 1f;
    public float minPitch = -80f;
    public float maxPitch = 80f;

    [Header("瞄準設定")]
    public float normalFOV = 70f;
    public float aimFOV = 45f;
    public float aimZoomSpeed = 10f;

    [Header("射擊、特效與音效設定")]
    public Transform muzzlePoint;
    public GameObject bulletPrefab;
    public GameObject muzzleFlashPrefab;
    public AudioSource audioSource;
    public AudioClip shootSound;
    public float soundStartTime = 1.0f;
    public float soundEndTime = 1.5f;

    [Header("重力設定")]
    public float gravity = -9.81f;

    private Animator animator;
    private CharacterController controller;
    private Camera camComponent;

    private float verticalVelocity;
    private float pitch;

    private Coroutine soundCoroutine;

    void Start()
    {
        animator = GetComponent<Animator>();
        controller = GetComponent<CharacterController>();

        gameObject.tag = "Player";

        if (playerCamera == null && Camera.main != null)
            playerCamera = Camera.main.transform;

        if (playerCamera != null)
        {
            camComponent = playerCamera.GetComponent<Camera>();

            pitch = Mathf.DeltaAngle(
                0f, playerCamera.localEulerAngles.x);
        }

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        if (animator != null)
            animator.applyRootMotion = false;

        if (camComponent != null)
            camComponent.fieldOfView = normalFOV;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        bool shoot = Input.GetMouseButtonDown(0);

        // ESC 解鎖滑鼠
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else if (shoot &&
                 Cursor.lockState != CursorLockMode.Locked)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            shoot = false;
        }

        bool locked =
            Cursor.lockState == CursorLockMode.Locked;

        bool isAiming =
            locked && Input.GetMouseButton(1);

        // 第一人稱滑鼠視角
        if (locked)
            HandleMouseLook(isAiming);

        // 角色移動
        HandleMovement(locked, isAiming);

        // 右鍵瞄準縮放
        HandleAim(isAiming);

        // 射擊
        if (locked && shoot)
        {
            if (animator != null)
                animator.SetTrigger("Shoot");

            FireWeapon();
        }
    }

    void HandleMouseLook(bool isAiming)
    {
        float sensitivity = isAiming
            ? aimSensitivity
            : mouseSensitivity;

        float mouseX =
            Input.GetAxis("Mouse X") * sensitivity;

        float mouseY =
            Input.GetAxis("Mouse Y") * sensitivity;

        // 滑鼠左右：旋轉角色
        transform.Rotate(0f, mouseX, 0f);

        // 滑鼠上下：只旋轉相機
        pitch -= mouseY;

        pitch = Mathf.Clamp(
            pitch, minPitch, maxPitch);

        if (playerCamera != null)
        {
            playerCamera.localRotation =
                Quaternion.Euler(pitch, 0f, 0f);
        }
    }

    void HandleMovement(bool locked, bool isAiming)
    {
        float h = locked
            ? Input.GetAxis("Horizontal") : 0f;

        float v = locked
            ? Input.GetAxis("Vertical") : 0f;

        // WASD 只控制位移，不控制旋轉
        Vector3 moveDir =
            transform.right * h +
            transform.forward * v;

        moveDir = Vector3.ClampMagnitude(moveDir, 1f);

        bool isMoving =
            moveDir.sqrMagnitude >= 0.01f;

        bool isRunning =
            locked &&
            isMoving &&
            Input.GetKey(KeyCode.LeftShift) &&
            !isAiming;

        float currentSpeed =
            isRunning ? runSpeed : walkSpeed;

        // 重力
        if (controller.isGrounded &&
            verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }

        verticalVelocity += gravity * Time.deltaTime;

        Vector3 movement = moveDir * currentSpeed;
        movement.y = verticalVelocity;

        controller.Move(movement * Time.deltaTime);

        // 動畫控制
        if (animator != null)
        {
            float animSpeedValue =
                isRunning ? 1f :
                isMoving ? 0.5f : 0f;

            animator.SetFloat(
                "Speed",
                animSpeedValue,
                0.1f,
                Time.deltaTime);

            animator.SetBool("IsAiming", isAiming);
        }
    }

    void HandleAim(bool isAiming)
    {
        if (camComponent == null)
            return;

        float targetFOV =
            isAiming ? aimFOV : normalFOV;

        camComponent.fieldOfView = Mathf.Lerp(
            camComponent.fieldOfView,
            targetFOV,
            aimZoomSpeed * Time.deltaTime);
    }

    void FireWeapon()
    {
        // 播放射擊音效
        if (audioSource != null && shootSound != null)
        {
            if (soundCoroutine != null)
                StopCoroutine(soundCoroutine);

            soundCoroutine =
                StartCoroutine(PlaySoundSegmentRoutine());
        }

        if (muzzlePoint == null)
            return;

        // 槍口火光
        if (muzzleFlashPrefab != null)
        {
            GameObject flash = Instantiate(
                muzzleFlashPrefab,
                muzzlePoint.position,
                muzzlePoint.rotation,
                muzzlePoint);

            Destroy(flash, 0.5f);
        }

        // 子彈射擊方向
        if (bulletPrefab != null)
        {
            Vector3 targetPoint;

            if (camComponent != null)
            {
                Ray ray = camComponent.ViewportPointToRay(
                    new Vector3(0.5f, 0.5f, 0f));

                targetPoint = ray.GetPoint(100f);

                RaycastHit[] hits = Physics.RaycastAll(
                    ray,
                    100f,
                    Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore);

                float nearestDistance = 100f;

                foreach (RaycastHit hit in hits)
                {
                    // 避免準心射線打到自己
                    if (hit.transform == transform ||
                        hit.transform.IsChildOf(transform))
                        continue;

                    if (hit.distance < nearestDistance)
                    {
                        nearestDistance = hit.distance;
                        targetPoint = hit.point;
                    }
                }
            }
            else
            {
                targetPoint =
                    muzzlePoint.position +
                    muzzlePoint.forward * 100f;
            }

            Vector3 shootDirection =
                (targetPoint - muzzlePoint.position)
                .normalized;

            if (shootDirection.sqrMagnitude > 0.001f)
            {
                Instantiate(
                    bulletPrefab,
                    muzzlePoint.position,
                    Quaternion.LookRotation(shootDirection));
            }
        }
    }

    IEnumerator PlaySoundSegmentRoutine()
    {
        float maxTime =
            Mathf.Max(0f, shootSound.length - 0.01f);

        float safeStart =
            Mathf.Clamp(soundStartTime, 0f, maxTime);

        float safeEnd = Mathf.Clamp(
            soundEndTime, safeStart, shootSound.length);

        float playDuration = safeEnd - safeStart;

        audioSource.clip = shootSound;
        audioSource.time = safeStart;
        audioSource.Play();

        yield return new WaitForSeconds(playDuration);

        audioSource.Stop();
        soundCoroutine = null;
    }
}
