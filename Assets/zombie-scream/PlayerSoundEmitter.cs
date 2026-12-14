
using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerSoundEmitter : MonoBehaviour
{
    public static event Action<Vector3, float> OnSoundEmitted;

    [Header("移動與聲音設定")]
    public float walkSoundRadius = 6f;
    public float runSoundRadius = 14f;
    public float runSpeedThreshold = 4.5f;
    public float stepInterval = 0.55f;
    public float minMoveDistance = 0.05f;
    public float minMoveSpeed = 0.3f;

    [Header("安靜移動設定")]
    public float quietSoundRadius = 1.4f;

    [Header("測試設定")]
    public bool enableTestKeys = false;
    public bool debugSound = false;

    [Header("可選音效")]
    public AudioSource audioSource;
    public AudioClip footstepClip;

    private Vector3 lastPos;
    private float stepTimer;
    private float accumulatedDistance;

    public float Meter { get; private set; }
    public float LastRadius { get; private set; }

    private ShooterController shooter;

    void Start()
    {
        shooter = GetComponent<ShooterController>();
        lastPos = transform.position;

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();
    }

    void Update()
    {
        // 計算玩家實際移動距離
        Vector3 flatDelta = transform.position - lastPos;
        flatDelta.y = 0f;

        float movedDist = flatDelta.magnitude;

        float currentSpeed =
            movedDist / Mathf.Max(Time.deltaTime, 0.0001f);

        lastPos = transform.position;

        // 暫停或禁止操作時，不產生腳步聲
        if (GuardianRun.Active &&
            (!GuardianRun.Active.Playing ||
             GuardianRun.Active.InputHeld))
        {
            ResetFootsteps();
            return;
        }

        Meter = Mathf.Max(
            0f,
            Meter - Time.deltaTime * 0.85f
        );

        // 測試聲音
        if (enableTestKeys && Keyboard.current != null)
        {
            if (Keyboard.current.fKey.wasPressedThisFrame)
            {
                EmitSound(transform.position, runSoundRadius);
            }
            else if (Keyboard.current.gKey.wasPressedThisFrame)
            {
                EmitSound(transform.position, walkSoundRadius);
            }
        }

        // 沒有移動操作：立即停止腳步聲
        if (!HasMovementInput())
        {
            ResetFootsteps();
            return;
        }

        // 排除微小位移及瞬間傳送
        if (currentSpeed < minMoveSpeed || movedDist >= 1.5f)
        {
            ResetFootsteps();
            return;
        }

        accumulatedDistance += movedDist;
        stepTimer += Time.deltaTime;

        bool isRunning = currentSpeed >= runSpeedThreshold;

        float currentInterval = isRunning
            ? stepInterval * 0.65f
            : stepInterval;

        // 必須真的移動一段距離才會發聲
        if (stepTimer >= currentInterval &&
            accumulatedDistance >= minMoveDistance)
        {
            ResetFootsteps();

            float radius = isRunning
                ? runSoundRadius
                : walkSoundRadius;

            // 安靜移動
            if (shooter && shooter.Quiet)
            {
                radius = quietSoundRadius;
            }

            EmitSound(transform.position, radius);
            if (!footstepClip && GuardianRun.Active)
                GuardianRun.Active.sound.PlayerStep(shooter && shooter.Quiet,isRunning);
        }
    }

    // 判斷玩家是否真的有移動操作
    private bool HasMovementInput()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard != null)
        {
            if (keyboard.wKey.isPressed ||
                keyboard.aKey.isPressed ||
                keyboard.sKey.isPressed ||
                keyboard.dKey.isPressed ||
                keyboard.upArrowKey.isPressed ||
                keyboard.downArrowKey.isPressed ||
                keyboard.leftArrowKey.isPressed ||
                keyboard.rightArrowKey.isPressed)
            {
                return true;
            }
        }

        // 支援遊戲手把
        Gamepad gamepad = Gamepad.current;

        if (gamepad != null)
        {
            if (gamepad.leftStick.ReadValue().sqrMagnitude > 0.04f)
            {
                return true;
            }

            if (gamepad.dpad.ReadValue().sqrMagnitude > 0.04f)
            {
                return true;
            }
        }

        return false;
    }

    // 清除腳步計時與累積距離
    private void ResetFootsteps()
    {
        stepTimer = 0f;
        accumulatedDistance = 0f;
    }

    // 公開聲音介面，保留槍械及其他物件呼叫功能
    public void EmitSound(Vector3 position, float radius)
    {
        if (radius <= 0f)
            return;

        Meter = Mathf.Max(
            Meter,
            Mathf.Clamp01(radius / 18f)
        );

        LastRadius = radius;

        OnSoundEmitted?.Invoke(position, radius);

        if (debugSound)
        {
            Debug.Log(
                $"[PlayerSound] 發出聲音，半徑：{radius:F2}"
            );
        }

        if (audioSource != null && footstepClip != null)
        {
            audioSource.PlayOneShot(
                footstepClip,
                Mathf.Clamp01(radius / 15f)
            );
        }
    }
}
