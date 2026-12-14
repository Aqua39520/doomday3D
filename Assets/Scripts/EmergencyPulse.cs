using UnityEngine;

public class EmergencyPulse : MonoBehaviour
{
    public Light targetLight;
    public Renderer lampRenderer;

    public float minIntensity = 0.5f;
    public float maxIntensity = 10f;
    public float cycleDuration = 3f;

    private Material lampMaterial;
    private Color originalEmission;

    void Start()
    {
        lampMaterial = lampRenderer.material;
        originalEmission = lampMaterial.GetColor("_EmissionColor");
    }

    void OnDestroy()
    {
        if (lampMaterial) Destroy(lampMaterial);
    }

    void Update()
    {
        float pulse = (Mathf.Sin(
            Time.time * 2f * Mathf.PI / cycleDuration
        ) + 1f) / 2f;

        targetLight.intensity = Mathf.Lerp(
            minIntensity, maxIntensity, pulse
        );

        lampMaterial.SetColor(
            "_EmissionColor",
            originalEmission * Mathf.Lerp(0.05f, 1f, pulse)
        );
    }
}
