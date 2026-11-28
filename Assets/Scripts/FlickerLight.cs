
using UnityEngine;

public class FlickerLight : MonoBehaviour
{
    public Light targetLight;
    public float minIntensity = 0.2f;
    public float maxIntensity = 3f;

    private float timer;

    void Update()
    {
        timer -= Time.deltaTime;

        if (timer <= 0)
        {
            targetLight.intensity =
                Random.Range(minIntensity, maxIntensity);

            timer = Random.Range(0.05f, 0.4f);
        }
    }
}
