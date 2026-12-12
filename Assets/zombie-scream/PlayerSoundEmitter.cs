using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerSoundEmitter : MonoBehaviour
{
    // 聲音事件：(聲音發生位置, 聲音傳播半徑)
    public static event Action<Vector3, float> OnSoundEmitted;

    [Header("移動與聲音設定")]
    public float walkSoundRadius = 6f;       // 走路聲音半徑
    public float runSoundRadius = 14f;       // 奔跑聲音半徑
    public float runSpeedThreshold = 4.5f;   // 超過此速度視為奔跑
    public float stepInterval = 0.55f;       // 腳步聲間隔（秒）
    public float minMoveDistance = 0.05f;

    [Header("測試發聲按鍵（未實作移動時用）")]
    public bool enableTestKeys = true;       // F = 大聲（奔跑半徑），G = 小聲（走路半徑）

    [Header("可選音效")]
    public AudioSource audioSource;
    public AudioClip footstepClip;

    private Vector3 lastPos;
    private float stepTimer;

    void Start()
    {
        lastPos = transform.position;
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();
    }

    void Update()
    {
        if (enableTestKeys && Keyboard.current != null)
        {
            if (Keyboard.current.fKey.wasPressedThisFrame)
            {
                EmitSound(transform.position, runSoundRadius);
                Debug.Log($"[測試發聲] 發出大聲，半徑：{runSoundRadius}");
            }
            else if (Keyboard.current.gKey.wasPressedThisFrame)
            {
                EmitSound(transform.position, walkSoundRadius);
                Debug.Log($"[測試發聲] 發出小聲，半徑：{walkSoundRadius}");
            }
        }

        Vector3 flatDelta = transform.position - lastPos;
        flatDelta.y = 0f;
        float movedDist = flatDelta.magnitude;
        float currentSpeed = movedDist / Mathf.Max(Time.deltaTime, 0.0001f);
        lastPos = transform.position;

        if (movedDist >= minMoveDistance)
        {
            stepTimer += Time.deltaTime;
            float currentInterval = currentSpeed >= runSpeedThreshold ? stepInterval * 0.65f : stepInterval;

            if (stepTimer >= currentInterval)
            {
                stepTimer = 0f;
                float radius = currentSpeed >= runSpeedThreshold ? runSoundRadius : walkSoundRadius;
                EmitSound(transform.position, radius);
            }
        }
        else
        {
            stepTimer = Mathf.Max(0f, stepTimer - Time.deltaTime);
        }
    }

    public void EmitSound(Vector3 position, float radius)
    {
        OnSoundEmitted?.Invoke(position, radius);

        if (audioSource != null && footstepClip != null)
        {
            audioSource.PlayOneShot(footstepClip, Mathf.Clamp01(radius / 15f));
        }
    }
}