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
        returnButtonGroup.interactable = false;
        returnButtonGroup.blocksRaycasts = false;
        StartCoroutine(ReturnToMenu());
    }

    private IEnumerator ReturnToMenu()
    {
        yield return Fade(defeatTextGroup, returnButtonFadeDuration, 0f, returnButtonGroup);
        Time.timeScale = 1f;
        Loader.Load(Loader.Scene.MainMenuScene);
    }

    private static IEnumerator Fade(CanvasGroup group, float duration, float target, CanvasGroup companion = null)
    {
        float start = group.alpha;
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
        {
            group.alpha = Mathf.SmoothStep(start, target, elapsed / duration);
            if (companion != null) companion.alpha = group.alpha;
            yield return null;
        }

        group.alpha = target;
        if (companion != null) companion.alpha = target;
    }

    private IEnumerator PlayDefeatSequence()
    {
        defeatScreen.SetActive(true);

        yield return Fade(backgroundGroup, backgroundFadeDuration, 1f);
        yield return Fade(defeatTextGroup, defeatTextFadeDuration, 1f);
        yield return Fade(returnButtonGroup, returnButtonFadeDuration, 1f);

        returnButtonGroup.interactable = true;
        returnButtonGroup.blocksRaycasts = true;
    }
}
