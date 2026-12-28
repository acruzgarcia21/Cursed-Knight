using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class RelicChoiceHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private const float HoverScale = 1.06f;
    private const float Duration = 0.15f;

    private Button _button;
    private Vector3 _idleScale;
    private float _progress;
    private bool _hovered;

    private void Awake()
    {
        _button = GetComponent<Button>();
        _idleScale = transform.localScale;
    }

    public void OnPointerEnter(PointerEventData eventData) => _hovered = true;
    public void OnPointerExit(PointerEventData eventData) => _hovered = false;

    private void Update()
    {
        if (!_hovered && _progress == 0f) return;

        var options = GameManager.Instance?.OptionsManager;
        if (options != null && options.GetReduceMotion())
        {
            _progress = 0f;
            transform.localScale = _idleScale;
            return;
        }

        var target = _hovered && _button.IsInteractable() && Time.timeScale > 0f ? 1f : 0f;
        if (_progress == target) return;

        _progress = Mathf.MoveTowards(_progress, target, Time.unscaledDeltaTime / Duration);
        transform.localScale = _idleScale * Mathf.SmoothStep(1f, HoverScale, _progress);
    }

    private void OnDisable()
    {
        _hovered = false;
        _progress = 0f;
        transform.localScale = _idleScale;
    }
}
