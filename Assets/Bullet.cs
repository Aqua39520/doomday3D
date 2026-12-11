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

        // 檢查擊中的物件（或其父物件）是否帶有 TargetHealth 血量腳本
        TargetHealth target = other.GetComponentInParent<TargetHealth>();
        if (target != null)
        {
            target.TakeDamage(damage);
        }

        // 擊中任何實體或目標後銷毀子彈
        Destroy(gameObject);
    }
}