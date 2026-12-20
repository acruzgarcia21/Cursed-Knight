using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

public class TooltipTrigger : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private TooltipData tooltipData;

    [SerializeField] private TooltipDisplay tooltipDisplay;

    [SerializeField] private RectTransform tooltipAnchor;

    [SerializeField] private UnityEngine.UI.Graphic hoverIcon;

    private const float HoverScale = 1.12f;
    private const float HoverDuration = 0.16f;
    private Vector3 _idleScale;
    private float _hoverProgress;
    private Coroutine _hoverAnimation;

    private RectTransform _sourceRectTransform;

    private ITooltipProvider _tooltipProvider;

    private void Awake()
    {
        if (hoverIcon != null) _idleScale = hoverIcon.rectTransform.localScale;

        if (tooltipAnchor != null)
        {
            _sourceRectTransform = tooltipAnchor;
        }
        else
        {
            _sourceRectTransform = GetComponent<RectTransform>();
        }

        _tooltipProvider = GetComponentInParent<ITooltipProvider>();

        if (tooltipDisplay == null)
        {
            tooltipDisplay = FindAnyObjectByType<TooltipDisplay>(FindObjectsInactive.Include);
        }
    }

    private void OnDisable()
    {
        StopHover();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        ArcRenderer.TargetingChanged -= RefreshTooltip;
        ArcRenderer.TargetingChanged += RefreshTooltip;
        RefreshTooltip();
    }

    private void RefreshTooltip()
    {
        SetIconHover(!ArcRenderer.IsTargeting);

        if (tooltipDisplay == null) return;
        if (ArcRenderer.IsTargeting)
        {
            tooltipDisplay.HideTooltip(_sourceRectTransform);
            return;
        }

        var data = _tooltipProvider != null ? _tooltipProvider.GetTooltipData() : tooltipData;
        if (data != null) tooltipDisplay.ShowTooltip(data, _sourceRectTransform);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        StopHover();
    }

    private void StopHover()
    {
        ArcRenderer.TargetingChanged -= RefreshTooltip;
        SetIconHover(false);
        if (tooltipDisplay != null) tooltipDisplay.HideTooltip(_sourceRectTransform);
    }

    private void SetIconHover(bool hovered)
    {
        if (hoverIcon == null) return;
        if (_hoverAnimation != null)
        {
            StopCoroutine(_hoverAnimation);
            _hoverAnimation = null;
        }

        var options = GameManager.Instance?.OptionsManager;
        float target = hovered && (options == null || !options.GetReduceMotion()) ? 1f : 0f;
        if (!isActiveAndEnabled)
        {
            _hoverProgress = 0f;
            hoverIcon.rectTransform.localScale = _idleScale;
        }
        else if (_hoverProgress != target)
        {
            _hoverAnimation = StartCoroutine(AnimateIcon(target));
        }
    }

    private IEnumerator AnimateIcon(float target)
    {
        while (_hoverProgress != target)
        {
            _hoverProgress = Mathf.MoveTowards(_hoverProgress, target, Time.unscaledDeltaTime / HoverDuration);
            hoverIcon.rectTransform.localScale = _idleScale * Mathf.SmoothStep(1f, HoverScale, _hoverProgress);
            yield return null;
        }
        _hoverAnimation = null;
    }
}
