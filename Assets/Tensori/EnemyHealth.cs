using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

public class EnemyHealth : MonoBehaviour
{
    [Header("血量設定")]
    public int maxHealth = 100;
    public int currentHealth;

    [Header("死亡設定")]
    public float destroyDelay = 5f; // 死掉幾秒後屍體消失（設 0 代表不消失）

    private Animator animator;
    private ZombieWalkWander aiScript;
    private NavMeshAgent agent;
    private Collider[] colliders;
    private bool isDead = false;

    void Start()
    {
        currentHealth = maxHealth;
        animator = GetComponentInChildren<Animator>();
        aiScript = GetComponent<ZombieWalkWander>();
        agent = GetComponent<NavMeshAgent>();
        colliders = GetComponentsInChildren<Collider>();
    }

    // 讓外部武器、子彈或玩家攻擊呼叫的扣血方法
    public void TakeDamage(int damage)
    {
        if (isDead) return; // 已經死了就不再扣血

        currentHealth -= damage;
        Debug.Log($"殭屍受到 {damage} 點傷害，剩餘血量：{currentHealth}");

        if (currentHealth <= 0)
        {
            currentHealth = 0;
            Die();
        }
    }

    void Die()
    {
        isDead = true;
        Debug.Log("殭屍死亡！");

        // 1. 觸發死亡動畫
        if (animator != null)
        {
            animator.ResetTrigger("Attack");
            animator.SetTrigger("Die");
        }

        // 2. 關閉遊蕩/追擊/攻擊腳本，避免屍體繼續滑行或揮砍
        if (aiScript != null)
        {
            aiScript.enabled = false;
        }

        // 3. 停止 NavMeshAgent
        if (agent != null && agent.enabled)
        {
            if (agent.isOnNavMesh) agent.ResetPath();
            agent.enabled = false;
        }

        // 4. 關閉碰撞體，避免屍體擋住玩家走路或繼續被鞭屍
        foreach (Collider col in colliders)
        {
            col.enabled = false;
        }

        // 5. 延遲銷毀物件
        if (destroyDelay > 0f)
        {
            Destroy(gameObject, destroyDelay);
        }
    }

    // 【測試用】按鍵盤 K 鍵直接對殭屍造成 40 點傷害，方便你測試死亡動畫
    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.kKey.wasPressedThisFrame)
        {
            TakeDamage(40);
        }
    }
}