using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class RunCompleteScreenDisplay : MonoBehaviour
{
    [SerializeField] private GameObject runCompleteScreen;
    [SerializeField] private float holdSeconds = 6f;
    [SerializeField] private float fadeSeconds = 0.85f;

    private bool _isLoading;

    public void DisplayRunCompleteScreen()
    {
        if (_isLoading || runCompleteScreen.activeSelf) return;
        runCompleteScreen.SetActive(true);
        StartCoroutine(WaitForCredits());
    }

    private IEnumerator WaitForCredits()
    {
        yield return new WaitForSecondsRealtime(holdSeconds);
        OnViewCreditsClicked();
    }

    public void HideRunCompleteScreen()
    {
        runCompleteScreen.SetActive(false);
    }

    public void OnViewCreditsClicked()
    {
        if (_isLoading) return;
        _isLoading = true;

        // The persistent manager keeps the fade alive while the gameplay scene unloads.
        GameManager.Instance.StartCoroutine(FadeIntoCredits(fadeSeconds));
    }

    private static IEnumerator FadeIntoCredits(float duration)
    {
        var overlay = new GameObject("Credits Fade", typeof(Canvas), typeof(GraphicRaycaster));
        DontDestroyOnLoad(overlay);
        var canvas = overlay.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = short.MaxValue;

        var curtain = new GameObject("Curtain", typeof(Image)).GetComponent<Image>();
        var rect = curtain.rectTransform;
        rect.SetParent(overlay.transform, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;

        try
        {
            yield return Fade(curtain, 0f, 1f, duration);
            yield return SceneManager.LoadSceneAsync("Credits Scene");
            yield return Fade(curtain, 1f, 0f, duration);
        }
        finally
        {
            Destroy(overlay);
        }
    }

    private static IEnumerator Fade(Image curtain, float from, float to, float duration)
    {
        for (float elapsed = 0; elapsed < duration; elapsed += Time.unscaledDeltaTime)
        {
            curtain.color = new Color(0f, 0f, 0f, Mathf.SmoothStep(from, to, elapsed / duration));
            yield return null;
        }
        curtain.color = new Color(0f, 0f, 0f, to);
    }
}
