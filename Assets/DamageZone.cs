using UnityEngine;

public class DamageZone : MonoBehaviour
{
    [Header("傷害設定")]
    public float damageAmount = 20f;       // 每次造成的傷害值
    public bool isContinuous = false;      // 勾選=站在裡面持續扣血；不勾選=碰到瞬間扣一次血
    public float damageInterval = 0.5f;    // 持續扣血的間隔秒數

    private float damageTimer = 0f;

    // 玩家走進或碰到此區域的瞬間觸發
    private void OnTriggerEnter(Collider other)
    {
        PlayerHealth player = other.GetComponentInParent<PlayerHealth>();
        if (player != null)
        {
            player.TakeDamage(damageAmount);
            damageTimer = 0f;
        }
    }

    // 若勾選「持續扣血」，玩家停留在區域內會每隔 damageInterval 秒扣一次血
    private void OnTriggerStay(Collider other)
    {
        if (!isContinuous) return;

        PlayerHealth player = other.GetComponentInParent<PlayerHealth>();
        if (player != null)
        {
            damageTimer += Time.deltaTime;
            if (damageTimer >= damageInterval)
            {
                player.TakeDamage(damageAmount);
                damageTimer = 0f;
            }
        }
    }
}