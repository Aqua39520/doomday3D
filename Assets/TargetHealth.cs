using System.Collections;
using UnityEngine;

public class TargetHealth : MonoBehaviour
{
    [Header("目標血量設定")]
    public float maxHealth = 100f;
    public float currentHealth;

    [Header("死亡特效（選用）")]
    public GameObject deathEffectPrefab; // 可拖入之前的 MuzzleFlash 或其他粒子特效 Prefab

    private Renderer[] renderers;
    private Color[] originalColors;

    void Start()
    {
        currentHealth = maxHealth;

        // 記錄目標原本的材質顏色，用來製作受擊閃白光效果
        renderers = GetComponentsInChildren<Renderer>();
        originalColors = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i].material.HasProperty("_BaseColor"))
                originalColors[i] = renderers[i].material.GetColor("_BaseColor");
            else if (renderers[i].material.HasProperty("_Color"))
                originalColors[i] = renderers[i].material.color;
        }
    }

    public void TakeDamage(float amount)
    {
        currentHealth -= amount;
        Debug.Log($"{gameObject.name} 受到 {amount} 點傷害，剩餘血量：{Mathf.Max(0f, currentHealth)}");

        // 播放受擊閃光
        StopAllCoroutines();
        StartCoroutine(HitFlashRoutine());

        if (currentHealth <= 0f)
        {
            Die();
        }
    }

    IEnumerator HitFlashRoutine()
    {
        // 瞬間變成亮白色
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i].material.HasProperty("_BaseColor"))
                renderers[i].material.SetColor("_BaseColor", Color.white);
            else if (renderers[i].material.HasProperty("_Color"))
                renderers[i].material.color = Color.white;
        }

        yield return new WaitForSeconds(0.08f);

        // 恢復原本顏色
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i].material.HasProperty("_BaseColor"))
                renderers[i].material.SetColor("_BaseColor", originalColors[i]);
            else if (renderers[i].material.HasProperty("_Color"))
                renderers[i].material.color = originalColors[i];
        }
    }

    void Die()
    {
        if (deathEffectPrefab != null)
        {
            GameObject effect = Instantiate(deathEffectPrefab, transform.position + Vector3.up * 0.5f, Quaternion.identity);
            Destroy(effect, 2f);
        }

        Destroy(gameObject);
    }
}