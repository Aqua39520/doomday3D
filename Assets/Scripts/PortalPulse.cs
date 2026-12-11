using UnityEngine;

public class PortalPulse : MonoBehaviour
{
    [Header("傳送門光源")]
    public Light portalLight;

    [Header("能量脈動設定")]
    public float baseIntensity = 8f;
    public float pulseAmount = 2f;
    public float pulseSpeed = 2f;

    void Update()
    {
        if (portalLight == null) return;

        float pulse = Mathf.Sin(Time.time * pulseSpeed);

        portalLight.intensity =
            baseIntensity + pulse * pulseAmount;
    }
}