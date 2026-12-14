using System.Collections;
using UnityEngine;

public class DefeatScreenDisplay : MonoBehaviour
{
    [SerializeField] private GameObject defeatScreen;

    [SerializeField] private CanvasGroup backgroundGroup;
    [SerializeField] private CanvasGroup defeatTextGroup;
    [SerializeField] private CanvasGroup returnButtonGroup;

    [SerializeField] private float backgroundFadeDuration = 0.8f;
    [SerializeField] private float defeatTextFadeDuration = 1.2f;
    [SerializeField] private float returnButtonFadeDuration = 0.4f;

    private bool _isLeaving;

    public void DisplayDefeatScreen()
    {
        StartCoroutine(PlayDefeatSequence());
    }

    public void OnReturnToMainMenuClicked()
    {
        if (_isLeaving) return;

        _isLeaving = true;
        Time.timeScale = 1f;
        Loader.Load(Loader.Scene.MainMenuScene);
    }
    
    private IEnumerator FadeIn(CanvasGroup canvasGroup, float fadeDuration)
    {
        canvasGroup.alpha = 0;

        var elapsedTime = 0f;

        while (elapsedTime < fadeDuration)
        {
            elapsedTime += Time.unscaledDeltaTime;
            var progress = fadeDuration > 0f ? Mathf.Clamp01(elapsedTime / fadeDuration) : 1f;

            canvasGroup.alpha = Mathf.Lerp(0f, 1f, progress);

            yield return null;
        }

        canvasGroup.alpha = 1;
    }

    private IEnumerator PlayDefeatSequence()
    {
        defeatScreen.SetActive(true);

        yield return FadeIn(backgroundGroup, backgroundFadeDuration);
        yield return FadeIn(defeatTextGroup, defeatTextFadeDuration);
        yield return FadeIn(returnButtonGroup, returnButtonFadeDuration);

        returnButtonGroup.interactable = true;
        returnButtonGroup.blocksRaycasts = true;
    }
}
                