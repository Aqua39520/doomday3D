using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PlayerHealth : MonoBehaviour
{
    [Header("玩家血量設定")]
    public float maxHealth = 100f;
    public float currentHealth;
    public float respawnDelay = 2.0f;    // 陣亡後幾秒自動滿血復活

    [Header("UI 元件綁定")]
    public Slider healthSlider;          // 拖入 Canvas 裡的 HealthSlider
    public TextMeshProUGUI healthText;   // 拖入 Canvas 裡的 HealthText
    public Image damageOverlay;          // 拖入 Canvas 裡的 DamageOverlay（受傷紅光）

    private Vector3 startPosition;
    private bool isDead = false;
    private Coroutine flashCoroutine;

    void Start()
    {
        currentHealth = maxHealth;
        startPosition = transform.position;
        UpdateHealthUI();
    }

    public bool IsDead => isDead;
    float safeUntil;
    // 公開的扣血介面（陷阱、毒圈或隊友做的敵人皆可呼叫此函式）
    public void TakeDamage(float amount)
    {
        var run = GuardianRun.Active;
        if (isDead || amount <= 0 || (run && (!run.Playing || Time.time < safeUntil))) return;
        safeUntil = Time.time + .45f;
        if (run) run.sound.Play(GuardianAudio.Cue.Hurt);

        currentHealth -= amount;
        currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth);
        UpdateHealthUI();

        // 觸發螢幕閃紅光
        if (damageOverlay != null)
        {
            if (flashCoroutine != null) StopCoroutine(flashCoroutine);
            flashCoroutine = StartCoroutine(DamageFlashRoutine());
        }

        if (currentHealth <= 0f)
        {
            if (run)
            {
                isDead = true;
                run.Defeat();
            }
            else StartCoroutine(DieAndRespawnRoutine());
        }
    }

    // 恢復血量
    public void Heal(float amount)
    {
        currentHealth += amount;
        currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth);
        UpdateHealthUI();
    }

    void UpdateHealthUI()
    {
        if (healthSlider != null)
        {
            healthSlider.maxValue = maxHealth;
            healthSlider.value = currentHealth;
        }

        if (healthText != null)
        {
            healthText.text = $"HP: {Mathf.CeilToInt(currentHealth)} / {Mathf.CeilToInt(maxHealth)}";
        }
    }

    // 螢幕紅光閃爍漸淡效果
    IEnumerator DamageFlashRoutine()
    {
        Color c = damageOverlay.color;
        c.a = 0.35f; // 受傷瞬間紅色透明度
        damageOverlay.color = c;

        while (damageOverlay.color.a > 0.01f)
        {
            c.a = Mathf.Lerp(c.a, 0f, 8f * Time.deltaTime);
            damageOverlay.color = c;
            yield return null;
        }

        c.a = 0f;
        damageOverlay.color = c;
    }

    // 陣亡提示並於幾秒後在起點滿血復活
    IEnumerator DieAndRespawnRoutine()
    {
        isDead = true;
        if (healthText != null)
        {
            healthText.text = "YOU DIED! 準備復活...";
        }

        yield return new WaitForSeconds(respawnDelay);

        var cc = GetComponent<CharacterController>();
        if (cc) cc.enabled = false;
        transform.position = startPosition;
        if (cc) cc.enabled = true;
        currentHealth = maxHealth;
        isDead = false;
        UpdateHealthUI();
    }
}
