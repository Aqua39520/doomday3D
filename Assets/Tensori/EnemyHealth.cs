using UnityEngine;
using UnityEngine.AI;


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

    public bool Dead => isDead;
    Renderer[] parts;
    MaterialPropertyBlock hitTint;

    void Awake()
    {
        currentHealth = maxHealth;
        parts = GetComponentsInChildren<Renderer>();
        hitTint = new MaterialPropertyBlock();
        hitTint.SetColor("_BaseColor", new Color(3,.42f,.32f));
        animator = GetComponentInChildren<Animator>();
        aiScript = GetComponent<ZombieWalkWander>();
        agent = GetComponent<NavMeshAgent>();
        colliders = GetComponentsInChildren<Collider>();
    }

    // 讓外部武器、子彈或玩家攻擊呼叫的扣血方法
    public void TakeDamage(int damage)
    {
        if (isDead || damage <= 0) return;
        if (TryGetComponent<HearingEnemyAI>(out var siren)) { siren.ApplyStrain(damage); return; } // 已經死了就不再扣血

        currentHealth -= damage;
        if (aiScript) aiScript.Alert();
        foreach (var part in parts) if (part) part.SetPropertyBlock(hitTint);
        CancelInvoke(nameof(ClearTint));
        Invoke(nameof(ClearTint), .095f);

        if (currentHealth <= 0)
        {
            currentHealth = 0;
            Die();
        }
    }

    void Die()
    {
        isDead = true;
        if (MissionManager.Instance) MissionManager.Instance.RegisterKill();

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


    void ClearTint()
    {
        foreach (var part in parts) if (part) part.SetPropertyBlock(null);
    }
}
