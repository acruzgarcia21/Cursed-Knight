using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class CreditsDisplay : MonoBehaviour, IPointerClickHandler, IScrollHandler, IBeginDragHandler
{
    [SerializeField] private ScrollRect creditsScrollRect;
    [SerializeField] private TMP_Text creditsText;

    private const float RollSpeed = 32f;
    private const float WheelStep = 72f;

    private bool _isLeaving;
    private bool _autoRoll;
    private bool _reduceMotion;
    private float _startTime;
    private float _wheelDistance;
    private float _wheelVelocity;

    private void Start()
    {
        Canvas.ForceUpdateCanvases();
        creditsScrollRect.verticalNormalizedPosition = 1f;
        var options = GameManager.Instance?.OptionsManager;
        _reduceMotion = options != null && options.GetReduceMotion();
        _autoRoll = !_reduceMotion;
        _startTime = Time.unscaledTime + 3f;
    }

    public void OnScroll(PointerEventData eventData)
    {
        if (_isLeaving || eventData.scrollDelta.y == 0f) return;
        _autoRoll = false;
        creditsScrollRect.StopMovement();

        float step = -eventData.scrollDelta.y * WheelStep;
        if (step * _wheelDistance < 0f) ClearWheelMotion();
        _wheelDistance += step;
    }

    private void ClearWheelMotion()
    {
        _wheelDistance = 0f;
        _wheelVelocity = 0f;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left) TakeManualControl();
    }

    private void TakeManualControl()
    {
        _autoRoll = false;
        ClearWheelMotion();
    }

    private void LateUpdate()
    {
        if (_isLeaving) return;

        // The scrollbar handles its own pointer events separately from the scroll view.
        var scrollbar = creditsScrollRect.verticalScrollbar;
        if (Input.GetMouseButtonDown(0) && scrollbar != null && scrollbar.isActiveAndEnabled &&
            RectTransformUtility.RectangleContainsScreenPoint((RectTransform)scrollbar.transform, Input.mousePosition))
        {
            TakeManualControl();
            return;
        }

        float range = creditsScrollRect.content.rect.height - creditsScrollRect.viewport.rect.height;
        if (range <= 0f) return;

        float distance;
        if (_wheelDistance != 0f)
        {
            float remaining = _reduceMotion ? 0f : Mathf.SmoothDamp(
                _wheelDistance, 0f, ref _wheelVelocity, 0.12f, Mathf.Infinity, Time.unscaledDeltaTime);
            if (Mathf.Abs(remaining) < 0.1f) remaining = 0f;
            distance = _wheelDistance - remaining;
            _wheelDistance = remaining;
            if (remaining == 0f) ClearWheelMotion();
        }
        else
        {
            if (!_autoRoll || Time.unscaledTime < _startTime) return;
            if (RectTransformUtility.RectangleContainsScreenPoint(creditsScrollRect.viewport, Input.mousePosition)
                && TMP_TextUtilities.FindIntersectingLink(creditsText, Input.mousePosition, null) >= 0) return;

            float ramp = Mathf.SmoothStep(0f, 1f, Time.unscaledTime - _startTime);
            distance = RollSpeed * ramp * Time.unscaledDeltaTime;
        }

        float position = Mathf.Clamp01(creditsScrollRect.verticalNormalizedPosition - distance / range);
        creditsScrollRect.verticalNormalizedPosition = position;
        if (position <= 0f || position >= 1f)
        {
            ClearWheelMotion();
            if (position <= 0f) _autoRoll = false;
        }
    }

    public void OnReturnToMainMenuClicked()
    {
        if (_isLeaving) return;

        _isLeaving = true;
        Time.timeScale = 1f;
        Loader.Load(Loader.Scene.MainMenuScene);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;

        var linkIndex = TMP_TextUtilities.FindIntersectingLink(creditsText, eventData.position, eventData.pressEventCamera);
        if (linkIndex < 0) return;

        var url = creditsText.textInfo.linkInfo[linkIndex].GetLinkID();
        if (!url.StartsWith("https://", System.StringComparison.Ordinal)) return;

        Application.OpenURL(url);
    }
}
