using System.Collections;
using UnityEngine;

public class FollowPlayer : MonoBehaviour
{
    [Header("跟隨目標（合作夥伴直接把主角拖進來）")]
    public Transform target;

    [Header("跟隨主角設定")]
    public float stopDistance = 2.0f;     // 停在主角身邊的距離
    public float slowDownDistance = 3.5f; // 靠近主角時提前減速
    public float catchUpDistance = 7.0f;  // 超過此距離加速追趕

    [Header("移動速度與加減速")]
    public float normalSpeed = 3.5f;      // 一般跟隨速度（對應 Blend Tree 的 3.5）
    public float maxSpeed = 6.5f;         // 追趕時的最大速度
    public float acceleration = 6.0f;     // 起步加速度
    public float deceleration = 8.0f;     // 煞車減速度
    public float turnSpeed = 8.0f;        // 轉身平滑度

    [Header("貼身自衛攻擊設定")]
    public string enemyTag = "Enemy";     // 怪物標籤名稱
    public float attackRange = 2.5f;      // 怪物多近時自衛出招（Scene 紅圈）
    public float attackDuration = 2.7f;   // 配合雙手魔法動作長度（約2.7秒）
    public float attackCooldown = 3.0f;   // 兩次攻擊冷卻時間（秒）

    [Header("傷害設定")]
    public int damagePerHit = 10;         // 每次扣 10 滴血
    public float hitDelay = 1.0f;         // 施法聚氣到法術爆發扣血的延遲（秒）

    [Header("動畫微調")]
    public float maxSprintAnimSpeed = 1.35f;
    public float animDampTime = 0.1f;

    private Animator anim;
    private Vector3 lastTargetPos;
    private float targetSpeed;
    private float currentSpeed;
    private float attackTimer;
    private float cooldownTimer;
    private bool tagWarningShown;

    void Start()
    {
        anim = GetComponent<Animator>();
        if (target != null)
        {
            lastTargetPos = target.position;
        }
    }

    void Update()
    {
        // 1. 冷卻與出招硬直計時
        if (cooldownTimer > 0f) cooldownTimer -= Time.deltaTime;

        if (attackTimer > 0f)
        {
            attackTimer -= Time.deltaTime;
            currentSpeed = Mathf.MoveTowards(currentSpeed, 0f, deceleration * Time.deltaTime);
            UpdateAnimator();
            return;
        }

        if (target == null) return;

        // 2. 偵測主角移動速度
        Vector3 targetDelta = target.position - lastTargetPos;
        targetDelta.y = 0;
        float rawSpeed = targetDelta.magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
        targetSpeed = Mathf.Lerp(targetSpeed, rawSpeed, 8f * Time.deltaTime);
        lastTargetPos = target.position;

        // 3. 貼身檢查身邊是否有怪物（只自衛，不脫隊）
        Transform nearbyEnemy = FindNearbyEnemy();
        if (nearbyEnemy != null && cooldownTimer <= 0f)
        {
            Vector3 toEnemy = nearbyEnemy.position - transform.position;
            toEnemy.y = 0;
            if (toEnemy.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.LookRotation(toEnemy);
            }

            TriggerAttack(nearbyEnemy);
            return;
        }

        // 4. 移動核心：100% 只朝主角移動
        Vector3 toPlayer = target.position - transform.position;
        toPlayer.y = 0;
        float distanceToPlayer = toPlayer.magnitude;

        float desiredSpeed = 0f;
        if (distanceToPlayer > stopDistance)
        {
            if (distanceToPlayer < slowDownDistance)
            {
                float slowT = Mathf.InverseLerp(stopDistance, slowDownDistance, distanceToPlayer);
                desiredSpeed = Mathf.Lerp(0f, normalSpeed, slowT);
            }
            else
            {
                float catchT = Mathf.InverseLerp(slowDownDistance, catchUpDistance, distanceToPlayer);
                float catchUpSpeed = Mathf.Lerp(normalSpeed, maxSpeed, catchT);
                desiredSpeed = Mathf.Clamp(Mathf.Max(targetSpeed, catchUpSpeed), 0f, maxSpeed);
            }
        }

        float rate = (desiredSpeed > currentSpeed) ? acceleration : deceleration;
        currentSpeed = Mathf.MoveTowards(currentSpeed, desiredSpeed, rate * Time.deltaTime);

        if (currentSpeed > 0.01f && toPlayer.sqrMagnitude > 0.001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(toPlayer);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, turnSpeed * Time.deltaTime);
            transform.position += toPlayer.normalized * currentSpeed * Time.deltaTime;
        }

        UpdateAnimator();
    }

    Transform FindNearbyEnemy()
    {
        GameObject[] enemies;
        try
        {
            enemies = GameObject.FindGameObjectsWithTag(enemyTag);
        }
        catch (UnityException)
        {
            if (!tagWarningShown)
            {
                Debug.LogWarning($"尚未建立 '{enemyTag}' 標籤。");
                tagWarningShown = true;
            }
            return null;
        }

        Transform closest = null;
        float minDist = attackRange;

        foreach (GameObject enemy in enemies)
        {
            if (!enemy.activeInHierarchy) continue;

            Vector3 diff = enemy.transform.position - transform.position;
            diff.y = 0;
            float dist = diff.magnitude;

            if (dist <= minDist)
            {
                minDist = dist;
                closest = enemy.transform;
            }
        }

        return closest;
    }

    void UpdateAnimator()
    {
        if (anim == null) return;

        anim.SetFloat("Speed", currentSpeed, animDampTime, Time.deltaTime);

        if (attackTimer <= 0f && currentSpeed > normalSpeed)
        {
            anim.speed = Mathf.Clamp(currentSpeed / normalSpeed, 1f, maxSprintAnimSpeed);
        }
        else
        {
            anim.speed = 1f;
        }
    }

    public void TriggerAttack(Transform enemyTarget = null)
    {
        if (anim == null) return;

        anim.speed = 1f;
        anim.SetTrigger("Attack");
        attackTimer = attackDuration;
        cooldownTimer = attackCooldown;

        if (enemyTarget != null)
        {
            StartCoroutine(DealDamageCoroutine(enemyTarget));
        }
    }

    private IEnumerator DealDamageCoroutine(Transform enemyTarget)
    {
        yield return new WaitForSeconds(hitDelay);

        if (enemyTarget != null)
        {
            EnemyHealth enemyHealth = enemyTarget.GetComponent<EnemyHealth>();
            if (enemyHealth != null)
            {
                enemyHealth.TakeDamage(damagePerHit);
            }
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}