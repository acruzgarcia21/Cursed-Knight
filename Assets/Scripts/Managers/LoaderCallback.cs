using UnityEngine;
using UnityEngine.UI;

public class LoaderCallback : MonoBehaviour
{
    [SerializeField] private Image crest;

    private const float PulseSeconds = 1.8f;
    private float _elapsed;

    private void Start()
    {
        Loader.LoaderCallback();
        var options = GameManager.Instance?.OptionsManager;
        enabled = crest != null && (options == null || !options.GetReduceMotion());
    }

    private void Update()
    {
        _elapsed += Time.unscaledDeltaTime;
        var alpha = 0.85f + 0.15f * Mathf.Cos(_elapsed * 2f * Mathf.PI / PulseSeconds);
        crest.canvasRenderer.SetAlpha(alpha);
    }
}
