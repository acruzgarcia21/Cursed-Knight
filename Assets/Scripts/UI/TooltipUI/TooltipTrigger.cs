using UnityEngine;
using UnityEngine.EventSystems;

public class TooltipTrigger : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private TooltipData tooltipData;

    [SerializeField] private TooltipDisplay tooltipDisplay;

    [SerializeField] private RectTransform tooltipAnchor;

    private RectTransform _sourceRectTransform;

    private ITooltipProvider _tooltipProvider;

    private void Awake()
    {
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
        if (tooltipDisplay == null) return;
        if (ArcRenderer.IsTargeting)
        {
            tooltipDisplay.HideTooltip();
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
        if (tooltipDisplay != null) tooltipDisplay.HideTooltip();
    }
}
