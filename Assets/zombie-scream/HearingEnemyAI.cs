using System;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class HearingEnemyAI : MonoBehaviour
{
    public static event Action<string> OnMonsterMessage;

    [Header("發送訊息與開始聽力設定")]
    [TextArea]
    public string preListenMessage = "警告：喇叭頭怪物已進入區域，移動或開槍會暴露你的位置！";
    public string startListenMessage = "怪物已開始透過聽力偵測聲音！";
    [TextArea]
    public string cycleListenWarningMessage = "警示：喇叭頭停下來側耳聆聽了！";
    public float listenDelay = 1.5f;
    public Text optionalMessageText;
    public float messageDisplayTime = 3.0f;

    [Header("定時聆聽動作與聽力設定")]
    public bool unlimitedHearingRange = true;     // 聆聽時段內是否無限聽力範圍
    public float wanderDuration = 10.0f;         // 遊蕩幾秒後，停下來做聆聽動作
    public float listenActionDuration = 3.0f;    // 每次停下來做聆聽動作的秒數（只有這段時間會聽聲音）
    public float investigateDuration = 2.0f;       // 抵達聲源點後停留幾秒再繼續遊蕩
    public float directSenseRange = 18.0f;         // 靠近玩家此範圍內，直接感知並加速衝過去攻擊
    public string listenTriggerName = "";          // 可選：若 Animator 有專屬聆聽 Trigger 可填名稱，留空則以 Speed = 0 停下聆聽

    [Header("持續遊蕩設定")]
    public bool enableWander = true;
    public float wanderRadius = 10f;
    public float wanderInterval = 3.5f;

    [Header("移動與加速設定")]
    public float normalMoveSpeed = 10.0f;
    public float heardMoveSpeed = 30.0f;
    public float alertTurnSpeed = 8f;
    public float arriveThreshold = 1.2f;

    [Header("衝擊波攻擊設定（扁圓球擴散）")]
    public Transform playerTransform;
    public Transform shockwaveOrigin;
    public GameObject shockwavePrefab;
    public float attackRange = 12f;
    public float shockwaveMaxRadius = 35f;
    public float shockwaveExpandSpeed = 75f;
    public float shockwaveDuration = 0.6f;
    [Range(0.05f, 1f)]
    public float shockwaveHeightRatio = 0.15f;
    public float shockwaveSpawnDelay = 0.6f;
    public bool useAnimationEvent = false;
    public float attackCooldown = 2.0f;
    public int attackDamage = 20;
    public string attackTriggerName = "Attack";
    public AudioClip attackClip;

    [Header("測試快捷鍵")]
    public bool enableTestKeyT = true;

    [Header("可選音效與動畫")]
    public AudioSource alertAudioSource;
    public AudioClip alertScreamClip;
    public float screamCooldown = 4f;

    private NavMeshAgent agent;
    private Animator animator;

    private bool isSystemActive = false;      // 暖機延遲結束後為 true
    private bool isInListenAction = false;    // true = 正在做「聆聽動作」且會聽聲音；false = 不在聆聽時段
    private bool hasHeardSound = false;
    private float wanderCycleTimer = 0f;
    private float listenActionTimer = 0f;
    private Vector3 investigatedPos;
    private Vector3 wanderTargetPos;
    private float wanderTimer = 0f;
    private float investigateTimer = 0f;
    private float screamTimer = 99f;
    private float attackTimer = 99f;
    private Coroutine messageClearRoutine;
    private Coroutine shockwaveRoutine;

    float resumeAt, vulnerableAt, nextRepath;
    public float Stunned => Mathf.Max(0, resumeAt - Time.time);
    public float Protected => Mathf.Max(0, vulnerableAt - Time.time);
    public bool TryStun()
    {
        if (!isActiveAndEnabled || Protected > 0 || (GuardianRun.Active && !GuardianRun.Active.Playing)) return false;
        resumeAt = Time.time + 5;
        vulnerableAt = resumeAt + 7;
        if (shockwaveRoutine != null) StopCoroutine(shockwaveRoutine);
        attackTimer = 0;
        if (agent && agent.isOnNavMesh)
        {
            agent.ResetPath();
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
        }
        if (animator)
        {
            animator.ResetTrigger(attackTriggerName);
            animator.speed = 0;
        }
        if (GuardianRun.Active) GuardianRun.Active.sound.Play(GuardianAudio.Cue.Stun);
        return true;
    }

    void OnEnable()
    {
        PlayerSoundEmitter.OnSoundEmitted += HandleSoundHeard;
    }

    void OnDisable()
    {
        PlayerSoundEmitter.OnSoundEmitted -= HandleSoundHeard;
    }

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponentInChildren<Animator>();

        if (alertAudioSource == null)
            alertAudioSource = GetComponent<AudioSource>();

        if (playerTransform == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null) playerTransform = playerObj.transform;
        }

        if (agent != null)
        {
            agent.speed = normalMoveSpeed;
        }

        if (animator != null)
        {
            animator.SetFloat("Speed", 0f);
        }

        PickNewWanderDestination();
        StartCoroutine(SendMessageThenStart());
    }

    private IEnumerator SendMessageThenStart()
    {
        isSystemActive = false;
        isInListenAction = false;

        if (!string.IsNullOrEmpty(preListenMessage))
        {
            SendMessageToPlayer(preListenMessage);
        }

        if (listenDelay > 0f)
        {
            yield return new WaitForSeconds(listenDelay);
        }

        isSystemActive = true;

        if (!string.IsNullOrEmpty(startListenMessage))
        {
            SendMessageToPlayer(startListenMessage);
        }

        // 開始時先進入一次聆聽動作
        EnterListenActionPhase(true);
    }

    private void EnterListenActionPhase(bool sendWarning)
    {
        isInListenAction = true;
        listenActionTimer = 0f;
        wanderCycleTimer = 0f;

        if (agent != null && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
        }

        if (animator != null)
        {
            animator.SetFloat("Speed", 0f);
            if (!string.IsNullOrEmpty(listenTriggerName))
            {
                animator.SetTrigger(listenTriggerName);
            }
        }

        if (sendWarning && !string.IsNullOrEmpty(cycleListenWarningMessage))
        {
            SendMessageToPlayer(cycleListenWarningMessage);
        }
    }

    private void SendMessageToPlayer(string msg)
    {
        Debug.Log($"[怪物訊息] {msg}");
        OnMonsterMessage?.Invoke(msg);

        if (optionalMessageText != null)
        {
            optionalMessageText.gameObject.SetActive(true);
            optionalMessageText.text = msg;

            if (messageClearRoutine != null)
            {
                StopCoroutine(messageClearRoutine);
            }
            messageClearRoutine = StartCoroutine(HideMessageAfterDelay());
        }
    }

    private IEnumerator HideMessageAfterDelay()
    {
        yield return new WaitForSeconds(messageDisplayTime);
        if (optionalMessageText != null)
        {
            optionalMessageText.text = "";
            optionalMessageText.gameObject.SetActive(false);
        }
    }

    void Update()
    {
        if (GuardianRun.Active && !GuardianRun.Active.Playing) return;
        if (Stunned > 0) return;
        if (resumeAt > 0)
        {
            resumeAt = 0;
            attackTimer = 0;
            if (animator) { animator.speed = 1; animator.Play("idle"); }
            if (agent && agent.isOnNavMesh) agent.isStopped = false;
        }
        if (enableTestKeyT && Keyboard.current != null && Keyboard.current.tKey.wasPressedThisFrame)
        {
            PerformShockwaveAttack();
        }

        screamTimer += Time.deltaTime;
        attackTimer += Time.deltaTime;
        float currentSpeed = 0f;

        bool playerInDirectSenseRange = false;
        float distToPlayer = float.MaxValue;

        if (playerTransform != null)
        {
            distToPlayer = Vector3.Distance(transform.position, playerTransform.position);
            playerInDirectSenseRange = distToPlayer <= directSenseRange;
        }

        // 1. 玩家在攻擊範圍內：停下並發動衝擊波攻擊
        if (playerTransform != null && distToPlayer <= attackRange && ClearPath())
        {
            FacePosition(playerTransform.position);

            if (agent != null && agent.isOnNavMesh)
            {
                agent.isStopped = true;
            }

            if (attackTimer >= attackCooldown)
            {
                attackTimer = 0f;
                if (GuardianRun.Active) GuardianRun.Active.sound.Play(GuardianAudio.Cue.Warning);
                PerformShockwaveAttack();
            }

            if (animator != null)
            {
                animator.SetFloat("Speed", 0f);
            }
            return;
        }

        // 2. 靠近玩家直接感知範圍：直接感知並加速衝過去攻擊
        if (playerInDirectSenseRange)
        {
            isInListenAction = false;
            MoveTowardTarget(playerTransform.position, heardMoveSpeed, out currentSpeed);
        }
        // 3. 正在前往先前聆聽時聽見的聲源位置
        else if (hasHeardSound)
        {
            Vector3 toTarget = investigatedPos - transform.position;
            toTarget.y = 0f;
            float dist = toTarget.magnitude;

            if (dist > arriveThreshold)
            {
                MoveTowardTarget(investigatedPos, heardMoveSpeed, out currentSpeed);
            }
            else
            {
                if (agent != null && agent.isOnNavMesh)
                {
                    agent.isStopped = true;
                    agent.speed = normalMoveSpeed;
                }

                investigateTimer += Time.deltaTime;
                if (investigateTimer >= investigateDuration)
                {
                    hasHeardSound = false;
                    investigateTimer = 0f;
                    wanderCycleTimer = 0f;
                    PickNewWanderDestination();
                }
            }
        }
        // 4. 正在執行「聆聽動作」的時段：停下來聽 listenActionDuration 秒（只有這段時間會聽聲）
        else if (isSystemActive && isInListenAction)
        {
            listenActionTimer += Time.deltaTime;
            currentSpeed = 0f;

            if (agent != null && agent.isOnNavMesh)
            {
                agent.isStopped = true;
                agent.speed = normalMoveSpeed;
            }

            if (listenActionTimer >= listenActionDuration)
            {
                listenActionTimer = 0f;
                wanderCycleTimer = 0f;
                isInListenAction = false; // 聆聽時段結束，回到不主動聽聲的遊蕩狀態
                PickNewWanderDestination();
            }
        }
        // 5. 非聆聽時段且無聲音/無玩家靠近：持續遊蕩 wanderDuration 秒後，再停下來做聆聽動作
        else if (enableWander)
        {
            wanderTimer += Time.deltaTime;
            if (isSystemActive)
            {
                wanderCycleTimer += Time.deltaTime;
                if (wanderCycleTimer >= wanderDuration)
                {
                    EnterListenActionPhase(true);
                    if (animator != null) animator.SetFloat("Speed", 0f);
                    return;
                }
            }

            if (agent != null && agent.isOnNavMesh)
            {
                agent.isStopped = false;
                agent.speed = normalMoveSpeed;

                if ((!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.25f) || wanderTimer >= wanderInterval)
                {
                    PickNewWanderDestination();
                }

                currentSpeed = agent.velocity.magnitude;
            }
            else
            {
                Vector3 toWander = wanderTargetPos - transform.position;
                toWander.y = 0f;

                if (toWander.sqrMagnitude > 0.09f)
                {
                    FacePosition(wanderTargetPos);
                    transform.position += transform.forward * normalMoveSpeed * Time.deltaTime;
                    currentSpeed = normalMoveSpeed;
                }

                if (toWander.sqrMagnitude <= 0.25f || wanderTimer >= wanderInterval)
                {
                    PickNewWanderDestination();
                }
            }
        }
        else if (agent != null && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.speed = normalMoveSpeed;
        }

        if (animator != null)
        {
            animator.SetFloat("Speed", currentSpeed);
        }
    }

    private void MoveTowardTarget(Vector3 targetPos, float moveSpeed, out float outSpeed)
    {
        outSpeed = 0f;
        FacePosition(targetPos);

        if (agent != null && agent.isOnNavMesh)
        {
            agent.isStopped = false;
            agent.speed = moveSpeed;
            if (Time.time >= nextRepath)
            {
                nextRepath = Time.time + .18f;
                agent.SetDestination(targetPos);
            }
            outSpeed = agent.velocity.magnitude;
        }
        else
        {
            transform.position += transform.forward * moveSpeed * Time.deltaTime;
            outSpeed = moveSpeed;
        }
    }

    private void PickNewWanderDestination()
    {
        wanderTimer = 0f;
        Vector2 circle = UnityEngine.Random.insideUnitCircle * wanderRadius;
        Vector3 candidate = new Vector3(
            transform.position.x + circle.x,
            transform.position.y,
            transform.position.z + circle.y
        );

        if (agent != null && agent.isOnNavMesh)
        {
            if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, wanderRadius, NavMesh.AllAreas))
            {
                wanderTargetPos = hit.position;
                agent.SetDestination(wanderTargetPos);
                return;
            }
        }

        wanderTargetPos = candidate;
    }

    bool ClearPath() => !Physics.Linecast(transform.position + Vector3.up * 1.35f,
        playerTransform.position + Vector3.up * 1.12f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

    private void PerformShockwaveAttack()
    {
        if (animator != null && !string.IsNullOrEmpty(attackTriggerName))
        {
            animator.SetTrigger(attackTriggerName);
        }

        if (alertAudioSource != null && attackClip != null)
        {
            alertAudioSource.PlayOneShot(attackClip);
        }

        if (!useAnimationEvent)
        {
            if (shockwaveRoutine != null)
            {
                StopCoroutine(shockwaveRoutine);
            }
            shockwaveRoutine = StartCoroutine(DelayedShockwaveRoutine());
        }
    }

    public void SpawnShockwaveFromAnimationEvent()
    {
        if (shockwaveRoutine != null)
        {
            StopCoroutine(shockwaveRoutine);
        }
        shockwaveRoutine = StartCoroutine(ExpandShockwaveRoutine());
    }

    private IEnumerator DelayedShockwaveRoutine()
    {
        if (shockwaveSpawnDelay > 0f)
        {
            yield return new WaitForSeconds(shockwaveSpawnDelay);
        }

        yield return ExpandShockwaveRoutine();
    }

    private IEnumerator ExpandShockwaveRoutine()
    {
        if (Stunned > 0) yield break;
        Vector3 originPos = shockwaveOrigin != null
            ? shockwaveOrigin.position
            : transform.position + Vector3.up * 0.6f;

        GameObject waveObj = null;
        if (shockwavePrefab != null)
        {
            waveObj = Instantiate(shockwavePrefab, originPos, Quaternion.identity);
            waveObj.transform.localScale = new Vector3(0.2f, 0.2f * shockwaveHeightRatio, 0.2f);
            Destroy(waveObj, shockwaveDuration + 0.1f);
        }

        bool hasDamagedPlayer = false;
        float elapsed = 0f;
        float currentRadius = 0.2f;

        while (elapsed < shockwaveDuration)
        {
            elapsed += Time.deltaTime;
            currentRadius = Mathf.Min(shockwaveMaxRadius, currentRadius + shockwaveExpandSpeed * Time.deltaTime);

            if (waveObj != null)
            {
                float diameter = currentRadius * 2f;
                waveObj.transform.localScale = new Vector3(
                    diameter,
                    diameter * shockwaveHeightRatio,
                    diameter
                );
            }

            if (!hasDamagedPlayer && playerTransform != null)
            {
                float dist = Vector3.Distance(originPos, playerTransform.position + Vector3.up * 0.8f);
                if (dist <= currentRadius && ClearPath() && Stunned <= 0)
                {
                    hasDamagedPlayer = true;
                    if (playerTransform.TryGetComponent<PlayerHealth>(out var health))
                        health.TakeDamage(attackDamage);
                    Debug.Log($"[衝擊波命中] 對玩家造成 {attackDamage} 點傷害！");
                }
            }

            yield return null;
        }

        if (waveObj != null)
        {
            Destroy(waveObj);
        }
    }

    // 只有在「正在做聆聽動作（isInListenAction）」時才會聽見聲音
    private void HandleSoundHeard(Vector3 soundPos, float soundRadius)
    {
        if (Stunned > 0 || !isSystemActive || !isInListenAction) return;

        if (!unlimitedHearingRange)
        {
            float distanceToSound = Vector3.Distance(transform.position, soundPos);
            if (distanceToSound > soundRadius) return;
        }

        bool wasQuiet = !hasHeardSound;
        hasHeardSound = true;
        isInListenAction = false;
        investigatedPos = soundPos;
        investigateTimer = 0f;

        if (agent != null && agent.isOnNavMesh)
        {
            agent.speed = heardMoveSpeed;
            agent.isStopped = false;
            agent.SetDestination(investigatedPos);
        }

        if (wasQuiet && screamTimer >= screamCooldown)
        {
            screamTimer = 0f;
            if (alertAudioSource != null && alertScreamClip != null)
            {
                alertAudioSource.PlayOneShot(alertScreamClip);
            }
        }
    }

    private void FacePosition(Vector3 worldPos)
    {
        Vector3 dir = worldPos - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(dir);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, alertTurnSpeed * Time.deltaTime);
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(transform.position, directSenseRange);

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, attackRange);

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, shockwaveMaxRadius);

        if (hasHeardSound)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(investigatedPos, 0.6f);
            Gizmos.DrawLine(transform.position + Vector3.up, investigatedPos + Vector3.up);
        }
    }
}
