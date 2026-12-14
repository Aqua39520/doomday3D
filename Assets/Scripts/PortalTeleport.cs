using UnityEngine;

public class PortalTeleport : MonoBehaviour
{
    [Header("下一關場景名稱")]
    public string nextSceneName;

    private void OnTriggerEnter(Collider other)
    {
        if (!other.TryGetComponent<PlayerHealth>(out var player) || player.IsDead) return;
        if (GuardianRun.Active)
        {
            GuardianRun.Active.CrossPortal(nextSceneName);
            return;
        }
        if (MissionManager.Instance && !MissionManager.Instance.IsMissionCompleted) return;

        if (!string.IsNullOrEmpty(nextSceneName) &&
            !Application.CanStreamedLevelBeLoaded(nextSceneName))
        {
            Debug.LogError("找不到場景：" + nextSceneName);
            return;
        }

        if (FadeTransition.Instance == null)
        {
            Debug.LogError("找不到 FadeTransition！");
            return;
        }

        Debug.Log("主角進入傳送門！");

        FadeTransition.Instance.LoadNextScene(nextSceneName);
    }
}
