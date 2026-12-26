using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TooltipDisplay : MonoBehaviour
{
    [SerializeField] private GameObject toolTipPanel;

    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text descriptionText;

    [SerializeField] private float tooltipOffsetX = 10f;
    [SerializeField] private float backgroundPadding = 10f;
    [SerializeField] private float bottomPadding = 5f;
    [SerializeField] private float borderPadding = 10f;

    [SerializeField] private RectTransform canvasTransform;
    [SerializeField] private RectTransform contentTransform;
    [SerializeField] private RectTransform borderTransform;
    [SerializeField] private RectTransform mainBackgroundTransform;
    
    private const float EdgeInset = 18f;
    private RectTransform _tooltipPanelRectTransform;
    private RectTransform _source;
    private Rect _lastCanvasRect;

    private void Awake()
    {
        toolTipPanel.SetActive(false);

        _tooltipPanelRectTransform = toolTipPanel.GetComponent<RectTransform>();
    }

    public void ShowTooltip(TooltipData tooltipData, RectTransform sourcePoint)
    {
        toolTipPanel.SetActive(true);
        
        titleText.text       = tooltipData.GetTooltipTitle();
        descriptionText.text = tooltipData.GetTooltipDescription();
        
        titleText.ForceMeshUpdate();
        descriptionText.ForceMeshUpdate();
        
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(contentTransform);

        var backgroundWidth  = contentTransform.rect.width + backgroundPadding;
        var backgroundHeight = contentTransform.rect.height + backgroundPadding + bottomPadding;

        var backgroundNewSize = new Vector2(backgroundWidth, backgroundHeight);
        var borderNewSize = new Vector2(backgroundWidth + borderPadding, backgroundHeight + borderPadding);

        mainBackgroundTransform.sizeDelta = backgroundNewSize;
        borderTransform.sizeDelta = borderNewSize;

        var backgroundOffsetY = -bottomPadding / 2f;

        mainBackgroundTransform.anchoredPosition = new Vector2(
            mainBackgroundTransform.anchoredPosition.x,
            backgroundOffsetY
        );

        borderTransform.anchoredPosition = new Vector2(
            borderTransform.anchoredPosition.x,
            backgroundOffsetY
        );

        _source = sourcePoint;
        PositionTooltip();
    }

    private void LateUpdate()
    {
        if (!toolTipPanel.activeSelf) return;
        if (_source == null || !_source.gameObject.activeInHierarchy)
        {
            HideTooltip(_source);
            return;
        }

        if (canvasTransform.rect != _lastCanvasRect) PositionTooltip();
    }

    private void PositionTooltip()
    {
        var panel = _tooltipPanelRectTransform;
        var area = canvasTransform.rect;
        _lastCanvasRect = area;
        panel.localScale = Vector3.one;
        panel.localPosition = Vector3.zero;

        // The root is only an anchor. Include the resized frame and all child graphics.
        var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(canvasTransform, panel);
        var scale = Mathf.Min(1f, Mathf.Min(
            (area.width - 2f * EdgeInset) / bounds.size.x,
            (area.height - 2f * EdgeInset) / bounds.size.y));
        panel.localScale = Vector3.one * scale;

        var source = canvasTransform.InverseTransformPoint(_source.position);
        var direction = source.x < area.center.x ? 1f : -1f;
        float sourceWidth = _source.rect.width;
        if (_source.TryGetComponent<CardDisplay>(out _))
        {
            // Card rects are 2.5 units wide and scaled up again on hover.
            sourceWidth = canvasTransform.InverseTransformVector(
                _source.TransformVector(Vector3.right * sourceWidth)).magnitude;
        }
        var x = source.x + direction * (sourceWidth * 0.5f + tooltipOffsetX + bounds.extents.x * scale);
        var half = bounds.extents * scale;
        var center = new Vector3(
            Mathf.Clamp(x, area.xMin + EdgeInset + half.x, area.xMax - EdgeInset - half.x),
            Mathf.Clamp(source.y, area.yMin + EdgeInset + half.y, area.yMax - EdgeInset - half.y),
            0f);
        panel.localPosition = center - bounds.center * scale;
    }

    public void HideTooltip(RectTransform source)
    {
        if (_source != source) return;
        _source = null;
        toolTipPanel.SetActive(false);
    }
}
