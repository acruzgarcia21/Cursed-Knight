using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PauseMenuDisplay : MonoBehaviour
{
    [SerializeField] private GameObject pauseMenuPrefab;
    [SerializeField] private GameObject pauseTitle;
    [SerializeField] private GameObject pauseButtons;
    [SerializeField] private GameObject abandonRunConfirmationScreen;

    private GameObject _warning;
    private TextMeshProUGUI _warningLabel;

    public IEnumerator ShowWarning(string message)
    {
        if (_warning == null) CreateWarning();
        _warningLabel.text = message;
        _warning.transform.SetAsLastSibling();
        _warning.SetActive(true);
        yield return new WaitForSecondsRealtime(8f);
        _warning.SetActive(false);
    }

    private void CreateWarning()
    {
        var canvas = GetComponentInParent<Canvas>(true).rootCanvas;
        
        _warning = new GameObject("RunWarning", typeof(RectTransform), typeof(Image));
        
        var panel = _warning.GetComponent<Image>();
        
        panel.rectTransform.SetParent(canvas.transform, false);
        panel.rectTransform.anchorMin = new Vector2(0.5f, 1f);
        panel.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        panel.rectTransform.anchoredPosition = new Vector2(0f, -130f);
        panel.rectTransform.sizeDelta = new Vector2(840f, 106f);
        panel.color = new Color32(75, 32, 48, 250);
        panel.raycastTarget = false;

        var label = new GameObject("Message", typeof(RectTransform), typeof(TextMeshProUGUI))
            .GetComponent<TextMeshProUGUI>();
        
        label.rectTransform.SetParent(panel.transform, false);
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.sizeDelta = Vector2.zero;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        label.fontSize = 28f;
        label.color = new Color32(232, 223, 209, 255);
        _warningLabel = label;
    }

    public Transform ActivePanel => abandonRunConfirmationScreen.activeSelf
        ? abandonRunConfirmationScreen.transform
        : pauseMenuPrefab.transform;

    private readonly MenuFocus _focus = new();

    private void LateUpdate() => _focus.LateUpdate();

    // Keep directional navigation inside the active menu, even over a selectable HUD.
    private void FocusButtons(GameObject panel, bool horizontal, string initialButton)
    {
        var buttons = panel.GetComponentsInChildren<Button>();
        if (buttons.Length == 0) return;

        for (var i = 0; i < buttons.Length; i++)
        {
            var previous = buttons[(i + buttons.Length - 1) % buttons.Length];
            var next = buttons[(i + 1) % buttons.Length];
            var navigation = new Navigation { mode = Navigation.Mode.Explicit };
            if (horizontal)
            {
                navigation.selectOnLeft = previous;
                navigation.selectOnRight = next;
            }
            else
            {
                navigation.selectOnUp = previous;
                navigation.selectOnDown = next;
            }
            buttons[i].navigation = navigation;
        }

        _focus.Reset(System.Array.Find(buttons, button => button.name == initialButton));
    }

    public void ShowPauseScreen()
    {
        SetConfirmationVisible(false);
        pauseMenuPrefab.SetActive(true);
        FocusButtons(pauseMenuPrefab, false, "ResumeButton");
    }

    public void HidePauseScreen()
    {
        pauseMenuPrefab.SetActive(false);
        abandonRunConfirmationScreen.SetActive(false);
    }

    private void SetConfirmationVisible(bool visible)
    {
        pauseTitle.SetActive(!visible);
        pauseButtons.SetActive(!visible);
        abandonRunConfirmationScreen.SetActive(visible);
    }

    public void ShowAbandonRunConfirmationScreen()
    {
        SetConfirmationVisible(true);
        FocusButtons(abandonRunConfirmationScreen, true, "CancelButton");
    }

    public void HideAbandonRunConfirmationScreen()
    {
        SetConfirmationVisible(false);
        FocusButtons(pauseMenuPrefab, false, "GiveUpButton");
    }
}
