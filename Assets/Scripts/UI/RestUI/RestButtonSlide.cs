using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class RestButtonSlide : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private const float Distance = 72f;
    private const float Duration = 0.16f;

    private Button _button;
    private RectTransform _rect;
    private Vector2 _origin;
    private float _progress;
    private bool _hovered;

    private void Awake()
    {
        _button = GetComponent<Button>();
        _rect = (RectTransform)transform;
        _origin = _rect.anchoredPosition;
    }

    public void OnPointerEnter(PointerEventData eventData) => _hovered = true;
    public void OnPointerExit(PointerEventData eventData) => _hovered = false;

    private void Update()
    {
        if (!_hovered && _progress == 0f) return;

        var options = GameManager.Instance?.OptionsManager;
        if (options != null && options.GetReduceMotion())
        {
            if (_progress != 0f)
            {
                _progress = 0f;
                _rect.anchoredPosition = _origin;
            }
            return;
        }

        var target = _hovered && _button.IsInteractable() ? 1f : 0f;
        if (Mathf.Approximately(_progress, target)) return;

        _progress = Mathf.MoveTowards(_progress, target, Time.unscaledDeltaTime / Duration);
        _rect.anchoredPosition = _origin + Vector2.right * Mathf.SmoothStep(0f, Distance, _progress);
    }

    private void OnDisable()
    {
        _hovered = false;
        _progress = 0f;
        _rect.anchoredPosition = _origin;
    }
}
