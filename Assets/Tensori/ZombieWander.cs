using UnityEngine;
using UnityEngine.AI;

public class ZombieWalkWander : MonoBehaviour
{
    [Header("偵測與攻擊設定")]
    public Transform player;               // 玩家 Transform（不拉也會自動抓 Tag 為 Player 的物件）
    public float detectRange = 10f;        // 發現玩家的距離
    public float loseTargetRange = 15f;    // 超過這個距離就放棄追擊回去遊蕩
    public float attackRange = 1.8f;       // 攻擊距離
    public float attackCooldown = 1.5f;    // 攻擊冷卻時間（秒）
    public int attackDamage = 10;          // 每次攻擊傷害

    [Header("移動速度設定")]
    public float wanderSpeed = 1.5f;       // 平時遊蕩速度
    public float chaseSpeed = 4.0f;        // 看到玩家衝上去的速度
    public float turnSpeed = 6f;

    [Header("遊蕩設定")]
    public float wanderRadius = 10f;
    public float minWanderDistance = 2.0f;
    public float maxWalkTime = 8f;
    public float idleWaitTime = 1.5f;

    private NavMeshAgent agent;
    private Animator animator;
    private float walkTimer;
    private float waitTimer;
    private float lastAttackTime;
    private bool isWaiting;
    private bool isChasing;
    private Vector3 targetPosition;
    private bool useNavMesh = false;

    PlayerHealth health;
    float strikeAt, nextPath, alertUntil;
    public void Alert() => alertUntil = Time.time + 8f;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponentInChildren<Animator>();

        if (player == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null) player = playerObj.transform;
        }

        if (agent != null)
        {
            agent.updatePosition = true;
            agent.updateRotation = true;
            useNavMesh = agent.enabled && agent.isOnNavMesh;
        }

        if (player) health = player.GetComponent<PlayerHealth>();
        lastAttackTime = -attackCooldown;
        PickNewDestination();
    }

    bool Visible()
    {
        Vector3 eye = transform.position + Vector3.up * 1.24f;
        return !Physics.Linecast(eye, player.position + Vector3.up * 1.1f,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
    }

    void Update()
    {
        if (!player || (GuardianRun.Active && !GuardianRun.Active.Playing)) return;
        useNavMesh = agent && agent.enabled && agent.isOnNavMesh;
        if (!useNavMesh && GuardianRun.Active) return;
        float distance = Vector3.Distance(player.position, transform.position);
        if (strikeAt > 0)
        {
            if (Time.time >= strikeAt)
            {
                strikeAt = 0;
                if (health && distance <= attackRange + .12f && Visible())
                    health.TakeDamage(attackDamage);
            }
            return;
        }
        if (!isChasing && (Time.time < alertUntil || distance <= detectRange && Visible()))
        {
            isChasing = true;
            if (GuardianRun.Active) GuardianRun.Active.sound.Infected(transform.position,false);
            isWaiting = false;
        }
        if (isChasing && distance > loseTargetRange && Time.time >= alertUntil)
        {
            isChasing = false;
            PickNewDestination();
        }
        if (!isChasing) { WanderBehavior(); return; }

        if (distance <= attackRange && Visible())
        {
            if (useNavMesh && agent.hasPath) agent.ResetPath();
            Vector3 dir = player.position - transform.position;
            dir.y = 0;
            if (dir.sqrMagnitude > .001f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), turnSpeed * Time.deltaTime);
            SetAnimSpeed(0);
            if (Time.time - lastAttackTime >= attackCooldown)
            {
                lastAttackTime = Time.time;
                if (GuardianRun.Active) GuardianRun.Active.sound.Infected(transform.position,true);
                strikeAt = Time.time + .44f;
                if (animator) animator.SetTrigger("Attack");
            }
        }
        else if (useNavMesh)
        {
            agent.speed = chaseSpeed;
            if (Time.time >= nextPath)
            {
                nextPath = Time.time + .17f;
                agent.SetDestination(player.position);
            }
            SetAnimSpeed(agent.velocity.magnitude);
        }
        else
        {
            Vector3 delta = player.position - transform.position;
            delta.y = 0;
            if (Visible() && delta.sqrMagnitude > .01f)
            {
                transform.rotation = Quaternion.LookRotation(delta);
                transform.position += delta.normalized * chaseSpeed * Time.deltaTime;
            }
        }
    }

    void WanderBehavior()
    {
        float currentSpeed = 0f;

        if (isWaiting)
        {
            waitTimer += Time.deltaTime;
            SetAnimSpeed(0f);

            if (waitTimer >= idleWaitTime)
            {
                isWaiting = false;
                PickNewDestination();
            }
            return;
        }

        walkTimer += Time.deltaTime;

        if (useNavMesh)
        {
            agent.speed = wanderSpeed;
            currentSpeed = agent.velocity.magnitude;

            bool reached = !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.25f;
            if (reached || walkTimer >= maxWalkTime)
            {
                StartWait();
            }
        }
        else
        {
            Vector3 direction = targetPosition - transform.position;
            direction.y = 0f;

            if (direction.sqrMagnitude > 0.09f)
            {
                Quaternion targetRot = Quaternion.LookRotation(direction);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, turnSpeed * Time.deltaTime);
                transform.position += transform.forward * wanderSpeed * Time.deltaTime;
                currentSpeed = wanderSpeed;
            }

            if (direction.sqrMagnitude <= 0.3f || walkTimer >= maxWalkTime)
            {
                StartWait();
            }
        }

        SetAnimSpeed(currentSpeed);
    }

    void SetAnimSpeed(float speedValue)
    {
        if (animator != null)
        {
            animator.SetFloat("Speed", speedValue);
            animator.SetBool("IsChasing", isChasing); // 加上這行，讓衝刺動畫同步切換
        }
    }

    void StartWait()
    {
        isWaiting = true;
        waitTimer = 0f;
        walkTimer = 0f;

        if (useNavMesh && agent.hasPath)
        {
            agent.ResetPath();
        }
    }

    void PickNewDestination()
    {
        walkTimer = 0f;
        waitTimer = 0f;
        isWaiting = false;

        Vector2 dir2D = Random.insideUnitCircle.normalized;
        float dist = Random.Range(Mathf.Min(minWanderDistance, wanderRadius), Mathf.Max(minWanderDistance, wanderRadius));

        Vector3 candidate = new Vector3(
            transform.position.x + dir2D.x * dist,
            transform.position.y,
            transform.position.z + dir2D.y * dist
        );

        if (useNavMesh)
        {
            NavMeshHit hit;
            if (NavMesh.SamplePosition(candidate, out hit, wanderRadius * 0.5f, NavMesh.AllAreas))
            {
                agent.SetDestination(hit.position);
                return;
            }
        }

        targetPosition = candidate;
    }

    // 在 Scene 視窗畫出偵測範圍（黃圈）與攻擊範圍（紅圈），方便調整數值
    void OnDrawGizmos()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectRange);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}
