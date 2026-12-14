using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class FadeTransition : MonoBehaviour
{
    public static FadeTransition Instance;

    [Header("黑幕設定")]
    public CanvasGroup fadeGroup;
    public float fadeDuration = 0.8f;

    [Header("遊戲開場設定")]
    public bool playOpeningFade = true;
    public float openingDelay = 0.5f;
    public float openingFadeDuration = 1.5f;

    private bool isTransitioning = false;

    public bool Busy => isTransitioning;

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        fadeGroup.alpha = playOpeningFade ? 1f : 0f;
    }

    void Start()
    {
        if (playOpeningFade)
        {
            StartCoroutine(OpeningFade());
        }
    }

    IEnumerator OpeningFade()
    {
        isTransitioning = true;

        yield return new WaitForSecondsRealtime(openingDelay);

        yield return StartCoroutine(
            Fade(1f, 0f, openingFadeDuration)
        );

        isTransitioning = false;
    }

    public void LoadNextScene(string sceneName)
    {
        if (isTransitioning) return;

        StartCoroutine(Transition(sceneName));
    }

    IEnumerator Transition(string sceneName)
    {
        isTransitioning = true;

        yield return StartCoroutine(
            Fade(0f, 1f, fadeDuration)
        );

        if (!string.IsNullOrEmpty(sceneName))
        {
            yield return SceneManager.LoadSceneAsync(sceneName);
        }
        else
        {
            yield return new WaitForSecondsRealtime(0.5f);
        }

        yield return StartCoroutine(
            Fade(1f, 0f, fadeDuration)
        );

        isTransitioning = false;
    }

    IEnumerator Fade(float start, float end, float duration)
    {
        float timer = 0f;

        while (timer < duration)
        {
            timer += Time.unscaledDeltaTime;

            fadeGroup.alpha = Mathf.Lerp(
                start, end, timer / duration
            );

            yield return null;
        }

        fadeGroup.alpha = end;
    }
}
