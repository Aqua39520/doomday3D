using UnityEngine;

public class Bullet : MonoBehaviour
{
    [Header("子彈數值設定")]
    public float speed = 45f;      // 子彈飛行速度
    public float lifeTime = 3f;    // 3 秒後自動銷毀避免佔用記憶體
    public float damage = 25f;     // 每發子彈造成的傷害值

    void Start()
    {
        Destroy(gameObject, lifeTime);
    }

    void Update()
    {
        // 沿著子彈自身正前方 (Z軸) 高速飛行
        transform.Translate(Vector3.forward * speed * Time.deltaTime);
    }

    private void OnTriggerEnter(Collider other)
    {
        // 避免子彈剛射出就撞到玩家自己 (N1) 或其他子彈
        if (other.transform.root.CompareTag("Player") || other.GetComponent<Bullet>() != null) return;

        if (other.isTrigger) return;
        ApplyHit(other, damage);
        enabled = false;
        Destroy(gameObject);
    }

    public static bool ApplyHit(Collider other, float amount)
    {
        var core = other.GetComponentInParent<CoreWarden>();
        if (core) return core.Hit(amount, other);
        var siren = other.GetComponentInParent<HearingEnemyAI>();
        if (siren) return siren.ApplyStrain(amount);
        var enemy = other.GetComponentInParent<EnemyHealth>();
        if (enemy && enemy.enabled)
        {
            enemy.TakeDamage(Mathf.CeilToInt(amount));
            return true;
        }
        var target = other.GetComponentInParent<TargetHealth>();
        if (!target || !target.enabled) return false;
        target.TakeDamage(amount);
        return true;
    }
}
