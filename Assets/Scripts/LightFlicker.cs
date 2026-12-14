using UnityEngine;
using System.Collections;

public class LightFlicker : MonoBehaviour
{
    public Light targetLight;
    public Renderer lampRenderer;

    public float minDelay = 2f;
    public float maxDelay = 6f;
    public float offDuration = 0.15f;

    private Material lampMaterial;
    private Color originalEmission;

    void Start()
    {
        lampMaterial = lampRenderer.material;
        originalEmission = lampMaterial.GetColor("_EmissionColor");

        StartCoroutine(Flicker());
    }

    void OnDestroy()
    {
        if (lampMaterial) Destroy(lampMaterial);
    }

    IEnumerator Flicker()
    {
        while (true)
        {
            yield return new WaitForSeconds(
                Random.Range(minDelay, maxDelay)
            );

            targetLight.enabled = false;
            lampMaterial.SetColor("_EmissionColor", Color.black);

            yield return new WaitForSeconds(offDuration);

            targetLight.enabled = true;
            lampMaterial.SetColor("_EmissionColor", originalEmission);
        }
    }
}
