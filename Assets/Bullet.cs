using UnityEngine;

public class Bullet : MonoBehaviour
{
    public float speed = 45f;      // 子彈飛行速度
    public float lifeTime = 3f;    // 3 秒後自動銷毀避免佔用記憶體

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
        if (other.CompareTag("Player") || other.GetComponent<Bullet>() != null) return;

        // 擊中場景物體後銷毀子彈
        Destroy(gameObject);
    }
}